using System.IO.Compression;
using System.Net;
using System.Text;
using System.Xml.Linq;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Academic.Entities;
using Tersivanta.Api.Features.Admissions.Entities;
using Tersivanta.Api.Features.Identity.Entities;
using Tersivanta.Api.Features.Institution.Entities;
using Tersivanta.Api.Features.Students.Entities;

namespace Tersivanta.Api.Tests;

public sealed class WorkflowIntegrationTests
{
    private const string Password = "Test-workflow-only!987";

    [PostgresFact]
    public async Task Approved_enrollment_reserves_one_last_seat_and_cashier_corrections_reconcile()
    {
        await WithSchoolAsync(async (client, school) =>
        {
            await SignInAsync(client, school.Registrar);
            var first = await CreateApprovedEnrollment(client, school.StudentA, school);
            var second = await CreateApprovedEnrollment(client, school.StudentB, school);
            var results = await Task.WhenAll(
                client.PostAsync($"/api/v1/enrollments/{first}/confirm", null),
                client.PostAsync($"/api/v1/enrollments/{second}/confirm", null));
            Assert.Single(results, response => response.StatusCode == HttpStatusCode.OK);
            Assert.Single(results, response => response.StatusCode == HttpStatusCode.Conflict);
            var student = results[0].IsSuccessStatusCode ? school.StudentA : school.StudentB;
            var enrollment = results[0].IsSuccessStatusCode ? first : second;
            using var replay = await client.PostAsync($"/api/v1/enrollments/{enrollment}/confirm", null);
            Assert.Equal(HttpStatusCode.OK, replay.StatusCode);

            await SignInAsync(client, school.Admin);
            using var saveTuition = await client.PutAsJsonAsync($"/api/v1/finance/terms/{school.Term}/tuition",
                new { tuitionPerUnit = 100, fixedTuition = 0, miscellaneousFee = 20 });
            await Data(saveTuition);
            using var assessment = await client.PostAsJsonAsync("/api/v1/finance/assessments",
                new { studentPublicId = student, academicTermPublicId = school.Term, tuitionPerUnit = 1 });
            var assessed = (await Data(assessment)).GetProperty("assessment");
            Assert.Equal(320, assessed.GetProperty("totalAmount").GetDecimal());
            var assessmentId = assessed.GetProperty("publicId").GetGuid();
            using var installments = await client.PutAsJsonAsync($"/api/v1/finance/assessments/{assessmentId}/installments", new
            {
                installments = new[] { new { dueOn = "2026-12-20", amount = 100 }, new { dueOn = "2027-01-20", amount = 220 } },
            });
            Assert.Equal(2, (await Data(installments)).GetArrayLength());

            var payments = await Task.WhenAll(
                client.PostAsJsonAsync("/api/v1/finance/payments", new
                {
                    studentPublicId = student, academicTermPublicId = school.Term, amount = 250,
                    reference = "test-1", idempotencyKey = Guid.NewGuid().ToString(),
                }),
                client.PostAsJsonAsync("/api/v1/finance/payments", new
                {
                    studentPublicId = student, academicTermPublicId = school.Term, amount = 250,
                    reference = "test-2", idempotencyKey = Guid.NewGuid().ToString(),
                }));
            var paymentResponse = Assert.Single(payments, response => response.IsSuccessStatusCode);
            Assert.Single(payments, response => response.StatusCode == HttpStatusCode.Conflict);
            var payload = await Data(paymentResponse);
            var paymentId = payload.GetProperty("ledgerEntries")[0].GetProperty("publicId").GetGuid();
            var refund = new { amount = 50, reason = "Test partial refund", idempotencyKey = "test-refund" };
            using var refundResponse = await client.PostAsJsonAsync($"/api/v1/finance/payments/{paymentId}/refund", refund);
            var afterRefund = await Data(refundResponse);
            Assert.Equal(120, afterRefund.GetProperty("assessment").GetProperty("outstanding").GetDecimal());
            Assert.Equal(0, afterRefund.GetProperty("installments")[0].GetProperty("outstanding").GetDecimal());
            Assert.Equal(120, afterRefund.GetProperty("installments")[1].GetProperty("outstanding").GetDecimal());
            using var receipt = await client.GetAsync($"/api/v1/payment-receipts/{paymentId}");
            Assert.Equal(250, (await Data(receipt)).GetProperty("amount").GetDecimal());
            using var repeatedRefund = await client.PostAsJsonAsync($"/api/v1/finance/payments/{paymentId}/refund", refund);
            Assert.Equal(2, (await Data(repeatedRefund)).GetProperty("ledgerEntries").GetArrayLength());
        });
    }

    [PostgresFact]
    public async Task Campus_scope_and_student_portal_use_only_the_signed_in_account_records()
    {
        await WithSchoolAsync(async (client, school) =>
        {
            await SignInAsync(client, school.Registrar);
            using var campusDirectory = await client.GetAsync("/api/v1/students?pageSize=25");
            Assert.Equal(2, (await Data(campusDirectory)).GetProperty("total").GetInt32());
            using var outOfScopeStudent = await client.GetAsync($"/api/v1/students/{school.OtherCampusStudent}");
            Assert.Equal(HttpStatusCode.NotFound, outOfScopeStudent.StatusCode);

            await SignInAsync(client, school.StudentAccount);
            using var portal = await client.GetAsync("/api/v1/portals/student");
            Assert.Equal(school.StudentA, (await Data(portal)).GetProperty("publicId").GetGuid());
            using var options = await client.GetAsync("/api/v1/enrollments/options");
            var studentOptions = (await Data(options)).GetProperty("students");
            Assert.Equal(1, studentOptions.GetArrayLength());
            Assert.Equal(school.StudentA, studentOptions[0].GetProperty("publicId").GetGuid());
            using var forbiddenDraft = await client.PostAsJsonAsync("/api/v1/enrollments",
                new { studentPublicId = school.StudentB, academicTermPublicId = school.Term });
            Assert.Equal(HttpStatusCode.NotFound, forbiddenDraft.StatusCode);
        });
    }

    [PostgresFact]
    public async Task Applicant_files_and_institutional_imports_have_working_authorized_entry_points()
    {
        await WithSchoolAsync(async (client, school) =>
        {
            await SignInAsync(client, school.ApplicantAccount);
            using var portal = await client.GetAsync("/api/v1/portals/applicant");
            var options = await Data(portal);
            var campusPublicId = options.GetProperty("campuses")[0].GetProperty("publicId").GetGuid();
            var programPublicId = options.GetProperty("programs")[0].GetProperty("publicId").GetGuid();
            using var application = await client.PostAsJsonAsync("/api/v1/portals/applicant/applications", new { campusPublicId, programPublicId, type = "Freshman" });
            var publicId = (await Data(application)).GetProperty("publicId").GetGuid();

            byte[] png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+a/1sAAAAASUVORK5CYII=");
            using var form = new MultipartFormDataContent();
            form.Add(new StringContent("Admission record"), "documentType");
            form.Add(new ByteArrayContent(png), "file", "record.png");
            using var upload = await client.PostAsync($"/api/v1/portals/applicant/applications/{publicId}/files", form);
            var fileId = (await Data(upload)).GetProperty("publicId").GetGuid();
            using var file = await client.GetAsync($"/api/v1/portals/applicant/applications/{publicId}/files/{fileId}");
            Assert.Equal("image/png", file.Content.Headers.ContentType?.MediaType);
            Assert.Equal(png, await file.Content.ReadAsByteArrayAsync());

            await SignInAsync(client, school.StudentAccount);
            using var applicantAccess = await client.GetAsync($"/api/v1/portals/applicant/applications/{publicId}");
            Assert.Equal(HttpStatusCode.Forbidden, applicantAccess.StatusCode);

            await SignInAsync(client, school.Admin);
            const string csv = "number,firstName,lastName,email,campus,program,yearLevel\r\nD,Test,Imported,imported@example.test,MAIN,BSIT,First\r\n";
            using var preview = await ImportAsync(client, "preview", csv);
            Assert.Equal(0, (await Data(preview)).GetProperty("importedRows").GetInt32());
            using var commit = await ImportAsync(client, "commit", csv);
            Assert.Equal(1, (await Data(commit)).GetProperty("importedRows").GetInt32());
            using var repeated = await ImportAsync(client, "commit", csv);
            Assert.Equal(HttpStatusCode.Conflict, repeated.StatusCode);
            using var overview = await client.GetAsync("/api/v1/reports/overview");
            Assert.Single((await Data(overview)).GetProperty("admissionsByStatus").EnumerateArray());
            using var report = await client.GetAsync("/api/v1/reports/datasets/students/export?format=xlsx");
            if (!report.IsSuccessStatusCode)
                Assert.Fail(await report.Content.ReadAsStringAsync());
            using var workbook = new ZipArchive(await report.Content.ReadAsStreamAsync(), ZipArchiveMode.Read);
            await using var sheet = workbook.GetEntry("xl/worksheets/sheet1.xml")!.Open();
            var document = XDocument.Load(sheet);
            XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            Assert.Contains(document.Descendants(ns + "t"), element => element.Value == "Test Imported");
        });
    }

    private static async Task<HttpResponseMessage> ImportAsync(HttpClient client, string mode, string csv)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(csv, Encoding.UTF8, "text/csv"), "file", "students.csv");
        return await client.PostAsync($"/api/v1/imports/students/{mode}", form);
    }

    private static async Task<Guid> CreateApprovedEnrollment(HttpClient client, Guid studentId, WorkflowSchool school)
    {
        using var draft = await client.PostAsJsonAsync("/api/v1/enrollments", new { studentPublicId = studentId, academicTermPublicId = school.Term });
        var id = (await Data(draft)).GetProperty("publicId").GetGuid();
        using var add = await client.PostAsJsonAsync($"/api/v1/enrollments/{id}/items", new { offeringPublicId = school.Offering });
        await Data(add);
        using var submit = await client.PostAsync($"/api/v1/enrollments/{id}/submit", null);
        await Data(submit);
        using var approve = await client.PostAsync($"/api/v1/enrollments/{id}/approve", null);
        Assert.Equal("Approved", (await Data(approve)).GetProperty("status").GetString());
        using var validate = await client.PostAsync($"/api/v1/enrollments/{id}/validate", null);
        Assert.True((await Data(validate)).GetProperty("isValid").GetBoolean());
        return id;
    }

    private static async Task SignInAsync(HttpClient client, string email)
    {
        client.DefaultRequestHeaders.Authorization = null;
        using var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password = Password });
        var session = await Data(response);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.GetProperty("accessToken").GetString());
    }

    private static async Task<JsonElement> Data(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {content}");
        using var json = JsonDocument.Parse(content);
        return json.RootElement.GetProperty("data").Clone();
    }

    private static async Task WithSchoolAsync(Func<HttpClient, WorkflowSchool, Task> run)
    {
        await using var configuration = new ApiFactory(Environment.GetEnvironmentVariable("TERSIVANTA_TEST_CONNECTION_STRING"));
        await using var configurationScope = configuration.Services.CreateAsyncScope();
        var connectionString = configurationScope.ServiceProvider.GetRequiredService<AppDbContext>().Database.GetConnectionString();
        var schema = "workflow_" + Guid.NewGuid().ToString("N");
        var options = new NpgsqlConnectionStringBuilder(connectionString) { SearchPath = schema, Pooling = false };
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var create = new NpgsqlCommand($"CREATE SCHEMA {schema}", connection);
        await create.ExecuteNonQueryAsync();
        try
        {
            await using var factory = new ApiFactory(options.ConnectionString);
            await using var scope = factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(schema, new NpgsqlConnectionStringBuilder(db.Database.GetConnectionString()).SearchPath);
            await db.Database.MigrateAsync();
            var institution = new Institution { Name = "Workflow Test College", AllowSelfEnrollment = true, AllowApplicantRegistration = true };
            db.Institutions.Add(institution);
            await db.SaveChangesAsync();
            var campus = new Campus { Name = "Main", Code = "MAIN", InstitutionId = institution.Id };
            var otherCampus = new Campus { Name = "Other", Code = "OTHER", InstitutionId = institution.Id };
            var program = new AcademicProgram { Name = "Information Technology", Code = "BSIT", InstitutionId = institution.Id };
            var term = new AcademicTerm { Label = "Current", Code = "2026-1", InstitutionId = institution.Id, IsCurrent = true };
            var subject = new Subject { Code = "IT101", Title = "Computing", InstitutionId = institution.Id, Units = 3 };
            db.AddRange(campus, otherCampus, program, term, subject);
            await db.SaveChangesAsync();
            var offering = new ClassOffering { AcademicTermId = term.Id, CampusId = campus.Id, SubjectId = subject.Id, Capacity = 1, SectionCode = "A" };
            var first = new Student { CampusId = campus.Id, ProgramId = program.Id, StudentNumber = "A", FirstName = "First", LastName = "Learner", Email = "student@example.test" };
            var second = new Student { CampusId = campus.Id, ProgramId = program.Id, StudentNumber = "B", FirstName = "Second", LastName = "Learner", Email = "second@example.test" };
            var outsider = new Student { CampusId = otherCampus.Id, ProgramId = program.Id, StudentNumber = "C", FirstName = "Other", LastName = "Learner", Email = "other@example.test" };
            var registrar = Account(institution.Id, "registrar@example.test", "registrar", campus.Id);
            var admin = Account(institution.Id, "admin@example.test", "admin", null);
            var student = Account(institution.Id, first.Email, "student", campus.Id);
            var applicantAccount = Account(institution.Id, "applicant@example.test", "applicant", null);
            var applicant = new Applicant { InstitutionId = institution.Id, Account = applicantAccount, FirstName = "Test", LastName = "Applicant", Email = applicantAccount.Email };
            db.AddRange(offering, first, second, outsider, registrar, admin, student, applicant);
            await db.SaveChangesAsync();
            using var client = factory.CreateClient();
            await run(client, new(first.PublicId, second.PublicId, outsider.PublicId, term.PublicId, offering.PublicId, registrar.Email, admin.Email, student.Email, applicantAccount.Email));
        }
        finally
        {
            await using var drop = new NpgsqlCommand($"DROP SCHEMA {schema} CASCADE", connection);
            await drop.ExecuteNonQueryAsync();
        }
    }

    private static User Account(long institutionId, string email, string role, long? campusId)
    {
        var user = new User { InstitutionId = institutionId, CampusId = campusId, Email = email, Role = role, DisplayName = role, PasswordHash = "", EmailVerifiedAtUtc = DateTime.UtcNow };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, Password);
        return user;
    }

    private sealed record WorkflowSchool(Guid StudentA, Guid StudentB, Guid OtherCampusStudent, Guid Term, Guid Offering, string Registrar, string Admin, string StudentAccount, string ApplicantAccount);
}

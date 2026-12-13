using System.IO.Compression;
using System.Net;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Academic.Entities;
using Tersivanta.Api.Features.Admissions.Entities;
using Tersivanta.Api.Features.Finance.Entities;
using Tersivanta.Api.Features.Finance.Requests;
using Tersivanta.Api.Features.Finance.Services;
using Tersivanta.Api.Features.Identity.Entities;
using Tersivanta.Api.Features.Institution.Entities;
using Tersivanta.Api.Features.Students.Entities;

namespace Tersivanta.Api.Tests;

public sealed class WorkflowIntegrationTests
{
    private const string Password = "Test-workflow-only!987";

    [PostgresFact]
    public async Task Hosted_checkout_retries_safely_and_posts_only_verified_payments_for_the_owned_account()
    {
        var institutionPublicId = Guid.NewGuid();
        const string secret = "sk_test_tersivanta_fictional";
        const string webhookSecret = "tersivanta-fixture-webhook-secret";
        var provider = new CheckoutFixture(secret);
        await WithSchoolAsync(async (client, school) =>
        {
            const string path = "/api/v1/finance/checkout-sessions";
            var webhookPath = $"/api/v1/finance/payment-webhooks/paymongo/{institutionPublicId}";
            await SignInAsync(client, school.StudentAccount);
            using var available = await client.GetAsync($"{path}/availability");
            var availability = await Data(available);
            Assert.True(availability.GetProperty("available").GetBoolean());
            Assert.False(availability.GetProperty("liveMode").GetBoolean());
            var request = new BeginCheckoutRequest(school.StudentA, school.Term, Guid.NewGuid(), 100.25m);
            using var otherStudent = await client.PostAsJsonAsync(path, request with { StudentPublicId = school.StudentB });
            Assert.Equal(HttpStatusCode.NotFound, otherStudent.StatusCode);
            Assert.Equal(0, provider.CreationCount);

            provider.LoseCreationResponse = true;
            using var lost = await client.PostAsJsonAsync(path, request);
            Assert.Equal(HttpStatusCode.BadGateway, lost.StatusCode);
            var accountPath = $"{path}?studentPublicId={school.StudentA}&academicTermPublicId={school.Term}";
            using var waiting = await client.GetAsync(accountPath);
            var reserved = await Data(waiting);
            Assert.Equal(300m, reserved.GetProperty("balance").GetDecimal());
            Assert.Equal("Creating", reserved.GetProperty("checkout").GetProperty("status").GetString());
            using var otherOrder = await client.PostAsJsonAsync(path, request with { RequestId = Guid.NewGuid() });
            Assert.Equal(HttpStatusCode.Conflict, otherOrder.StatusCode);
            using var recoveredByStudent = await client.PostAsJsonAsync($"{path}/{request.RequestId}/recover", new { sessionId = "cs_unowned" });
            Assert.Equal(HttpStatusCode.Forbidden, recoveredByStudent.StatusCode);

            var studentSession = client.DefaultRequestHeaders.Authorization;
            await SignInAsync(client, school.Admin);
            using var manual = await client.PostAsJsonAsync("/api/v1/finance/payments",
                new PostPaymentRequest(school.StudentA, school.Term, 300m, "cash-while-checkout", "cash-while-checkout"));
            Assert.Equal(HttpStatusCode.Conflict, manual.StatusCode);
            client.DefaultRequestHeaders.Authorization = studentSession;

            using var opened = await client.PostAsJsonAsync(path, request);
            var pending = await Data(opened);
            Assert.Equal("Pending", pending.GetProperty("status").GetString());
            Assert.Equal(10025, provider.GetAmount(request.RequestId));
            Assert.Equal(2, provider.CreationCount);
            Assert.Equal(provider.GetUrl(request.RequestId), pending.GetProperty("checkoutUrl").GetString());

            var confirmedBody = provider.MakeWebhook(request.RequestId);
            using var forged = await SendWebhookAsync(client, webhookPath, confirmedBody, "incorrect-secret");
            Assert.Equal(HttpStatusCode.Unauthorized, forged.StatusCode);
            using var wrongMode = await SendWebhookAsync(client, webhookPath, provider.MakeWebhook(request.RequestId, liveMode: true), webhookSecret);
            Assert.Equal(HttpStatusCode.Unauthorized, wrongMode.StatusCode);
            using var tooOld = await SendWebhookAsync(client, webhookPath, confirmedBody, webhookSecret, DateTimeOffset.UtcNow.AddMinutes(-6));
            Assert.Equal(HttpStatusCode.Unauthorized, tooOld.StatusCode);
            using var mismatch = await SendWebhookAsync(client, webhookPath, provider.MakeWebhook(request.RequestId, amount: 10026), webhookSecret);
            Assert.Equal(HttpStatusCode.Conflict, mismatch.StatusCode);
            using var badCurrency = await SendWebhookAsync(client, webhookPath, provider.MakeWebhook(request.RequestId, currency: "USD"), webhookSecret);
            Assert.Equal(HttpStatusCode.BadRequest, badCurrency.StatusCode);
            using var stillWaiting = await client.GetAsync(accountPath);
            Assert.Equal(300m, (await Data(stillWaiting)).GetProperty("balance").GetDecimal());

            using var succeeded = await SendWebhookAsync(client, webhookPath, confirmedBody, webhookSecret);
            await Data(succeeded);
            using var replayed = await SendWebhookAsync(client, webhookPath, provider.MakeWebhook(request.RequestId, wrapped: true), webhookSecret);
            await Data(replayed);
            using var settled = await client.GetAsync(accountPath);
            var account = await Data(settled);
            Assert.Equal(199.75m, account.GetProperty("balance").GetDecimal());
            Assert.Equal("Completed", account.GetProperty("checkout").GetProperty("status").GetString());
            Assert.Equal(JsonValueKind.Null, account.GetProperty("checkout").GetProperty("checkoutUrl").ValueKind);
            using var portal = await client.GetAsync("/api/v1/portals/student");
            var statement = Assert.Single((await Data(portal)).GetProperty("statements").EnumerateArray());
            var payment = Assert.Single(statement.GetProperty("entries").EnumerateArray());
            Assert.Equal(-100.25m, payment.GetProperty("amount").GetDecimal());
            using var receipt = await client.GetAsync($"/api/v1/payment-receipts/{payment.GetProperty("publicId").GetGuid()}");
            Assert.Equal("PayMongo", (await Data(receipt)).GetProperty("paymentMethod").GetString());
            var paymentId = payment.GetProperty("publicId").GetGuid();
            await SignInAsync(client, school.Admin);
            using var staffAccount = await client.GetAsync($"/api/v1/finance/students/{school.StudentA}/accounts/{school.Term}");
            Assert.True(Assert.Single((await Data(staffAccount)).GetProperty("ledgerEntries").EnumerateArray())
                .GetProperty("hostedProviderPayment").GetBoolean());
            using var localRefund = await client.PostAsJsonAsync($"/api/v1/finance/payments/{paymentId}/refund",
                new { amount = 20m, reason = "Hosted refund guard test", idempotencyKey = "provider-refund-test" });
            Assert.Equal(HttpStatusCode.Conflict, localRefund.StatusCode);
            client.DefaultRequestHeaders.Authorization = studentSession;

            var next = request with { RequestId = Guid.NewGuid(), Amount = 40m };
            using var nextCheckout = await client.PostAsJsonAsync(path, next);
            await Data(nextCheckout);
            using var closed = await client.PostAsync($"{path}/{next.RequestId}/expire", null);
            Assert.Equal("Expired", (await Data(closed)).GetProperty("status").GetString());
            provider.RejectCheckout = true;
            using var declined = await client.PostAsJsonAsync(path, request with { RequestId = Guid.NewGuid(), Amount = 60m });
            Assert.Equal(HttpStatusCode.UnprocessableEntity, declined.StatusCode);
            using var rejected = await client.GetAsync(accountPath);
            Assert.Equal("Failed", (await Data(rejected)).GetProperty("checkout").GetProperty("status").GetString());

            var recovered = request with { RequestId = Guid.NewGuid(), Amount = 25m };
            provider.LoseCreationResponse = true;
            using var unknown = await client.PostAsJsonAsync(path, recovered);
            Assert.Equal(HttpStatusCode.BadGateway, unknown.StatusCode);
            await SignInAsync(client, school.Admin);
            using var linked = await client.PostAsJsonAsync($"{path}/{recovered.RequestId}/recover", new { sessionId = provider.GetSessionId(recovered.RequestId) });
            Assert.Equal("Pending", (await Data(linked)).GetProperty("status").GetString());
            provider.MarkPaid(recovered.RequestId);
            using var checkedStatus = await client.PostAsync($"{path}/{recovered.RequestId}/refresh", null);
            Assert.Equal("Completed", (await Data(checkedStatus)).GetProperty("status").GetString());
            using var final = await client.GetAsync(accountPath);
            Assert.Equal(174.75m, (await Data(final)).GetProperty("balance").GetDecimal());
        }, async (db, school) =>
        {
            var term = await db.AcademicTerms.SingleAsync(item => item.PublicId == school.Term);
            var institution = await db.Institutions.SingleAsync(item => item.Id == term.InstitutionId);
            institution.PublicId = institutionPublicId;
            var students = await db.Students.Where(item => item.PublicId == school.StudentA || item.PublicId == school.StudentB).ToListAsync();
            db.Assessments.AddRange(students.Select(student => new Assessment { StudentId = student.Id, AcademicTermId = term.Id, TotalAmount = 300m }));
            await db.SaveChangesAsync();
        }, builder =>
        {
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["TERSIVANTA_WEB_APP_URL"] = "https://school.example.test",
                [$"PayMongo:Institutions:{institutionPublicId:D}:SecretKey"] = secret,
                [$"PayMongo:Institutions:{institutionPublicId:D}:WebhookSecret"] = webhookSecret,
            }));
            builder.ConfigureTestServices(services => services.AddHttpClient<PayMongoClient>()
                .ConfigurePrimaryHttpMessageHandler(() => provider));
        });
    }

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
    public async Task Daily_collections_use_the_local_posting_day_and_scope_totals_before_paging()
    {
        await WithSchoolAsync(async (client, school) =>
        {
            const string path = "/api/v1/finance/collections?date=2026-12-13";
            await SignInAsync(client, school.ScopedAdmin);
            using var firstPage = await client.GetAsync($"{path}&page=1&pageSize=1");
            var scoped = await Data(firstPage);
            Assert.Equal(3, scoped.GetProperty("total").GetInt32());
            Assert.Equal(100, scoped.GetProperty("payments").GetDecimal());
            Assert.Equal(5.50m, scoped.GetProperty("refunds").GetDecimal());
            Assert.Equal(10, scoped.GetProperty("reversals").GetDecimal());
            Assert.Equal(84.50m, scoped.GetProperty("net").GetDecimal());
            Assert.Equal("reversal", scoped.GetProperty("items")[0].GetProperty("reference").GetString());
            using var nextPage = await client.GetAsync($"{path}&page=2&pageSize=1");
            var next = await Data(nextPage);
            Assert.Equal(84.50m, next.GetProperty("net").GetDecimal());
            Assert.Equal(-5.50m, next.GetProperty("items")[0].GetProperty("amount").GetDecimal());

            await SignInAsync(client, school.Admin);
            using var allCampuses = await client.GetAsync(path);
            Assert.Equal(134.50m, (await Data(allCampuses)).GetProperty("net").GetDecimal());
            using var boundary = await client.GetAsync("/api/v1/finance/collections?date=2026-12-14");
            var otherDay = await Data(boundary);
            Assert.Equal("2026-12-14", otherDay.GetProperty("date").GetString());
            Assert.Equal(20, otherDay.GetProperty("payments").GetDecimal());
            using var defaultDay = await client.GetAsync("/api/v1/finance/collections");
            await Data(defaultDay);

            await SignInAsync(client, school.StudentAccount);
            using var student = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.Forbidden, student.StatusCode);
        }, async (db, school) =>
        {
            var term = await db.AcademicTerms.SingleAsync(item => item.PublicId == school.Term);
            var student = await db.Students.SingleAsync(item => item.PublicId == school.StudentA);
            var otherCampus = await db.Students.SingleAsync(item => item.PublicId == school.OtherCampusStudent);
            var foreignStudent = await db.Students.Include(item => item.Program)
                .SingleAsync(item => item.PublicId == school.ForeignMatchingStudent);
            var foreignTerm = new AcademicTerm { InstitutionId = foreignStudent.Program!.InstitutionId, Code = "FOREIGN", Label = "Foreign term" };
            var dayStart = new DateTime(2026, 12, 12, 16, 0, 0, DateTimeKind.Utc);
            db.LedgerEntries.AddRange(
                CollectionEntry(student, term, "Payment", -100, "payment", dayStart),
                CollectionEntry(student, term, "Refund", 5.50m, "refund", dayStart.AddHours(1)),
                CollectionEntry(student, term, "Reversal", 10, "reversal", dayStart.AddHours(2)),
                CollectionEntry(student, term, "Scholarship", -15, "scholarship", dayStart.AddHours(3)),
                CollectionEntry(otherCampus, term, "Payment", -50, "other-campus", dayStart.AddHours(4)),
                CollectionEntry(foreignStudent, foreignTerm, "Payment", -75, "other-institution", dayStart.AddHours(5)),
                CollectionEntry(student, term, "Payment", -20, "next-day", dayStart.AddDays(1)));
            await db.SaveChangesAsync();
        });
    }

    [PostgresFact]
    public async Task Payment_methods_are_tenant_scoped_and_retirement_preserves_posted_payments_and_corrections()
    {
        var foreignMethodId = Guid.NewGuid();
        await WithSchoolAsync(async (client, school) =>
        {
            const string methodsPath = "/api/v1/finance/payment-methods";
            await SignInAsync(client, school.Admin);
            using var created = await client.PutAsJsonAsync(methodsPath, new { name = " Bank transfer ", isActive = true });
            var method = await Data(created);
            var methodId = method.GetProperty("publicId").GetGuid();
            Assert.Equal("Bank transfer", method.GetProperty("name").GetString());
            using var duplicate = await client.PutAsJsonAsync(methodsPath, new { name = "BANK TRANSFER", isActive = true });
            Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
            using var foreignEdit = await client.PutAsJsonAsync(methodsPath, new { publicId = foreignMethodId, name = "Foreign transfer", isActive = false });
            Assert.Equal(HttpStatusCode.NotFound, foreignEdit.StatusCode);

            await SignInAsync(client, school.Registrar);
            using var list = await client.GetAsync(methodsPath);
            Assert.Equal(methodId, Assert.Single((await Data(list)).EnumerateArray()).GetProperty("publicId").GetGuid());
            using var forbiddenEdit = await client.PutAsJsonAsync(methodsPath, new { name = "Cash", isActive = true });
            Assert.Equal(HttpStatusCode.Forbidden, forbiddenEdit.StatusCode);
            var enrollment = await CreateApprovedEnrollment(client, school.StudentA, school);
            using var confirmed = await client.PostAsync($"/api/v1/enrollments/{enrollment}/confirm", null);
            await Data(confirmed);

            await SignInAsync(client, school.Admin);
            using var tuition = await client.PutAsJsonAsync($"/api/v1/finance/terms/{school.Term}/tuition",
                new { tuitionPerUnit = 100, fixedTuition = 0, miscellaneousFee = 0 });
            await Data(tuition);
            using var assessed = await client.PostAsJsonAsync("/api/v1/finance/assessments", new { studentPublicId = school.StudentA, academicTermPublicId = school.Term });
            await Data(assessed);
            var payment = new PostPaymentRequest(school.StudentA, school.Term, 50m, "BANK-TEST-1", "bank-payment-1", methodId);
            using var foreign = await client.PostAsJsonAsync("/api/v1/finance/payments", payment with { PaymentMethodPublicId = foreignMethodId });
            Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
            using var posted = await client.PostAsJsonAsync("/api/v1/finance/payments", payment);
            var entry = Assert.Single((await Data(posted)).GetProperty("ledgerEntries").EnumerateArray());
            Assert.Equal("Bank transfer", entry.GetProperty("paymentMethod").GetString());
            var paymentId = entry.GetProperty("publicId").GetGuid();

            using var retired = await client.PutAsJsonAsync(methodsPath, new { publicId = methodId, name = "Previous bank", isActive = false });
            Assert.False((await Data(retired)).GetProperty("isActive").GetBoolean());
            using var active = await client.GetAsync(methodsPath);
            Assert.Equal(0, (await Data(active)).GetArrayLength());
            using var replay = await client.PostAsJsonAsync("/api/v1/finance/payments", payment);
            Assert.Equal(1, (await Data(replay)).GetProperty("ledgerEntries").GetArrayLength());
            using var conflictingReplay = await client.PostAsJsonAsync("/api/v1/finance/payments", payment with { PaymentMethodPublicId = null });
            Assert.Equal(HttpStatusCode.Conflict, conflictingReplay.StatusCode);
            using var inactive = await client.PostAsJsonAsync("/api/v1/finance/payments",
                payment with { Reference = "BANK-TEST-2", IdempotencyKey = "bank-payment-2" });
            Assert.Equal(HttpStatusCode.Conflict, inactive.StatusCode);

            using var refund = await client.PostAsJsonAsync($"/api/v1/finance/payments/{paymentId}/refund",
                new { amount = 20, reason = "Test refund", idempotencyKey = "bank-refund-1" });
            var correction = Assert.Single((await Data(refund)).GetProperty("ledgerEntries").EnumerateArray(),
                item => item.GetProperty("entryType").GetString() == "Refund");
            Assert.Equal("Bank transfer", correction.GetProperty("paymentMethod").GetString());
            using var receipt = await client.GetAsync($"/api/v1/payment-receipts/{paymentId}");
            Assert.Equal("Bank transfer", (await Data(receipt)).GetProperty("paymentMethod").GetString());
        }, async (db, school) =>
        {
            var institutionId = await db.Users.Where(item => item.Email == school.ForeignAdmin).Select(item => item.InstitutionId).SingleAsync();
            db.PaymentMethods.Add(new PaymentMethod
            {
                PublicId = foreignMethodId, InstitutionId = institutionId, Name = "Foreign bank",
                NormalizedName = "FOREIGN BANK", IsActive = true,
            });
            await db.SaveChangesAsync();
        });
    }

    [PostgresFact]
    public async Task Reconciliation_keeps_scoped_history_and_rejects_a_changed_or_concurrently_reviewed_snapshot()
    {
        const string accountingEmail = "accounting-collections@example.test";
        const string departmentEmail = "accounting-department@example.test";
        var postingDate = new DateOnly(2025, 12, 13);
        var postedAt = new DateTime(2025, 12, 12, 16, 0, 0, DateTimeKind.Utc);
        AppDbContext? postingDb = null;
        var departmentPublicId = Guid.NewGuid();
        var otherDepartmentPublicId = Guid.NewGuid();
        await WithSchoolAsync(async (client, school) =>
        {
            const string reconciliationsPath = "/api/v1/finance/collections/reconciliations";
            var query = $"?date={postingDate:yyyy-MM-dd}";
            var reportPath = $"/api/v1/finance/collections{query}";
            await SignInAsync(client, accountingEmail);
            using var outOfScope = await client.GetAsync($"{reportPath}&campusPublicId={school.OtherCampus}");
            Assert.Equal(HttpStatusCode.NotFound, outOfScope.StatusCode);
            using var otherHistory = await client.GetAsync($"{reconciliationsPath}{query}&campusPublicId={school.OtherCampus}");
            Assert.Equal(HttpStatusCode.NotFound, otherHistory.StatusCode);
            using var report = await client.GetAsync(reportPath);
            var data = await Data(report);
            Assert.Equal(school.MainCampus, data.GetProperty("scope").GetProperty("campusPublicId").GetGuid());
            var first = new SaveCollectionReconciliationRequest(Guid.NewGuid(), school.MainCampus, postingDate, 0,
                data.GetProperty("snapshotToken").GetString()!, 98.50m, "Register 13", null);
            using var missingNotes = await client.PostAsJsonAsync(reconciliationsPath, first);
            Assert.Equal(HttpStatusCode.Conflict, missingNotes.StatusCode);
            using var wrongCampus = await client.PostAsJsonAsync(reconciliationsPath, first with { CampusPublicId = school.OtherCampus });
            Assert.Equal(HttpStatusCode.NotFound, wrongCampus.StatusCode);
            var submitted = first with { Notes = "Register count differs by 1.50." };
            using var saved = await client.PostAsJsonAsync(reconciliationsPath, submitted);
            var recorded = await Data(saved);
            Assert.Equal(first.PublicId, recorded.GetProperty("publicId").GetGuid());
            Assert.Equal(100, recorded.GetProperty("ledgerNet").GetDecimal());
            Assert.Equal(-1.50m, recorded.GetProperty("difference").GetDecimal());
            Assert.Equal("accounting", recorded.GetProperty("recordedBy").GetString());
            using var replay = await client.PostAsJsonAsync(reconciliationsPath, submitted);
            Assert.Equal(first.PublicId, (await Data(replay)).GetProperty("publicId").GetGuid());
            using var reusedKey = await client.PostAsJsonAsync(reconciliationsPath, submitted with { Notes = "Altered attempt." });
            Assert.Equal(HttpStatusCode.Conflict, reusedKey.StatusCode);

            var db = Assert.IsType<AppDbContext>(postingDb);
            var term = await db.AcademicTerms.SingleAsync(item => item.PublicId == school.Term);
            var student = await db.Students.SingleAsync(item => item.PublicId == school.StudentA);
            db.LedgerEntries.AddRange(
                CollectionEntry(student, term, "Payment", -5, "late-payment", postedAt.AddHours(1)),
                CollectionEntry(student, term, "Refund", 5, "late-refund", postedAt.AddHours(2)));
            await db.SaveChangesAsync();

            var second = first with { PublicId = Guid.NewGuid(), ExpectedRevision = 1, VerifiedNet = 100m };
            using var stale = await client.PostAsJsonAsync(reconciliationsPath, second);
            Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
            using var changed = await client.GetAsync(reportPath);
            var updated = await Data(changed);
            Assert.Equal(100m, updated.GetProperty("net").GetDecimal());
            Assert.True(updated.GetProperty("reconciliationNeedsReview").GetBoolean());
            second = second with { SnapshotToken = updated.GetProperty("snapshotToken").GetString()! };
            var attempts = await Task.WhenAll(
                client.PostAsJsonAsync(reconciliationsPath, second),
                client.PostAsJsonAsync(reconciliationsPath, second with { PublicId = Guid.NewGuid() }));
            using var accepted = Assert.Single(attempts, attempt => attempt.IsSuccessStatusCode);
            using var conflicted = Assert.Single(attempts, attempt => attempt.StatusCode == HttpStatusCode.Conflict);
            var acceptedReview = await Data(accepted);
            Assert.Equal(2, acceptedReview.GetProperty("revision").GetInt32());
            Assert.Equal(0m, acceptedReview.GetProperty("difference").GetDecimal());
            Assert.Equal(3, acceptedReview.GetProperty("entryCount").GetInt32());

            await SignInAsync(client, school.Admin);
            using var institutionHistory = await client.GetAsync($"{reconciliationsPath}{query}");
            Assert.Equal(0, (await Data(institutionHistory)).GetProperty("total").GetInt32());
            using var campusHistory = await client.GetAsync($"{reconciliationsPath}{query}&campusPublicId={school.MainCampus}&page=2&pageSize=1");
            var history = await Data(campusHistory);
            Assert.Equal(2, history.GetProperty("total").GetInt32());
            Assert.Equal(first.PublicId, history.GetProperty("items")[0].GetProperty("publicId").GetGuid());

            await SignInAsync(client, departmentEmail);
            using var blockedDepartment = await client.GetAsync($"{reportPath}&departmentPublicId={otherDepartmentPublicId}");
            Assert.Equal(HttpStatusCode.NotFound, blockedDepartment.StatusCode);
            using var scopedDepartment = await client.GetAsync(reportPath);
            var departmentReport = await Data(scopedDepartment);
            Assert.Equal(departmentPublicId, departmentReport.GetProperty("scope").GetProperty("departmentPublicId").GetGuid());
            Assert.Equal(JsonValueKind.Null, departmentReport.GetProperty("latestReconciliation").ValueKind);
            var departmentReview = second with
            {
                PublicId = Guid.NewGuid(),
                DepartmentPublicId = departmentPublicId,
                ExpectedRevision = 0,
                SnapshotToken = departmentReport.GetProperty("snapshotToken").GetString()!,
            };
            using var saveDepartment = await client.PostAsJsonAsync(reconciliationsPath, departmentReview);
            Assert.Equal(1, (await Data(saveDepartment)).GetProperty("revision").GetInt32());
            await SignInAsync(client, school.Admin);
            using var departmentHistory = await client.GetAsync($"{reconciliationsPath}{query}&campusPublicId={school.MainCampus}&departmentPublicId={departmentPublicId}");
            Assert.Equal(1, (await Data(departmentHistory)).GetProperty("total").GetInt32());

            await SignInAsync(client, school.StudentAccount);
            using var studentWrite = await client.PostAsJsonAsync(reconciliationsPath, second);
            Assert.Equal(HttpStatusCode.Forbidden, studentWrite.StatusCode);
        }, async (db, school) =>
        {
            postingDb = db;
            var campus = await db.Campuses.SingleAsync(item => item.PublicId == school.MainCampus);
            var term = await db.AcademicTerms.SingleAsync(item => item.PublicId == school.Term);
            var student = await db.Students.Include(item => item.Program).SingleAsync(item => item.PublicId == school.StudentA);
            var department = new Department { PublicId = departmentPublicId, Name = "Technology", Code = "IT", InstitutionId = campus.InstitutionId };
            var otherDepartment = new Department { PublicId = otherDepartmentPublicId, Name = "Science", Code = "SCI", InstitutionId = campus.InstitutionId };
            student.Program!.Department = department;
            db.Add(Account(campus.InstitutionId, accountingEmail, "accounting", campus.Id));
            var departmentAccount = Account(campus.InstitutionId, departmentEmail, "accounting", campus.Id);
            departmentAccount.Department = department;
            db.AddRange(otherDepartment, departmentAccount);
            db.LedgerEntries.Add(CollectionEntry(student, term, "Payment", -100, "initial-payment", postedAt));
            await db.SaveChangesAsync();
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

    [PostgresFact]
    public async Task Workflow_permissions_are_institution_scoped_and_enrollment_requires_independent_confirmation()
    {
        await WithSchoolAsync(async (client, school) =>
        {
            await SignInAsync(client, school.Admin);
            using var rules = await client.PutAsJsonAsync("/api/v1/workflow/rules",
                new { requireAdmissionRecommendation = false, requireIndependentEnrollmentConfirmation = true });
            await Data(rules);
            using var restrict = await client.PutAsJsonAsync("/api/v1/workflow/permissions",
                new { operation = "enrollments.approve", role = "registrar", allowed = false });
            var permissions = (await Data(restrict)).GetProperty("permissions");
            Assert.Contains(permissions.EnumerateArray(), row => row.GetProperty("operation").GetString() == "enrollments.approve"
                && !row.GetProperty("allowed").GetBoolean());
            using var invalidRole = await client.PutAsJsonAsync("/api/v1/workflow/permissions",
                new { operation = "enrollments.approve", role = "student", allowed = true });
            Assert.Equal(HttpStatusCode.UnprocessableEntity, invalidRole.StatusCode);

            await SignInAsync(client, school.ForeignAdmin);
            using var foreignAccess = await client.GetAsync("/api/v1/workflow/access");
            var foreign = await Data(foreignAccess);
            Assert.Contains(foreign.GetProperty("operations").EnumerateArray(), item => item.GetString() == "enrollments.approve");
            Assert.False(foreign.GetProperty("rules").GetProperty("requireIndependentEnrollmentConfirmation").GetBoolean());

            await SignInAsync(client, school.ScopedAdmin);
            using var scopedConfiguration = await client.GetAsync("/api/v1/workflow/configuration");
            Assert.Equal(HttpStatusCode.Forbidden, scopedConfiguration.StatusCode);

            await SignInAsync(client, school.Registrar);
            var enrollment = await CreateSubmittedEnrollment(client, school.StudentA, school);
            var path = $"/api/v1/enrollments/{enrollment}";
            using var deniedApproval = await client.PostAsync($"{path}/approve", null);
            Assert.Equal(HttpStatusCode.Forbidden, deniedApproval.StatusCode);
            using var restrictedQueue = await client.GetAsync("/api/v1/enrollments/review");
            Assert.Equal(0, (await Data(restrictedQueue)).GetProperty("total").GetInt32());
            var registrarSession = client.DefaultRequestHeaders.Authorization;

            await SignInAsync(client, school.Admin);
            var adminSession = client.DefaultRequestHeaders.Authorization;
            using var allow = await client.PutAsJsonAsync("/api/v1/workflow/permissions",
                new { operation = "enrollments.approve", role = "registrar", allowed = true });
            await Data(allow);
            using var audit = await client.GetAsync("/api/v1/administration/overview");
            Assert.Contains("workflow.permission.updated", (await Data(audit)).GetRawText());

            client.DefaultRequestHeaders.Authorization = registrarSession;
            using var queue = await client.GetAsync("/api/v1/enrollments/review?pageSize=1");
            var pending = Assert.Single((await Data(queue)).GetProperty("items").EnumerateArray());
            Assert.Equal(enrollment, pending.GetProperty("publicId").GetGuid());
            using var approved = await client.PostAsync($"{path}/approve", null);
            Assert.True((await Data(approved)).GetProperty("approvedByCurrentUser").GetBoolean());
            using var sameApprover = await client.PostAsync($"{path}/confirm", null);
            Assert.Equal(HttpStatusCode.Conflict, sameApprover.StatusCode);

            await SignInAsync(client, school.StudentAccount);
            using var studentApproval = await client.PostAsync($"{path}/confirm", null);
            Assert.Equal(HttpStatusCode.Forbidden, studentApproval.StatusCode);
            using var studentQueue = await client.GetAsync("/api/v1/enrollments/review");
            Assert.Equal(HttpStatusCode.Forbidden, studentQueue.StatusCode);

            client.DefaultRequestHeaders.Authorization = adminSession;
            using var confirmed = await client.PostAsync($"{path}/confirm", null);
            Assert.Equal("Confirmed", (await Data(confirmed)).GetProperty("status").GetString());
            using var completeQueue = await client.GetAsync("/api/v1/enrollments/review");
            Assert.Equal(0, (await Data(completeQueue)).GetProperty("total").GetInt32());
        });
    }

    [PostgresFact]
    public async Task Restricted_workflow_operations_are_denied_before_feature_mutations()
    {
        await WithSchoolAsync(async (client, school) =>
        {
            var id = Guid.NewGuid();
            var operations = new (string Key, string Endpoint, object? Body)[]
            {
                ("admissions.recommend", $"admissions/{id}/recommendation", null),
                ("admissions.decide", $"admissions/{id}/decision", new { decision = "Accepted" }),
                ("enrollments.confirm", $"enrollments/{id}/confirm", null),
                ("grading.approve", $"faculty/offerings/{id}/approve", null),
                ("grading.publish", $"faculty/offerings/{id}/publish", null),
                ("grading.decide_correction", $"faculty/grade-corrections/{id}/decision", new { decision = "Approved" }),
                ("graduation.decide", $"graduation/approvals/{id}/decision", new { decision = "Approved" }),
                ("scholarships.decide", $"scholarships/applications/{id}/decision", new { decision = "Approved", awardAmount = 100 }),
                ("scholarships.allocate", $"scholarships/applications/{id}/allocations",
                    new { amount = 100, allocationType = "Tuition", reference = "workflow-test", idempotencyKey = "workflow-test" }),
            };
            await SignInAsync(client, school.Admin);
            foreach (var operation in operations)
            {
                using var disabled = await client.PutAsJsonAsync("/api/v1/workflow/permissions",
                    new { operation = operation.Key, role = "registrar", allowed = false });
                await Data(disabled);
            }

            await SignInAsync(client, school.Registrar);
            using var access = await client.GetAsync("/api/v1/workflow/access");
            var active = Assert.Single((await Data(access)).GetProperty("operations").EnumerateArray());
            Assert.Equal("enrollments.approve", active.GetString());
            foreach (var operation in operations)
            {
                var path = $"/api/v1/{operation.Endpoint}";
                using var response = operation.Body is null
                    ? await client.PostAsync(path, null)
                    : await client.PostAsJsonAsync(path, operation.Body);
                Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            }
        });
    }

    [PostgresFact]
    public async Task Accepted_applicant_keeps_the_submitted_checklist_and_can_enroll_with_one_student_record()
    {
        await WithSchoolAsync(async (client, school) =>
        {
            await SignInAsync(client, school.Admin);
            using var workflow = await client.PutAsJsonAsync("/api/v1/workflow/rules",
                new { requireAdmissionRecommendation = true, requireIndependentEnrollmentConfirmation = false });
            await Data(workflow);
            using var template = await client.PutAsJsonAsync("/api/v1/admissions/settings/requirements", new
            {
                code = "ID", name = "Identity document", isRequired = true, isActive = true, applicantType = "Freshman",
            });
            var requirementId = (await Data(template)).GetProperty("publicId").GetGuid();
            using var optional = await client.PutAsJsonAsync("/api/v1/admissions/settings/requirements", new
            {
                code = "TR", name = "Transfer credential", isRequired = true, isActive = true, applicantType = "Transferee",
            });
            await Data(optional);
            await SetAdmissionQuotaAsync(client, school, 0);

            await SignInAsync(client, school.ApplicantAccount);
            var id = await SubmitAdmissionAsync(client, school.MainCampus, school.Program);
            var otherCampusApplication = await SubmitAdmissionAsync(client, school.OtherCampus, school.Program);
            var applicantPath = $"/api/v1/portals/applicant/applications/{id}";
            using var prematureActivation = await client.PostAsJsonAsync($"{applicantPath}/activate-student", new { });
            Assert.Equal(HttpStatusCode.Conflict, prematureActivation.StatusCode);

            await SignInAsync(client, school.Admin);
            using var retire = await client.PutAsJsonAsync("/api/v1/admissions/settings/requirements", new
            {
                publicId = requirementId, code = "ID", name = "Updated identity document", isRequired = false, isActive = false,
            });
            await Data(retire);
            using var detail = await client.GetAsync($"/api/v1/admissions/{id}");
            var checklist = Assert.Single((await Data(detail)).GetProperty("requirements").EnumerateArray());
            Assert.Equal("Identity document", checklist.GetProperty("name").GetString());
            Assert.True(checklist.GetProperty("isRequired").GetBoolean());

            await SignInAsync(client, school.ForeignAdmin);
            using var outsideInstitution = await client.GetAsync($"/api/v1/admissions/{id}");
            Assert.Equal(HttpStatusCode.NotFound, outsideInstitution.StatusCode);
            using var outsideInstitutionDecision = await DecideAdmissionAsync(client, id, "Accepted");
            Assert.Equal(HttpStatusCode.NotFound, outsideInstitutionDecision.StatusCode);

            await SignInAsync(client, school.Registrar);
            using var outsideCampus = await DecideAdmissionAsync(client, otherCampusApplication, "Accepted");
            Assert.Equal(HttpStatusCode.NotFound, outsideCampus.StatusCode);
            using var unavailableSettings = await client.GetAsync("/api/v1/admissions/settings");
            Assert.Equal(HttpStatusCode.Forbidden, unavailableSettings.StatusCode);
            using var beforeVerification = await DecideAdmissionAsync(client, id, "Accepted");
            Assert.Equal(HttpStatusCode.Conflict, beforeVerification.StatusCode);
            using var conditional = await DecideAdmissionAsync(client, id, "ConditionallyAccepted", "Provide identity evidence.");
            Assert.False((await Data(conditional)).GetProperty("converted").GetBoolean());

            var verifyPath = $"/api/v1/admissions/{id}/requirements/{requirementId}/verify";
            using var noEvidence = await client.PostAsync(verifyPath, null);
            Assert.Equal(HttpStatusCode.Conflict, noEvidence.StatusCode);

            await SignInAsync(client, school.ApplicantAccount);
            using var form = new MultipartFormDataContent();
            form.Add(new StringContent("ID"), "documentType");
            form.Add(new ByteArrayContent(Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+a/1sAAAAASUVORK5CYII=")), "file", "identity.png");
            using var upload = await client.PostAsync($"{applicantPath}/files", form);
            var fileId = (await Data(upload)).GetProperty("publicId").GetGuid();

            await SignInAsync(client, school.Registrar);
            var fileStatusPath = $"/api/v1/admissions/{id}/documents/{fileId}/status";
            using var verifyFile = await client.PostAsJsonAsync(fileStatusPath, new { status = "Verified" });
            await Data(verifyFile);
            using var verify = await client.PostAsync(verifyPath, null);
            Assert.Equal("Verified", (await Data(verify)).GetProperty("requirements")[0].GetProperty("status").GetString());
            var recommendPath = $"/api/v1/admissions/{id}/recommendation";
            using var noRecommendation = await DecideAdmissionAsync(client, id, "Accepted");
            Assert.Equal(HttpStatusCode.Conflict, noRecommendation.StatusCode);
            Assert.Contains("recommendation", await noRecommendation.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
            using var recommendation = await client.PostAsync(recommendPath, null);
            var recommended = await Data(recommendation);
            Assert.True(recommended.GetProperty("recommendedByCurrentUser").GetBoolean());
            Assert.False(recommended.GetProperty("converted").GetBoolean());
            using var selfApproval = await DecideAdmissionAsync(client, id, "Accepted");
            Assert.Equal(HttpStatusCode.Conflict, selfApproval.StatusCode);
            Assert.Contains("different staff member", await selfApproval.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
            using var rejectFile = await client.PostAsJsonAsync(fileStatusPath, new { status = "Rejected" });
            var revoked = await Data(rejectFile);
            Assert.Equal("Pending", revoked.GetProperty("requirements")[0].GetProperty("status").GetString());
            Assert.Equal(JsonValueKind.Null, revoked.GetProperty("recommendedAtUtc").ValueKind);
            using var manualVerification = await client.PostAsJsonAsync(verifyPath, new { note = "Checked the original in person." });
            Assert.Equal("Verified", (await Data(manualVerification)).GetProperty("requirements")[0].GetProperty("status").GetString());
            using var newRecommendation = await client.PostAsync(recommendPath, null);
            await Data(newRecommendation);

            await SignInAsync(client, school.Admin);
            using var closedQuota = await DecideAdmissionAsync(client, id, "Accepted");
            Assert.Equal(HttpStatusCode.Conflict, closedQuota.StatusCode);
            Assert.Contains("quota", (await closedQuota.Content.ReadAsStringAsync()), StringComparison.OrdinalIgnoreCase);

            await SetAdmissionQuotaAsync(client, school, 1);
            using var accepted = await DecideAdmissionAsync(client, id, " accepted ");
            var acceptance = await Data(accepted);
            var studentId = acceptance.GetProperty("studentPublicId").GetGuid();
            Assert.NotEqual(school.ForeignMatchingStudent, studentId);
            using var replay = await DecideAdmissionAsync(client, id, "Accepted");
            var replayed = await Data(replay);
            Assert.Equal(studentId, replayed.GetProperty("studentPublicId").GetGuid());
            Assert.Single(replayed.GetProperty("decisions").EnumerateArray(), row => row.GetProperty("decision").GetString() == "Accepted");
            using var overwrite = await DecideAdmissionAsync(client, id, "Rejected", "Attempt to overwrite a completed decision.");
            Assert.Equal(HttpStatusCode.Conflict, overwrite.StatusCode);
            using var students = await client.GetAsync("/api/v1/students?search=applicant%40example.test");
            Assert.Equal(1, (await Data(students)).GetProperty("total").GetInt32());

            await SignInAsync(client, school.ApplicantAccount);
            using var applicantDetail = await client.GetAsync(applicantPath);
            Assert.True((await Data(applicantDetail)).GetProperty("canActivateStudent").GetBoolean());
            using var activation = await client.PostAsJsonAsync($"{applicantPath}/activate-student", new { });
            var session = await Data(activation);
            Assert.Equal("student", session.GetProperty("user").GetProperty("role").GetString());
            using var revokedSession = await client.GetAsync("/api/v1/portals/applicant");
            Assert.Equal(HttpStatusCode.Unauthorized, revokedSession.StatusCode);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.GetProperty("accessToken").GetString());
            using var studentPortal = await client.GetAsync("/api/v1/portals/student");
            Assert.Equal(studentId, (await Data(studentPortal)).GetProperty("publicId").GetGuid());
            using var enrollment = await client.PostAsJsonAsync("/api/v1/enrollments", new { studentPublicId = studentId, academicTermPublicId = school.Term });
            Assert.Equal("Draft", (await Data(enrollment)).GetProperty("status").GetString());
        });
    }

    [PostgresFact]
    public async Task Concurrent_admission_decisions_cannot_exceed_the_campus_program_quota()
    {
        await WithSchoolAsync(async (client, school) =>
        {
            await SignInAsync(client, school.ApplicantAccount);
            var first = await SubmitAdmissionAsync(client, school.MainCampus, school.Program);
            await SignInAsync(client, school.SecondApplicant);
            var second = await SubmitAdmissionAsync(client, school.MainCampus, school.Program);
            await SignInAsync(client, school.Admin);
            await SetAdmissionQuotaAsync(client, school, 1);
            var decisions = await Task.WhenAll(DecideAdmissionAsync(client, first, "Accepted"), DecideAdmissionAsync(client, second, "Accepted"));
            Assert.Single(decisions, item => item.IsSuccessStatusCode);
            Assert.Single(decisions, item => item.StatusCode == HttpStatusCode.Conflict);
            var unsuccessful = decisions[0].IsSuccessStatusCode ? second : first;
            using var retry = await DecideAdmissionAsync(client, unsuccessful, "Accepted");
            Assert.Equal(HttpStatusCode.Conflict, retry.StatusCode);
            using var settings = await client.GetAsync("/api/v1/admissions/settings");
            Assert.Equal(1, (await Data(settings)).GetProperty("quotas")[0].GetProperty("accepted").GetInt32());
        });
    }

    private static async Task<Guid> SubmitAdmissionAsync(HttpClient client, Guid campus, Guid program)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/portals/applicant/applications",
            new { campusPublicId = campus, programPublicId = program, type = "Freshman" });
        return (await Data(response)).GetProperty("publicId").GetGuid();
    }

    private static Task<HttpResponseMessage> DecideAdmissionAsync(HttpClient client, Guid id, string decision, string? reason = null) =>
        client.PostAsJsonAsync($"/api/v1/admissions/{id}/decision", new { decision, reason });

    private static async Task SetAdmissionQuotaAsync(HttpClient client, WorkflowSchool school, int limit)
    {
        using var response = await client.PutAsJsonAsync("/api/v1/admissions/settings/quotas",
            new { termPublicId = school.Term, campusPublicId = school.MainCampus, programPublicId = school.Program, seatLimit = limit });
        await Data(response);
    }

    private static async Task<HttpResponseMessage> ImportAsync(HttpClient client, string mode, string csv)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(csv, Encoding.UTF8, "text/csv"), "file", "students.csv");
        return await client.PostAsync($"/api/v1/imports/students/{mode}", form);
    }

    private static async Task<Guid> CreateApprovedEnrollment(HttpClient client, Guid studentId, WorkflowSchool school)
    {
        var id = await CreateSubmittedEnrollment(client, studentId, school);
        using var approve = await client.PostAsync($"/api/v1/enrollments/{id}/approve", null);
        Assert.Equal("Approved", (await Data(approve)).GetProperty("status").GetString());
        using var validate = await client.PostAsync($"/api/v1/enrollments/{id}/validate", null);
        Assert.True((await Data(validate)).GetProperty("isValid").GetBoolean());
        return id;
    }

    private static async Task<Guid> CreateSubmittedEnrollment(HttpClient client, Guid studentId, WorkflowSchool school)
    {
        using var draft = await client.PostAsJsonAsync("/api/v1/enrollments", new { studentPublicId = studentId, academicTermPublicId = school.Term });
        var id = (await Data(draft)).GetProperty("publicId").GetGuid();
        using var add = await client.PostAsJsonAsync($"/api/v1/enrollments/{id}/items", new { offeringPublicId = school.Offering });
        await Data(add);
        using var submit = await client.PostAsync($"/api/v1/enrollments/{id}/submit", null);
        await Data(submit);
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

    private static LedgerEntry CollectionEntry(Student student, AcademicTerm term, string type, decimal amount, string reference, DateTime postedAt) =>
        new()
        {
            Student = student,
            AcademicTerm = term,
            EntryType = type,
            Amount = amount,
            Reference = reference,
            IdempotencyKey = $"collection-test:{reference}",
            Description = type,
            PostedAtUtc = postedAt,
        };

    private static async Task<HttpResponseMessage> SendWebhookAsync(HttpClient client, string path, byte[] body, string secret, DateTimeOffset? signedAt = null)
    {
        var timestamp = (signedAt ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds();
        using var hmac = IncrementalHash.CreateHMAC(HashAlgorithmName.SHA256, Encoding.UTF8.GetBytes(secret));
        hmac.AppendData(Encoding.UTF8.GetBytes($"{timestamp}."));
        hmac.AppendData(body);
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = new ByteArrayContent(body) };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        request.Headers.Add("Paymongo-Signature", $"t={timestamp},te={Convert.ToHexString(hmac.GetHashAndReset())},li=");
        return await client.SendAsync(request);
    }

    private sealed class CheckoutFixture(string secretKey) : HttpMessageHandler
    {
        private readonly ConcurrentDictionary<Guid, CheckoutSession> sessions = new();
        private int creationCount;
        public int CreationCount => creationCount;
        public bool LoseCreationResponse { get; set; }
        public bool RejectCheckout { get; set; }
        public string GetSessionId(Guid reference) => sessions[reference].Id;
        public string GetUrl(Guid reference) => $"https://checkout.paymongo.com/{GetSessionId(reference)}";
        public long GetAmount(Guid reference) => sessions[reference].Amount;
        public void MarkPaid(Guid reference) => sessions[reference] = sessions[reference] with { Paid = true };

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal("api.paymongo.com", request.RequestUri!.Host);
            Assert.Equal("Basic", request.Headers.Authorization?.Scheme);
            Assert.Equal(Convert.ToBase64String(Encoding.UTF8.GetBytes(secretKey + ":")), request.Headers.Authorization?.Parameter);
            if (request.RequestUri.AbsolutePath == "/v2/checkout_sessions")
            {
                Assert.Equal(HttpMethod.Post, request.Method);
                Interlocked.Increment(ref creationCount);
                if (RejectCheckout)
                {
                    RejectCheckout = false;
                    return new(HttpStatusCode.UnprocessableEntity) { Content = JsonContent.Create(new { errors = new[] { new { code = "parameter_invalid" } } }) };
                }
                using var json = JsonDocument.Parse(await request.Content!.ReadAsStreamAsync(cancellationToken));
                var attributes = json.RootElement.GetProperty("data").GetProperty("attributes");
                var reference = Guid.ParseExact(attributes.GetProperty("reference_number").GetString()!, "N");
                Assert.Equal(reference.ToString("N"), Assert.Single(request.Headers.GetValues("Idempotency-Key")));
                var line = Assert.Single(attributes.GetProperty("line_items").EnumerateArray());
                Assert.Equal("PHP", line.GetProperty("currency").GetString());
                Assert.Equal("qrph", Assert.Single(attributes.GetProperty("payment_method_types").EnumerateArray()).GetString());
                Assert.False(attributes.GetProperty("pass_on_fees").GetBoolean());
                var session = sessions.GetOrAdd(reference, id => new($"cs_fixture{id:N}", line.GetProperty("amount").GetInt64()));
                if (LoseCreationResponse)
                {
                    LoseCreationResponse = false;
                    return new(HttpStatusCode.BadGateway);
                }
                return Ok(new { data = Resource(reference, session) });
            }

            var route = request.RequestUri.AbsolutePath.Split('/');
            Assert.Equal("v1", route[1]);
            Assert.Equal("checkout_sessions", route[2]);
            var match = sessions.Single(item => item.Value.Id == route[3]);
            if (route.Length > 4)
            {
                Assert.Equal("expire", route[4]);
                Assert.Equal(HttpMethod.Post, request.Method);
                if (match.Value.Paid) return new(HttpStatusCode.BadRequest);
                sessions[match.Key] = match.Value with { Expired = true };
            }
            else Assert.Equal(HttpMethod.Get, request.Method);
            return Ok(new { data = Resource(match.Key, sessions[match.Key]) });
        }

        public byte[] MakeWebhook(Guid reference, bool liveMode = false, long? amount = null, string currency = "PHP", bool wrapped = false)
        {
            var session = sessions[reference] with { Paid = true, Amount = amount ?? GetAmount(reference) };
            var attributes = new { type = "checkout_session.payment.paid", livemode = liveMode, data = Resource(reference, session, currency) };
            return wrapped
                ? JsonSerializer.SerializeToUtf8Bytes(new { event_type = "send.webhook", data = attributes })
                : JsonSerializer.SerializeToUtf8Bytes(new { data = new { type = "event", attributes } });
        }

        private object Resource(Guid reference, CheckoutSession session, string currency = "PHP") => new
        {
            id = session.Id,
            type = "checkout_session",
            attributes = new
            {
                reference_number = reference.ToString("N"),
                status = session.Expired ? "expired" : "active",
                checkout_url = GetUrl(reference),
                payments = session.Paid
                    ? new object[] { new { id = $"pay_fixture{reference:N}", attributes = new { status = "paid", amount = session.Amount, currency } } }
                    : [],
            }
        };

        private static HttpResponseMessage Ok(object value) => new(HttpStatusCode.OK) { Content = JsonContent.Create(value) };
        private sealed record CheckoutSession(string Id, long Amount, bool Expired = false, bool Paid = false);
    }

    private static async Task WithSchoolAsync(Func<HttpClient, WorkflowSchool, Task> run, Func<AppDbContext, WorkflowSchool, Task>? seed = null,
        Action<IWebHostBuilder>? configure = null)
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
            await using var baseFactory = new ApiFactory(options.ConnectionString);
            await using var configuredFactory = configure is null ? null : baseFactory.WithWebHostBuilder(configure);
            var factory = configuredFactory ?? baseFactory;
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
            var scopedAdmin = Account(institution.Id, "campus-admin@example.test", "admin", campus.Id);
            var student = Account(institution.Id, first.Email, "student", campus.Id);
            var applicantAccount = Account(institution.Id, "applicant@example.test", "applicant", null);
            var applicant = new Applicant { InstitutionId = institution.Id, Account = applicantAccount, FirstName = "Test", LastName = "Applicant", Email = applicantAccount.Email };
            var secondApplicantAccount = Account(institution.Id, "second-applicant@example.test", "applicant", null);
            var secondApplicant = new Applicant { InstitutionId = institution.Id, Account = secondApplicantAccount, FirstName = "Second", LastName = "Applicant", Email = secondApplicantAccount.Email };
            var foreignInstitution = new Institution { Name = "Different Test Institution" };
            db.Institutions.Add(foreignInstitution);
            await db.SaveChangesAsync();
            var foreignCampus = new Campus { Name = "Foreign campus", Code = "MAIN", InstitutionId = foreignInstitution.Id };
            var foreignProgram = new AcademicProgram { Name = "Foreign program", Code = "BSIT", InstitutionId = foreignInstitution.Id };
            var foreignAdmin = Account(foreignInstitution.Id, "outside-registrar@example.test", "registrar", null);
            var foreignMatchingStudent = new Student { StudentNumber = "FOREIGN", Campus = foreignCampus, Program = foreignProgram, FirstName = "Other", LastName = "Tenant", Email = applicantAccount.Email };
            db.AddRange(offering, first, second, outsider, registrar, admin, scopedAdmin, student, applicant, secondApplicant, foreignAdmin, foreignMatchingStudent);
            await db.SaveChangesAsync();
            var school = new WorkflowSchool(first.PublicId, second.PublicId, outsider.PublicId, term.PublicId, offering.PublicId, registrar.Email, admin.Email, student.Email, applicantAccount.Email,
                campus.PublicId, otherCampus.PublicId, program.PublicId, secondApplicantAccount.Email, foreignAdmin.Email, foreignMatchingStudent.PublicId, scopedAdmin.Email);
            if (seed is not null) await seed(db, school);
            using var client = factory.CreateClient();
            await run(client, school);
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

    private sealed record WorkflowSchool(Guid StudentA, Guid StudentB, Guid OtherCampusStudent, Guid Term, Guid Offering, string Registrar, string Admin, string StudentAccount, string ApplicantAccount, Guid MainCampus, Guid OtherCampus, Guid Program,
        string SecondApplicant, string ForeignAdmin, Guid ForeignMatchingStudent, string ScopedAdmin);
}

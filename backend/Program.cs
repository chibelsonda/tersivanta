using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using FluentValidation;
using System.Text;
using System.Threading.RateLimiting;
using Tersivanta.Api.Data;
using Tersivanta.Api.Common.Api;
using Tersivanta.Api.Common.Security;
using Tersivanta.Api.Data.Seeding;
using Tersivanta.Api.Features.Administration.Services;
using Tersivanta.Api.Middleware;

var builder = WebApplication.CreateBuilder(args);
var isTesting = builder.Environment.IsEnvironment("Testing");
builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);
builder.Services.AddControllers();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 120,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true,
            }));
    options.OnRejected = async (context, _) =>
    {
        context.HttpContext.Response.ContentType = "application/json";
        await context.HttpContext.Response.WriteAsJsonAsync(ApiResponse.Fail("Too many requests. Try again later.", new ApiError("RATE_LIMITED", context.HttpContext.TraceIdentifier)), context.HttpContext.RequestAborted);
    };
});
var signingKey = builder.Configuration["TERSIVANTA_JWT_SIGNING_KEY"]
    ?? (builder.Environment.IsDevelopment() || isTesting ? "tersivanta-development-signing-key-change-me-32-chars" : throw new InvalidOperationException("TERSIVANTA_JWT_SIGNING_KEY must be configured outside development."));
builder.Services.AddAuthentication("Bearer").AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.Events = new() { OnTokenValidated = InstitutionAccess.ValidateAccountAsync };
    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = "Tersivanta.Api",
        ValidateAudience = true,
        ValidAudience = "Tersivanta.Web",
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
    };
});
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(WorkflowPermissions.Manage, policy => policy.RequireAuthenticatedUser()
        .RequireAssertion(context => WorkflowPermissions.CanManage(context.User)));
    foreach (var operation in WorkflowPermissions.Catalog)
        options.AddPolicy(operation.Key, policy => policy.RequireAuthenticatedUser()
            .AddRequirements(new WorkflowPermissionRequirement(operation.Key)));
});
builder.Services.AddScoped<IAuthorizationHandler, WorkflowPermissionHandler>();
builder.Services.AddScoped<WorkflowAccessService>();
var configuredConnectionString = builder.Configuration.GetConnectionString("Default")
    ?? builder.Configuration["TERSIVANTA_CONNECTION_STRING"];
if (string.IsNullOrWhiteSpace(configuredConnectionString) && !isTesting)
{
    throw new InvalidOperationException("A database connection string must be configured through ConnectionStrings:Default or TERSIVANTA_CONNECTION_STRING.");
}

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(
    configuredConnectionString
        ?? "Host=localhost;Port=5432;Database=tersivanta_test;Username=postgres;Password=postgres"));
builder.Services.AddScoped<Tersivanta.Api.Features.Dashboard.Services.DashboardService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Students.Services.StudentService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Students.Services.StudentAcademicHistoryService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Admissions.Services.AdmissionService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Admissions.Services.AdmissionConfigurationService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Enrollments.Services.EnrollmentService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Academic.Services.AcademicCatalogService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Scheduling.Services.SchedulingService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Finance.Services.FinanceService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Finance.Services.CollectionService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Finance.Services.PaymentMethodService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Finance.Services.HostedCheckoutService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Finance.Services.PayMongoConfiguration>();
builder.Services.AddHttpClient<Tersivanta.Api.Features.Finance.Services.PayMongoClient>(client =>
    {
        client.Timeout = TimeSpan.FromSeconds(12);
        client.MaxResponseContentBufferSize = 1024 * 1024;
    })
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddScoped<Tersivanta.Api.Features.Finance.Services.TuitionScheduleService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Finance.Services.InstallmentService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Scholarships.Services.ScholarshipService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Faculty.Services.FacultyGradingService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Registrar.Services.RegistrarService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Graduation.Services.GraduationService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Services.Services.ServiceDeskService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Reports.Services.ReportService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Reports.Services.ReportDatasetService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Administration.Services.AdministrationService>();
builder.Services.AddHttpClient<Tersivanta.Api.Features.Identity.Services.IIdentityEmailSender, Tersivanta.Api.Features.Identity.Services.IdentityEmailSender>();
builder.Services.AddScoped<Tersivanta.Api.Features.Identity.Services.AuthService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Portals.Services.PortalService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Administration.Services.InstitutionSettingsService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Notifications.Services.NotificationService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Imports.Services.InstitutionImportService>();
builder.Services.AddHttpContextAccessor();
var configuredOrigins = builder.Configuration["TERSIVANTA_ALLOWED_ORIGINS"]?
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [];
if (configuredOrigins.Length == 0 && !builder.Environment.IsDevelopment() && !isTesting)
{
    throw new InvalidOperationException("TERSIVANTA_ALLOWED_ORIGINS must be configured outside development.");
}

builder.Services.AddCors(options => options.AddPolicy("frontend", policy =>
{
    policy.AllowAnyHeader().AllowAnyMethod().AllowCredentials();
    if (configuredOrigins.Length > 0)
    {
        policy.WithOrigins(configuredOrigins);
    }
    else
    {
        policy.SetIsOriginAllowed(origin => Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.Host is "localhost" or "127.0.0.1");
    }
}));

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await DemoSeeder.SeedAsync(db);
}

app.UseCors("frontend");
app.UseRateLimiter();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<ApiStatusCodeMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<AuditRequestMiddleware>();
app.MapHealthChecks("/health");
app.MapControllers();
await app.RunAsync();

public partial class Program;

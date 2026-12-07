using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using FluentValidation;
using System.Text;
using Tersivanta.Api.Data;
using Tersivanta.Api.Data.Seeding;
using Tersivanta.Api.Middleware;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);
builder.Services.AddControllers();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();
var signingKey = builder.Configuration["TERSIVANTA_JWT_SIGNING_KEY"]
    ?? (builder.Environment.IsDevelopment() ? "tersivanta-development-signing-key-change-me-32-chars" : throw new InvalidOperationException("TERSIVANTA_JWT_SIGNING_KEY must be configured outside development."));
builder.Services.AddAuthentication("Bearer").AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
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
builder.Services.AddAuthorization();
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(
    builder.Configuration.GetConnectionString("Default")
        ?? builder.Configuration["TERSIVANTA_CONNECTION_STRING"]
        ?? "Host=localhost;Port=5432;Database=tersivanta;Username=postgres;Password=postgres"));
builder.Services.AddScoped<Tersivanta.Api.Features.Dashboard.Services.DashboardService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Students.Services.StudentService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Admissions.Services.AdmissionService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Enrollments.Services.EnrollmentService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Academic.Services.AcademicCatalogService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Scheduling.Services.SchedulingService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Finance.Services.FinanceService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Scholarships.Services.ScholarshipService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Faculty.Services.FacultyGradingService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Registrar.Services.RegistrarService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Graduation.Services.GraduationService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Services.Services.ServiceDeskService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Reports.Services.ReportService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Administration.Services.AdministrationService>();
builder.Services.AddScoped<Tersivanta.Api.Features.Identity.Services.AuthService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddCors(options => options.AddPolicy("frontend", policy => policy
    .AllowAnyHeader().AllowAnyMethod().AllowCredentials().SetIsOriginAllowed(origin => origin.Contains("localhost"))));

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
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<ApiStatusCodeMiddleware>();
app.MapHealthChecks("/health");
app.MapControllers();
await app.RunAsync();

public partial class Program;

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Tersivanta.Api.Features.Administration.Services;

namespace Tersivanta.Api.Common.Security;

public static class WorkflowPermissions
{
    public const string Manage = "workflow.manage";
    public const string RecommendAdmission = "admissions.recommend";
    public const string DecideAdmission = "admissions.decide";
    public const string ApproveEnrollment = "enrollments.approve";
    public const string ConfirmEnrollment = "enrollments.confirm";
    public const string ApproveGrades = "grading.approve";
    public const string PublishGrades = "grading.publish";
    public const string DecideGradeCorrection = "grading.decide_correction";
    public const string DecideGraduation = "graduation.decide";
    public const string DecideScholarship = "scholarships.decide";
    public const string AllocateScholarship = "scholarships.allocate";

    public static IReadOnlyList<Operation> Catalog { get; } =
    [
        new(RecommendAdmission, "Recommend admission", ["registrar", "admission_officer"]),
        new(DecideAdmission, "Record admission decisions", ["registrar", "admission_officer"]),
        new(ApproveEnrollment, "Approve enrollment", ["registrar"]),
        new(ConfirmEnrollment, "Confirm enrollment", ["registrar"]),
        new(ApproveGrades, "Approve grades", ["registrar"]),
        new(PublishGrades, "Publish grades", ["registrar"]),
        new(DecideGradeCorrection, "Decide grade corrections", ["registrar"]),
        new(DecideGraduation, "Decide graduation approvals", ["registrar"]),
        new(DecideScholarship, "Decide scholarship awards", ["registrar", "scholarship_officer"]),
        new(AllocateScholarship, "Allocate scholarship funds", ["registrar"]),
    ];

    public static bool IsManagedRole(string? operation, string? role) =>
        Catalog.Any(entry => entry.Key == operation && entry.Roles.Any(candidate => candidate == role));

    public static bool CanManage(ClaimsPrincipal user) => user.IsInRole("admin")
        && !user.HasClaim(claim => claim.Type is InstitutionAccess.CampusClaim or InstitutionAccess.DepartmentClaim
            or InstitutionAccess.ClearanceOfficeClaim);

    public sealed record Operation(string Key, string Label, IReadOnlyList<string> Roles);
}

public sealed record WorkflowPermissionRequirement(string Operation) : IAuthorizationRequirement;

public sealed class WorkflowPermissionHandler(WorkflowAccessService access, IHttpContextAccessor request)
    : AuthorizationHandler<WorkflowPermissionRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, WorkflowPermissionRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated == true
            && await access.AllowsAsync(context.User, requirement.Operation, request.HttpContext?.RequestAborted ?? default))
            context.Succeed(requirement);
    }
}

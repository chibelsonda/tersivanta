namespace Tersivanta.Api.Features.Administration.Responses;

public sealed record WorkflowRulesResponse(bool RequireAdmissionRecommendation, bool RequireIndependentEnrollmentConfirmation);

public sealed record WorkflowPermissionResponse(string Operation, string Label, string Role, bool Allowed);

public sealed record WorkflowConfigurationResponse(WorkflowRulesResponse Rules, IReadOnlyList<WorkflowPermissionResponse> Permissions);

public sealed record WorkflowAccessResponse(WorkflowRulesResponse Rules, IReadOnlyList<string> Operations, bool CanManage);

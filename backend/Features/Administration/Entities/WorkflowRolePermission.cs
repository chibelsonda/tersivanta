namespace Tersivanta.Api.Features.Administration.Entities;

public sealed class WorkflowRolePermission
{
    public long InstitutionId { get; set; }
    public required string Operation { get; set; }
    public required string Role { get; set; }
    public Institution.Entities.Institution? Institution { get; set; }
}

namespace Tersivanta.Api.Features.Administration.Responses;

public sealed record OrganizationUnitResponse(Guid PublicId, string Type, string Code, string Name, Guid? ParentPublicId);
public sealed record ProgramDepartmentResponse(Guid PublicId, string Name, Guid? DepartmentPublicId);
public sealed record InstitutionOrganizationResponse(IReadOnlyList<OrganizationUnitResponse> Units, IReadOnlyList<ProgramDepartmentResponse> Programs);

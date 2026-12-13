namespace Tersivanta.Api.Features.Reports.Requests;

public sealed record ReportDatasetQuery(Guid? TermPublicId, Guid? CampusPublicId, Guid? DepartmentPublicId, Guid? ProgramPublicId,
    DateOnly? From, DateOnly? To, int Page = 1, int PageSize = 25);

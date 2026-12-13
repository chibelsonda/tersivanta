namespace Tersivanta.Api.Features.Imports.Responses;

public sealed record ImportTemplateResponse(string Dataset, string[] Columns);
public sealed record ImportRowError(int Row, string Message);
public sealed record ImportPreviewResponse(int RowCount, IReadOnlyList<ImportRowError> Errors, IReadOnlyList<string[]> Sample, int ImportedRows);
public sealed record ImportHistoryResponse(Guid PublicId, string Dataset, int ImportedRows, DateTime ImportedAtUtc);

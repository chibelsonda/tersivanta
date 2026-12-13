namespace Tersivanta.Api.Features.Reports.Responses;

public sealed record ReportTermResponse(Guid PublicId, string Label, bool IsCurrent);

public sealed record ReportMetricResponse(string Key, string Label, decimal Value, string Format);

public sealed record ReportBreakdownResponse(string Label, int Count, decimal Units);

public sealed record ReportStatusResponse(string Status, int Count);

public sealed record ReportsOverviewResponse(
    ReportTermResponse SelectedTerm,
    IReadOnlyList<ReportTermResponse> Terms,
    IReadOnlyList<ReportMetricResponse> Metrics,
    IReadOnlyList<ReportBreakdownResponse> EnrollmentByProgram,
    IReadOnlyList<ReportStatusResponse> AdmissionsByStatus,
    int PublishedGrades,
    int TotalGrades);

public sealed record ReportDatasetResponse(IReadOnlyList<string> Columns, IReadOnlyList<string[]> Rows, int Total);
public sealed record ReportFilterOption(Guid PublicId, string Label);
public sealed record ReportFilterOptions(IReadOnlyList<ReportFilterOption> Campuses, IReadOnlyList<ReportFilterOption> Departments, IReadOnlyList<ReportFilterOption> Programs);

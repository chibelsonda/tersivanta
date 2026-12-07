namespace Tersivanta.Api.Features.Dashboard.Responses;

public sealed record DashboardMetricResponse(string Key, string Label, int Value, string Trend, string Tone);

public sealed record DashboardTrendResponse(string Label, int Value);

public sealed record DashboardWorkQueueItemResponse(string Label, string Detail, int Count, string Route);

public sealed record DashboardSummaryResponse(
    string InstitutionName,
    string CampusName,
    string AcademicTerm,
    IReadOnlyList<DashboardMetricResponse> Metrics,
    IReadOnlyList<DashboardTrendResponse> EnrollmentTrend,
    IReadOnlyList<DashboardWorkQueueItemResponse> WorkQueue);

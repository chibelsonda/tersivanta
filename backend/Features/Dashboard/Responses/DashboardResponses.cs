namespace Tersivanta.Api.Features.Dashboard.Responses;

public sealed record DashboardMetricResponse(string Key, string Label, decimal Value, string Trend, string Tone, string? Currency = null);

public sealed record DashboardTrendResponse(string Label, int Value);

public sealed record DashboardWorkQueueItemResponse(string Label, string Detail, int Count, string Route);

public sealed record DashboardFilterOption(Guid PublicId, string Label);

public sealed record DashboardSummaryResponse(
    string InstitutionName,
    string CampusName,
    string AcademicTerm,
    IReadOnlyList<DashboardMetricResponse> Metrics,
    IReadOnlyList<DashboardTrendResponse> EnrollmentTrend,
    IReadOnlyList<DashboardWorkQueueItemResponse> WorkQueue,
    IReadOnlyList<DashboardFilterOption> Campuses,
    IReadOnlyList<DashboardFilterOption> Terms,
    Guid? SelectedTermPublicId);

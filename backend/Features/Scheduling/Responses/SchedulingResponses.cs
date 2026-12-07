namespace Tersivanta.Api.Features.Scheduling.Responses;

public sealed record SchedulingTermResponse(Guid PublicId, string Label);

public sealed record ScheduledOfferingResponse(
    Guid PublicId,
    string SubjectCode,
    string SubjectTitle,
    string Section,
    decimal Units,
    int Capacity,
    int AvailableSeats,
    string MeetingDays,
    TimeSpan? StartTime,
    TimeSpan? EndTime,
    string RoomCode,
    string InstructorName);

public sealed record SchedulingOverviewResponse(
    SchedulingTermResponse? Term,
    IReadOnlyList<ScheduledOfferingResponse> Offerings);

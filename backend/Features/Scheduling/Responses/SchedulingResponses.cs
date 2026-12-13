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

public sealed record ClassroomResponse(Guid PublicId, Guid CampusPublicId, string Code, int Capacity, bool IsLaboratory);
public sealed record SchedulingOption(Guid PublicId, string Label);
public sealed record SchedulingOptions(IReadOnlyList<SchedulingOption> Campuses, IReadOnlyList<SchedulingOption> Subjects, IReadOnlyList<ClassroomResponse> Rooms);

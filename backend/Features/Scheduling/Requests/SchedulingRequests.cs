using FluentValidation;

namespace Tersivanta.Api.Features.Scheduling.Requests;

public sealed record UpdateOfferingScheduleRequest(
    string MeetingDays,
    TimeSpan? StartTime,
    TimeSpan? EndTime,
    string RoomCode,
    string InstructorName);

public sealed class UpdateOfferingScheduleRequestValidator : AbstractValidator<UpdateOfferingScheduleRequest>
{
    public UpdateOfferingScheduleRequestValidator()
    {
        RuleFor(request => request.MeetingDays)
            .NotEmpty()
            .Matches("^[MTWHFSU]+$")
            .WithMessage("Meeting days must use M, T, W, H, F, S or U.");
        RuleFor(request => request.StartTime).NotNull();
        RuleFor(request => request.EndTime).NotNull();
        RuleFor(request => request)
            .Must(request => request.StartTime.HasValue && request.EndTime.HasValue && request.StartTime < request.EndTime)
            .WithMessage("End time must be later than start time.");
        RuleFor(request => request.RoomCode).NotEmpty().MaximumLength(40);
        RuleFor(request => request.InstructorName).NotEmpty().MaximumLength(160);
    }
}

public sealed record CreateClassroomRequest(Guid CampusPublicId, string Code, int Capacity, bool IsLaboratory);

public sealed class CreateClassroomRequestValidator : AbstractValidator<CreateClassroomRequest>
{
    public CreateClassroomRequestValidator()
    {
        RuleFor(request => request.CampusPublicId).NotEmpty();
        RuleFor(request => request.Code).NotEmpty().MaximumLength(40);
        RuleFor(request => request.Capacity).InclusiveBetween(1, 1000);
    }
}

public sealed record CreateClassOfferingRequest(Guid CampusPublicId, Guid SubjectPublicId, string Section, int Capacity, bool RequiresLaboratory);

public sealed class CreateClassOfferingRequestValidator : AbstractValidator<CreateClassOfferingRequest>
{
    public CreateClassOfferingRequestValidator()
    {
        RuleFor(request => request.CampusPublicId).NotEmpty();
        RuleFor(request => request.SubjectPublicId).NotEmpty();
        RuleFor(request => request.Section).NotEmpty().MaximumLength(40);
        RuleFor(request => request.Capacity).InclusiveBetween(1, 1000);
    }
}

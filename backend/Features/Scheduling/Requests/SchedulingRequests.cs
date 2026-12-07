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

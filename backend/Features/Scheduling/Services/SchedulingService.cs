using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Academic.Entities;
using Tersivanta.Api.Features.Scheduling.Requests;
using Tersivanta.Api.Features.Scheduling.Responses;

namespace Tersivanta.Api.Features.Scheduling.Services;

public sealed class SchedulingService(AppDbContext db)
{
    public async Task<SchedulingOverviewResponse> GetAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var term = await db.AcademicTerms
            .AsNoTracking()
            .Where(item => item.IsCurrent && item.InstitutionId == institutionId)
            .Select(item => new SchedulingTermResponse(item.PublicId, item.Label))
            .SingleOrDefaultAsync(cancellationToken);

        if (term is null)
        {
            return new(null, []);
        }

        var offerings = await db.ClassOfferings
            .AsNoTracking()
            .Where(item => item.AcademicTerm!.IsCurrent && item.AcademicTerm.InstitutionId == institutionId)
            .OrderBy(item => item.MeetingDays)
            .ThenBy(item => item.StartTime)
            .ThenBy(item => item.SectionCode)
            .Select(item => new ScheduledOfferingResponse(
                item.PublicId,
                item.Subject!.Code,
                item.Subject.Title,
                item.SectionCode,
                item.Subject.Units,
                item.Capacity,
                item.Capacity - item.ReservedSeats,
                item.MeetingDays,
                item.StartTime,
                item.EndTime,
                item.RoomCode,
                item.InstructorName))
            .ToListAsync(cancellationToken);

        return new(term, offerings);
    }

    public async Task<ScheduledOfferingResponse> UpdateAsync(ClaimsPrincipal user, Guid publicId, UpdateOfferingScheduleRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var offering = await db.ClassOfferings
            .Include(item => item.Subject)
            .Include(item => item.AcademicTerm)
            .SingleOrDefaultAsync(item => item.PublicId == publicId && item.AcademicTerm!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The class offering was not found in the authorized scope.");

        var meetingDays = request.MeetingDays.Trim().ToUpperInvariant();
        var roomCode = request.RoomCode.Trim();
        var instructorName = request.InstructorName.Trim();
        var conflicts = await db.ClassOfferings
            .AsNoTracking()
            .Include(item => item.Subject)
            .Where(item => item.AcademicTermId == offering.AcademicTermId && item.Id != offering.Id)
            .ToListAsync(cancellationToken);
        var conflict = conflicts.FirstOrDefault(item => Overlaps(item, meetingDays, request.StartTime!.Value, request.EndTime!.Value, roomCode, instructorName));

        if (conflict is not null)
        {
            var reason = string.Equals(conflict.RoomCode, roomCode, StringComparison.OrdinalIgnoreCase)
                ? $"Room {roomCode} is already booked by {conflict.Subject?.Code} · {conflict.SectionCode}."
                : $"Instructor {instructorName} already has an overlapping class in {conflict.SectionCode}.";
            throw new InvalidOperationException(reason);
        }

        offering.MeetingDays = meetingDays;
        offering.StartTime = request.StartTime;
        offering.EndTime = request.EndTime;
        offering.RoomCode = roomCode;
        offering.InstructorName = instructorName;
        offering.RowVersion = Guid.NewGuid().ToByteArray();
        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(offering);
    }

    private static bool Overlaps(ClassOffering item, string meetingDays, TimeSpan startTime, TimeSpan endTime, string roomCode, string instructorName)
    {
        if (!item.StartTime.HasValue || !item.EndTime.HasValue || !HasSharedMeetingDay(item.MeetingDays, meetingDays))
        {
            return false;
        }

        if (item.StartTime.Value >= endTime || startTime >= item.EndTime.Value)
        {
            return false;
        }

        return string.Equals(item.RoomCode, roomCode, StringComparison.OrdinalIgnoreCase)
            || string.Equals(item.InstructorName, instructorName, StringComparison.OrdinalIgnoreCase);
    }

    private static bool HasSharedMeetingDay(string existingDays, string requestedDays) => existingDays.Any(requestedDays.Contains);

    private static ScheduledOfferingResponse ToResponse(ClassOffering item) => new(
        item.PublicId,
        item.Subject?.Code ?? "",
        item.Subject?.Title ?? "",
        item.SectionCode,
        item.Subject?.Units ?? 0,
        item.Capacity,
        item.Capacity - item.ReservedSeats,
        item.MeetingDays,
        item.StartTime,
        item.EndTime,
        item.RoomCode,
        item.InstructorName);

    private static long RequireInstitutionId(ClaimsPrincipal user) => long.TryParse(user.FindFirstValue("institution_id"), out var institutionId)
        ? institutionId
        : throw new UnauthorizedAccessException("The session has no institution scope.");
}

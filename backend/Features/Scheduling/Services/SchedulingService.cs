using System.Data;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Tersivanta.Api.Data;
using Tersivanta.Api.Features.Academic.Entities;
using Tersivanta.Api.Features.Scheduling.Requests;
using Tersivanta.Api.Features.Scheduling.Responses;

namespace Tersivanta.Api.Features.Scheduling.Services;

public sealed class SchedulingService(AppDbContext db)
{
    public async Task<SchedulingOptions> OptionsAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var campuses = await db.Campuses.Where(item => item.InstitutionId == institutionId).OrderBy(item => item.Name)
            .Select(item => new SchedulingOption(item.PublicId, item.Name)).ToListAsync(cancellationToken);
        var subjects = await db.Subjects.Where(item => item.InstitutionId == institutionId).OrderBy(item => item.Code)
            .Select(item => new SchedulingOption(item.PublicId, item.Code + " · " + item.Title)).ToListAsync(cancellationToken);
        var classrooms = await db.Classrooms.Where(item => item.Campus!.InstitutionId == institutionId).OrderBy(item => item.Code)
            .Select(item => new ClassroomResponse(item.PublicId, item.Campus!.PublicId, item.Code, item.Capacity, item.IsLaboratory))
            .ToListAsync(cancellationToken);
        return new(campuses, subjects, classrooms);
    }

    public async Task<ClassroomResponse> CreateRoomAsync(ClaimsPrincipal user, CreateClassroomRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var campus = await db.Campuses.SingleOrDefaultAsync(item => item.PublicId == request.CampusPublicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The campus was not found.");
        var room = new Classroom { CampusId = campus.Id, Code = request.Code.Trim().ToUpperInvariant(), Capacity = request.Capacity, IsLaboratory = request.IsLaboratory };
        db.Classrooms.Add(room);
        await db.SaveChangesAsync(cancellationToken);
        return new(room.PublicId, campus.PublicId, room.Code, room.Capacity, room.IsLaboratory);
    }

    public async Task<ScheduledOfferingResponse> CreateOfferingAsync(ClaimsPrincipal user, CreateClassOfferingRequest request, CancellationToken cancellationToken)
    {
        var institutionId = RequireInstitutionId(user);
        var term = await db.AcademicTerms.SingleOrDefaultAsync(item => item.InstitutionId == institutionId && item.IsCurrent, cancellationToken)
            ?? throw new InvalidOperationException("Configure a current term before creating offerings.");
        var campus = await db.Campuses.SingleOrDefaultAsync(item => item.PublicId == request.CampusPublicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The campus was not found.");
        var subject = await db.Subjects.SingleOrDefaultAsync(item => item.PublicId == request.SubjectPublicId && item.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The subject was not found.");
        var section = request.Section.Trim().ToUpperInvariant();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        if (await db.ClassOfferings.AnyAsync(item => item.AcademicTermId == term.Id && item.CampusId == campus.Id
            && item.SubjectId == subject.Id && item.SectionCode == section, cancellationToken))
            throw new InvalidOperationException("This section already offers the subject.");
        var offering = new ClassOffering
        {
            AcademicTermId = term.Id,
            CampusId = campus.Id,
            Subject = subject,
            SectionCode = section,
            Capacity = request.Capacity,
            RequiresLaboratory = request.RequiresLaboratory
        };
        db.ClassOfferings.Add(offering);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToResponse(offering);
    }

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

        var facultyOnly = user.IsInRole("faculty");
        var facultyEmail = user.FindFirstValue(ClaimTypes.Email);
        var offerings = await db.ClassOfferings
            .AsNoTracking()
            .Where(item => item.AcademicTerm!.IsCurrent && item.AcademicTerm.InstitutionId == institutionId
                && (!facultyOnly || (facultyEmail != null && item.FacultyAssignments.Any(assignment =>
                    assignment.FacultyMember!.InstitutionId == institutionId && assignment.FacultyMember.Email.ToLower() == facultyEmail))))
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
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var institutionId = RequireInstitutionId(user);
        var offering = await db.ClassOfferings
            .Include(item => item.Subject)
            .Include(item => item.AcademicTerm)
            .SingleOrDefaultAsync(item => item.PublicId == publicId && item.AcademicTerm!.InstitutionId == institutionId, cancellationToken)
            ?? throw new KeyNotFoundException("The class offering was not found in the authorized scope.");

        var meetingDays = request.MeetingDays.Trim().ToUpperInvariant();
        var roomCode = request.RoomCode.Trim().ToUpperInvariant();
        var room = await db.Classrooms.SingleOrDefaultAsync(item => item.CampusId == offering.CampusId && item.Code == roomCode, cancellationToken);
        if (offering.CampusId != null && room is null && !roomCode.Equals(offering.RoomCode, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Select a configured room at this campus.");
        if (room != null && (room.Capacity < offering.Capacity || (offering.RequiresLaboratory && !room.IsLaboratory)))
            throw new InvalidOperationException("The room does not meet the section’s capacity or laboratory requirement.");
        if (room is null && offering.RequiresLaboratory)
            throw new InvalidOperationException("This section requires a configured laboratory.");
        var instructorName = request.InstructorName.Trim();
        var conflicts = await db.ClassOfferings
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(item => item.Subject)
            .Where(item => item.AcademicTermId == offering.AcademicTermId && item.Id != offering.Id)
            .ToListAsync(cancellationToken);
        var conflict = conflicts.FirstOrDefault(item => Overlaps(item, offering.CampusId, meetingDays, request.StartTime!.Value, request.EndTime!.Value, roomCode, instructorName));

        if (conflict is not null)
        {
            var reason = conflict.CampusId == offering.CampusId && string.Equals(conflict.RoomCode, roomCode, StringComparison.OrdinalIgnoreCase)
                ? $"Room {roomCode} already has a booking at that time."
                : $"Instructor {instructorName} already has a class at that time.";
            throw new InvalidOperationException(reason);
        }

        offering.MeetingDays = meetingDays;
        offering.StartTime = request.StartTime;
        offering.EndTime = request.EndTime;
        offering.RoomCode = roomCode;
        offering.ClassroomId = room?.Id;
        offering.InstructorName = instructorName;
        offering.RowVersion = Guid.NewGuid().ToByteArray();
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToResponse(offering);
    }

    private static bool Overlaps(ClassOffering item, long? campusId, string meetingDays, TimeSpan startTime, TimeSpan endTime, string roomCode, string instructorName)
    {
        if (!item.StartTime.HasValue || !item.EndTime.HasValue || !HasSharedMeetingDay(item.MeetingDays, meetingDays))
        {
            return false;
        }

        if (item.StartTime.Value >= endTime || startTime >= item.EndTime.Value)
        {
            return false;
        }

        return (item.CampusId == campusId && string.Equals(item.RoomCode, roomCode, StringComparison.OrdinalIgnoreCase))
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

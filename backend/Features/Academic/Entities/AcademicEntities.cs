using Tersivanta.Api.Features.Institution.Entities;
using Tersivanta.Api.Features.Faculty.Entities;

namespace Tersivanta.Api.Features.Academic.Entities;

public sealed class AcademicProgram : EntityBase
{
    public long InstitutionId { get; set; }
    public required string Name { get; set; }
    public required string Code { get; set; }
    public string Degree { get; set; } = "Bachelor's degree";
    public decimal RequiredUnits { get; set; } = 120;
    public long? DepartmentId { get; set; }
    public Department? Department { get; set; }
    public Tersivanta.Api.Features.Institution.Entities.Institution? Institution { get; set; }
    public ICollection<CurriculumCourse> CurriculumCourses { get; set; } = [];
}

public sealed class Subject : EntityBase
{
    public long InstitutionId { get; set; }
    public required string Code { get; set; }
    public required string Title { get; set; }
    public decimal Units { get; set; }
    public Tersivanta.Api.Features.Institution.Entities.Institution? Institution { get; set; }
    public ICollection<SubjectPrerequisite> Prerequisites { get; set; } = [];
    public ICollection<CurriculumCourse> CurriculumCourses { get; set; } = [];
}

public sealed class SubjectPrerequisite : EntityBase
{
    public long SubjectId { get; set; }
    public long PrerequisiteSubjectId { get; set; }
    public bool IsCorequisite { get; set; }
    public Subject? Subject { get; set; }
    public Subject? PrerequisiteSubject { get; set; }
}

public sealed class CurriculumCourse : EntityBase
{
    public long ProgramId { get; set; }
    public long? CurriculumVersionId { get; set; }
    public CurriculumVersion? CurriculumVersion { get; set; }
    public long SubjectId { get; set; }
    public required string YearLevel { get; set; }
    public int Semester { get; set; }
    public bool IsRequired { get; set; } = true;
    public int Sequence { get; set; }
    public AcademicProgram? Program { get; set; }
    public Subject? Subject { get; set; }
}

public sealed class ClassOffering : EntityBase
{
    public long AcademicTermId { get; set; }
    public long? CampusId { get; set; }
    public Campus? Campus { get; set; }
    public long SubjectId { get; set; }
    public required string SectionCode { get; set; }
    public int Capacity { get; set; }
    public int ReservedSeats { get; set; }
    public string MeetingDays { get; set; } = "";
    public TimeSpan? StartTime { get; set; }
    public TimeSpan? EndTime { get; set; }
    public string RoomCode { get; set; } = "";
    public long? ClassroomId { get; set; }
    public Classroom? Classroom { get; set; }
    public bool RequiresLaboratory { get; set; }
    public string InstructorName { get; set; } = "";
    public Subject? Subject { get; set; }
    public AcademicTerm? AcademicTerm { get; set; }
    public ICollection<FacultyAssignment> FacultyAssignments { get; set; } = [];
    public byte[] RowVersion { get; set; } = Guid.NewGuid().ToByteArray();
}

public sealed class CurriculumVersion : EntityBase
{
    public long ProgramId { get; set; }
    public required string Label { get; set; }
    public bool IsCurrent { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
    public AcademicProgram? Program { get; set; }
}

public sealed class Classroom : EntityBase
{
    public long CampusId { get; set; }
    public required string Code { get; set; }
    public int Capacity { get; set; }
    public bool IsLaboratory { get; set; }
    public Campus? Campus { get; set; }
}

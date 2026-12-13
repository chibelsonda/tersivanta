using Tersivanta.Api.Features.Academic.Entities;
using Tersivanta.Api.Features.Institution.Entities;

namespace Tersivanta.Api.Features.Students.Entities;

public sealed class Student : EntityBase
{
    public long CampusId { get; set; }
    public long ProgramId { get; set; }
    public long? CurriculumVersionId { get; set; }
    public CurriculumVersion? CurriculumVersion { get; set; }
    public required string StudentNumber { get; set; }
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public required string Email { get; set; }
    public string YearLevel { get; set; } = "1st year";
    public string Status { get; set; } = "Active";
    public Campus? Campus { get; set; }
    public AcademicProgram? Program { get; set; }
}

public sealed class StudentMovement : EntityBase
{
    public long StudentId { get; set; }
    public Guid ActorPublicId { get; set; }
    public required string PreviousCampus { get; set; }
    public required string PreviousProgram { get; set; }
    public Guid? PreviousCurriculumPublicId { get; set; }
    public required string Campus { get; set; }
    public required string Program { get; set; }
    public Guid? CurriculumPublicId { get; set; }
    public required string Reason { get; set; }
    public Student? Student { get; set; }
}

public sealed class StudentSubjectCredit : EntityBase
{
    public long StudentId { get; set; }
    public long SubjectId { get; set; }
    public Guid ActorPublicId { get; set; }
    public required string Origin { get; set; }
    public required string Reference { get; set; }
    public decimal Units { get; set; }
    public Student? Student { get; set; }
    public Subject? Subject { get; set; }
}

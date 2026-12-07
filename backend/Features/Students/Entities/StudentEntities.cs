using Tersivanta.Api.Features.Academic.Entities;
using Tersivanta.Api.Features.Institution.Entities;

namespace Tersivanta.Api.Features.Students.Entities;

public sealed class Student : EntityBase
{
    public long CampusId { get; set; }
    public long ProgramId { get; set; }
    public required string StudentNumber { get; set; }
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public required string Email { get; set; }
    public string YearLevel { get; set; } = "1st year";
    public string Status { get; set; } = "Active";
    public Campus? Campus { get; set; }
    public AcademicProgram? Program { get; set; }
}

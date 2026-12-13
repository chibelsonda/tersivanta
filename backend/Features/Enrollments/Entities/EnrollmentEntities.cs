using Tersivanta.Api.Features.Academic.Entities;
using Tersivanta.Api.Features.Institution.Entities;
using Tersivanta.Api.Features.Students.Entities;

namespace Tersivanta.Api.Features.Enrollments.Entities;

public sealed class Enrollment : EntityBase
{
    public long StudentId { get; set; }
    public long AcademicTermId { get; set; }
    public string Status { get; set; } = "Draft";
    public decimal TotalUnits { get; set; }
    public Guid? ApprovedByPublicId { get; set; }
    public Student? Student { get; set; }
    public AcademicTerm? AcademicTerm { get; set; }
    public ICollection<EnrollmentItem> Items { get; set; } = [];
}

public sealed class EnrollmentItem : EntityBase
{
    public long EnrollmentId { get; set; }
    public long ClassOfferingId { get; set; }
    public decimal Units { get; set; }
    public byte[] RowVersion { get; set; } = Guid.NewGuid().ToByteArray();
    public Enrollment? Enrollment { get; set; }
    public ClassOffering? ClassOffering { get; set; }
}

public sealed class EnrollmentWaitlistEntry : EntityBase
{
    public long EnrollmentId { get; set; }
    public long ClassOfferingId { get; set; }
    public Enrollment? Enrollment { get; set; }
    public ClassOffering? ClassOffering { get; set; }
}

public sealed class EnrollmentAmendment : EntityBase
{
    public long EnrollmentId { get; set; }
    public Guid ActorPublicId { get; set; }
    public required string Reason { get; set; }
    public Guid[] PreviousOfferings { get; set; } = [];
    public Guid[] CurrentOfferings { get; set; } = [];
    public decimal PreviousUnits { get; set; }
    public decimal CurrentUnits { get; set; }
    public decimal? PreviousAssessment { get; set; }
    public decimal? CurrentAssessment { get; set; }
    public Enrollment? Enrollment { get; set; }
}

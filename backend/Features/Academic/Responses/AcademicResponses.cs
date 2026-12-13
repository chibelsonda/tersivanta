namespace Tersivanta.Api.Features.Academic.Responses;

public sealed record AcademicInstitutionResponse(Guid PublicId, string Name, string Type);

public sealed record AcademicCampusResponse(Guid PublicId, string Name, string Code);

public sealed record AcademicTermResponse(Guid PublicId, string Label, string Code, bool IsCurrent);

public sealed record AcademicProgramResponse(Guid PublicId, string Code, string Name, string Degree, decimal RequiredUnits);

public sealed record AcademicSubjectResponse(Guid PublicId, string Code, string Title, decimal Units);

public sealed record AcademicCurriculumCourseResponse(
    Guid PublicId,
    Guid ProgramPublicId,
    Guid SubjectPublicId,
    string SubjectCode,
    string SubjectTitle,
    decimal Units,
    string YearLevel,
    int Semester,
    bool IsRequired,
    int Sequence,
    Guid? CurriculumVersionPublicId);

public sealed record AcademicPrerequisiteResponse(
    Guid PublicId,
    Guid SubjectPublicId,
    Guid PrerequisiteSubjectPublicId,
    string SubjectCode,
    string PrerequisiteSubjectCode,
    bool IsCorequisite);

public sealed record AcademicCatalogResponse(
    AcademicInstitutionResponse Institution,
    IReadOnlyList<AcademicCampusResponse> Campuses,
    IReadOnlyList<AcademicTermResponse> Terms,
    IReadOnlyList<AcademicProgramResponse> Programs,
    IReadOnlyList<AcademicSubjectResponse> Subjects,
    IReadOnlyList<AcademicCurriculumCourseResponse> Curriculum,
    IReadOnlyList<AcademicPrerequisiteResponse> Prerequisites,
    IReadOnlyList<CurriculumVersionResponse> CurriculumVersions);

public sealed record CurriculumVersionResponse(Guid PublicId, Guid ProgramPublicId, string Label, bool IsCurrent, DateTime? PublishedAtUtc);

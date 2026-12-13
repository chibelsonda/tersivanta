# Database schema

EF Core migrations define the PostgreSQL schema. API resource identifiers use
public UUIDs. Foreign keys and internal IDs support relational queries.
Authoritative timestamps use UTC and monetary amounts use
`numeric(14,2)` where applicable.

```mermaid
erDiagram
    INSTITUTION ||--o{ CAMPUS : contains
    CAMPUS o|--o{ COLLEGE : hosts
    COLLEGE o|--o{ DEPARTMENT : groups
    DEPARTMENT o|--o{ PROGRAM : administers
    PROGRAM ||--o{ CURRICULUM_VERSION : versions
    CURRICULUM_VERSION ||--o{ CURRICULUM_COURSE : requires
    PROGRAM ||--o{ STUDENT : enrolls
    CURRICULUM_VERSION o|--o{ STUDENT : assigns
    STUDENT ||--o{ STUDENT_MOVEMENT : keeps
    STUDENT ||--o{ STUDENT_SUBJECT_CREDIT : recognizes
    CAMPUS ||--o{ CLASSROOM : houses
    ACADEMIC_TERM ||--o{ CLASS_OFFERING : schedules
    STUDENT ||--o{ ENROLLMENT : registers
    ENROLLMENT ||--o{ ENROLLMENT_ITEM : contains
    ENROLLMENT ||--o{ ENROLLMENT_AMENDMENT : records
    ENROLLMENT ||--o{ ENROLLMENT_WAITLIST_ENTRY : requests
    CLASS_OFFERING ||--o{ ENROLLMENT_ITEM : fills
    STUDENT ||--o{ ASSESSMENT : owes
    ASSESSMENT ||--o{ ASSESSMENT_INSTALLMENT : schedules
    STUDENT ||--o{ LEDGER_ENTRY : posts
    LEDGER_ENTRY o|--o{ LEDGER_ENTRY : corrects
    APPLICANT ||--o{ ADMISSION_APPLICATION : submits
    ADMISSION_APPLICATION ||--o{ ADMISSION_DOCUMENT : supplies
    SCHOLARSHIP_PROGRAM ||--o{ SCHOLARSHIP_POLICY_VERSION : defines
    SCHOLARSHIP_POLICY_VERSION o|--o{ SCHOLARSHIP_APPLICATION : governs
    USER ||--o{ WORKFLOW_NOTIFICATION : receives
```

An enrollment is unique per student and term. The enrollment item links a
specific offering. Class offering versions and PostgreSQL row versions
protect concurrent updates. Ledger corrections reference the original
payment and append a transaction. Admission files are stored as private
binary content with a detected media type. Imports retain their dataset,
digest, actor, row count and completion timestamp.

Migrations backfill campus links when a legacy institution has only one
campus, preserve existing curricula as the first published version, and attach
the original scholarship policy to legacy applications.

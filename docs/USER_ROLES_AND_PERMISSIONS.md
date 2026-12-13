# Roles and permissions

The API supports institution administrators, registrars, admission officers,
faculty, schedulers, accounting staff, scholarship officers, student services
officers, students, and applicants.

Administrators can assign a campus, a department, and a clearance office to
an account. Staff operations use the institution and any assigned campus or
department. Student and applicant portals resolve ownership from the signed-in
account. Faculty grade operations also require the user to be assigned to the
class, and student services officers need an office assignment to clear its
requirements.

Workspace links use frontend visibility rules. API controllers and services
enforce access independently.

Institution-wide administrators can manage staff permissions in Settings under
**Workflow access and approvals**. The available operations cover admission
recommendations and decisions, enrollment approval and confirmation, grade
approval, publication and correction decisions, graduation decisions, and
scholarship award decisions and allocations. An institution can restrict an
eligible staff role for an operation and restore it later. Administrators
retain action permissions within their assigned scope. Permission changes
take effect on subsequent API requests, including existing sessions.

Independent admission and enrollment review are optional institution rules.
Both staff members need the relevant operation permission and access to the
record within their assigned campus and department. Changes to rules and
permissions appear in the institution audit log.

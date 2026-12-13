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
enforce access independently. Configurable custom permission definitions and
approval policies remain open.

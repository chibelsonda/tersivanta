# Roles and permissions

The permission model follows Class Pilot's role-plus-scope approach. Initial roles are Super Administrator, Institution Administrator, Campus Administrator, Registrar, Admission Officer, Dean, Department Head, Program Coordinator, Adviser, Faculty Member, Scheduler, Accounting Personnel, Cashier, Scholarship Officer, Student Services Officer, Student and Applicant.

Backend policies combine operation permission with institution/campus/department scope. Frontend route guards and hidden actions are usability only. Operational controllers enforce role allowlists, while feature services enforce institution scope and workflow rules; production credentials and institution-specific campus/department policies must be configured before deployment.

# Roles and permissions

The permission model follows Class Pilot's role-plus-scope approach. Initial roles are Super Administrator, Institution Administrator, Campus Administrator, Registrar, Admission Officer, Dean, Department Head, Program Coordinator, Adviser, Faculty Member, Scheduler, Accounting Personnel, Cashier, Scholarship Officer, Student Services Officer, Student and Applicant.

Backend policies must combine operation permission with institution/campus/department scope. Frontend route guards and hidden actions are usability only. The first slice exposes read-only demo data while the production authorization middleware is completed before enabling write access outside development.

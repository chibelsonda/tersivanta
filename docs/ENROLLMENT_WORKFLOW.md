# Enrollment workflow

The enrollment UI retains the approved three stages: student and eligibility, subjects and schedule, review and submit. The server owns eligibility, prerequisites, class capacity, duplicate enrollment, assessment and state transitions. Draft creation is safe to retry; confirmation is transactional and returns a conflict when a seat or term enrollment has changed.

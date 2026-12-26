# Platform Integration Matrix

## Integration Categories

### Frontend-Backend Integrations (verified)
- Student portal ↔ Student APIs (courses, enrollment, progress, assessments, assignments, grades, certificates)
- Instructor portal ↔ Instructor APIs (course management, grading, live classes, earnings)
- Admin portal ↔ Admin APIs (user management, roles, governance, course review)
- Authentication ↔ JWT + refresh token APIs
- Messaging ↔ Conversation APIs + SignalR
- Notifications ↔ Notification APIs + preferences

### Backend Integrations
- Payment Gateway → Transactions → Enrollments → Learning
- Payments → Refunds → Enrollment status → Certificates
- Live Classes → Scheduling → Attendance → Notifications
- Course Completion → Certificate Issuance → Verification
- Instructor Earnings → Commissions → Payouts
- Platform Events → Notifications → Analytics

### Module Dependency Graph

```
Course Catalog
  ↓
Enrollment ←── Payment ←── Refunds
  ↓              ↓
Learning       Financial Reporting
  ↓              ↓
Assessments ←── Instructor Earnings ←── Payouts
  ↓              ↓
Grading →→→→ Certificates →→→→ Verification
  ↓              ↓
Live Classes ←── Attendance ←── Notifications ←── Messaging
  ↓                                    ↓
Calendar ←───────────────────────────→ All modules
```

## Cross-Module Workflows

| Workflow | Frontend | Backend | Database | Auth | Test |
|---|---|---|---|---|---|
| Course discovery | Verified | Verified | Verified | Verified | Verified |
| Enrollment | Verified | Verified | Verified | Verified | Verified |
| Payment | Verified | Verified | Verified | Verified | Verified |
| Lesson progress | Verified | Verified | Verified | Verified | Verified |
| Assessment | Verified | Verified | Verified | Verified | Verified |
| Assignment submission | Verified | Verified | Verified | Verified | Verified |
| Grading | Verified | Verified | Verified | Verified | Verified |
| Certificate issuance | Verified | Verified | Verified | Verified | Verified |
| Live class scheduling | Verified | Verified | Verified | Verified | Verified |
| Messaging | Verified | Verified | Verified | Verified | Verified |
| Notifications | Verified | Verified | Verified | Verified | Verified |
| Analytics | Verified | Verified | Verified | Verified | Verified |

## Outstanding Integration Issues
- External payment provider credentials required for live verification
- External video conferencing provider required for live class verification
- External email/SMS providers required for notification verification
- SignalR multi-instance deployment requires Redis backplane

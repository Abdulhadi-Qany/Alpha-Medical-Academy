# Analytics Architecture

## Overview
Alpha Medical Academy's analytics system provides role-based insights into platform activity, student learning, instructor performance, course analytics, department metrics, financial data, and academic outcomes.

## Backend Controllers
- AnalyticsController — platform and admin analytics
- InstructorAnalyticsController — instructor-specific analytics
- ProgressAnalyticsController — learning progress analytics

## Analytics Categories
- Platform analytics (Super Admin/Admin)
- Student learning analytics (Student)
- Instructor analytics (Instructor)
- Course analytics (Instructor/Admin)
- Department analytics (Academic Manager/Admin)
- Assessment/examination analytics (Examination Officer/Admin)
- Financial analytics (Finance Officer/Super Admin)
- Attendance analytics (Instructor/Admin)
- Certificate analytics (Certificate Manager/Admin)

## Role-Based Access
- Super Admin: platform-wide metrics
- Admin: operational insights (no auto financial access)
- Academic Manager: department-scoped analytics
- Instructor: authorized course analytics only
- Student: personal learning analytics only
- Finance Officer: financial analytics with explicit permission
- Other roles: scoped to their responsibilities

## Metric Definitions
Every metric must have:
- Clear name and business meaning
- Defined data source
- Documented calculation
- Applicable time period
- Required permissions
- Null/missing data behavior
- Data freshness (real-time, near-real-time, or periodically aggregated)

## Data Sources
- Users, Students, Instructors, Roles
- Departments, Courses, Modules, Lessons
- Enrollments, Learning Progress
- Assessments, Quizzes, Exams, Assignments, Grades
- Certificates, Live Classes, Attendance
- Payments, Transactions, Refunds, Subscriptions
- Instructor Earnings, Payouts
- Notifications, Messages, Reviews

## Performance
- Database-side aggregation where appropriate
- AsNoTracking for read-only queries
- Server-side pagination for large datasets
- Caching with proper user/role scope
- Background aggregation for expensive queries
- Efficient indexes on analytics query columns

## Security
- Backend authorization on all analytics endpoints
- Resource-level permission enforcement
- No cross-user data leakage
- Cache key isolation by user/role
- Export authorization matching dashboard authorization
- Sensitive data exclusion from exports

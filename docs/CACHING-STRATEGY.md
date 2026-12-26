# Caching Strategy

## Public stable data

The existing output-cache policies serve department, category, course-list, and course-detail data. These remain suitable for public/non-sensitive catalog metadata.

## Private data

Do not cache private student grades, profiles, notifications, payment records, or permissions without user/role isolation and invalidation.

## Redis

Redis remains optional in local Development. Production should explicitly configure `ConnectionStrings:Redis` only when distributed cache, distributed rate limits, or SignalR scale-out require it.

## Cache keys

Use tenant/user/role scope in user-specific cache keys. The cache invalidation service accepts explicit key/prefix registration.

## Invalidation

Invalidate:

- public catalog keys after course, department, category, and taxonomy updates;
- user/dashboard keys after enrollment, progress, grade, profile, or notification updates;
- permission caches after role/permission changes;
- finance caches after payment/refund state changes.

## Failure behavior

Cache failures must not make core EF Core learning operations unavailable. Log cache infrastructure failures without cached values or credentials.

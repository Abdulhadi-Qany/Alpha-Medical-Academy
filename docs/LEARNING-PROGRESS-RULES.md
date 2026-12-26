# Learning Progress Rules

## Progress Ownership
- All progress records tied to student identity
- Backend is authoritative for completion decisions
- Frontend displays but does not calculate conflicting percentages

## Progress Calculation
- Lesson completion percentages
- Module completion
- Course completion
- Required vs optional lessons
- Assessment requirements
- Assignment requirements

## Completion Rules
- Backend evaluates completion eligibility
- Repeated completion events do not inflate progress
- Reopened lessons handled correctly
- Course content changes accounted for

## Persistence
- Progress saved to backend database
- Browser refresh preserves saved progress
- Multiple devices handled via server-side state
- Failed requests do not falsely update UI

## Backend Authority
- Important completion decisions made server-side
- Frontend cannot mark arbitrary lessons complete
- Unauthorized users cannot modify another student's progress

## Concurrency
- Multiple tabs/devices handled
- Progress updates do not overwrite newer info
- Idempotent completion endpoints

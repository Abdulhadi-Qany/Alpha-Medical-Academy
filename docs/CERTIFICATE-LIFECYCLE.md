# Certificate Lifecycle

## Course Completion Requirements
- Required lessons completed
- Required modules completed
- Required quizzes passed
- Required assignments submitted
- Required examinations passed
- Minimum course grade achieved (where applicable)

## Eligibility
- Backend authoritative for completion determination
- No frontend-only certificate issuance
- Duplicate issuance prevention

## Issuance
- Certificate record creation with identifier
- Issue date, student identity, course information
- Verification status tracked

## Certificate Storage
- Certificate records in database
- File storage external (not SQL Server for large files)

## Student Access
- View earned certificates
- View certificate details
- Open/download certificate
- See issue date and verification identifier
- Access public verification where permitted

## Public Verification
- Verification endpoint returns only public-safe information
- No unnecessary personal information exposed
- Verification code/identifier validated server-side

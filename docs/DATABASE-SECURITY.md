# Database Security

## Connection security

- Production connection credentials must come from environment variables or a secret store.
- `ConnectionStrings:Academy` must not contain a committed production password.
- LocalDB is prohibited in production startup.
- SQL Server certificate validation must remain enabled.
- Runtime application identity should receive only required CRUD permissions.

## SQL injection

Repository search found one raw SQL setup path, `FullTextSearchSetup`, using a fixed SQL command. No untrusted SQL concatenation was identified.

EF LINQ queries remain parameterized.

Sorting and search inputs are validated or mapped to explicit expressions.

## Sensitive data

- Password data is managed by ASP.NET Core Identity hashing.
- Refresh tokens are stored as hashes.
- MFA recovery codes are handled through Identity mechanisms.
- Sensitive EF logging is enabled only in Development.
- Database logs must not contain passwords, refresh tokens, recovery codes or payment credentials.

## Least privilege

Migration and deployment accounts may have schema-change privileges. Normal application runtime accounts should not.

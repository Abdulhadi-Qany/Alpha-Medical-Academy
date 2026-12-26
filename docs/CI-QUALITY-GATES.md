# CI Quality Gates

Required gates:

- backend restore/build/test;
- frontend TypeScript/build/test;
- Docker build;
- security scan;
- Playwright only with seeded SQL Server and test accounts.

The Playwright job must provide:

- `ConnectionStrings__Academy`;
- JWT signing key;
- isolated SQL Server;
- seeded test accounts;
- browser dependencies.

Do not make CI pass by skipping critical test projects or disabling security checks.

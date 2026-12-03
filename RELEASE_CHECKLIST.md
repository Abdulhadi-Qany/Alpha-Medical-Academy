# Release Checklist — Alpha Medical Academy

## Pre-Release Validation

### Build & Compile
- [ ] Backend builds with zero errors (`dotnet build AlphaMedicalAcademy.Server --configuration Release`)
- [ ] Frontend builds with zero TypeScript errors (`npm run build` in `alphamedicalacademy.client`)
- [ ] Docker image builds successfully (`docker build -t alphamedicalacademy:release .`)

### Tests
- [ ] All backend unit tests pass (`dotnet test --configuration Release`)
- [ ] All frontend unit tests pass (`npm run test -- --run`)
- [ ] All E2E API tests pass (`npx playwright test --project=api`)
- [ ] All E2E AI workflow tests pass (`npx playwright test --project=ai-api`)
- [ ] All E2E UI tests pass (`npx playwright test --project=ui`)

### Security
- [ ] No critical/high vulnerabilities in NuGet dependencies (`dotnet list package --vulnerable`)
- [ ] No critical/high vulnerabilities in npm dependencies (`npm audit --audit-level=high`)
- [ ] Secret scanning passes (no secrets in codebase)
- [ ] Dependency check report reviewed
- [ ] CodeQL analysis passes

### Configuration
- [ ] `.env.example` is complete and matches `docker-compose.yml`
- [ ] `appsettings.json` has no hardcoded secrets
- [ ] All environment variables documented in `DEPLOYMENT.md`
- [ ] Connection strings use environment variable substitution
- [ ] AI configuration has safe defaults (heuristic provider, disabled by default)

### Database
- [ ] Migrations are up to date (`dotnet ef migrations list`)
- [ ] Migration scripts are idempotent
- [ ] Seed data works for fresh deployments
- [ ] Backup/restore procedure tested

### Documentation
- [ ] `DEPLOYMENT.md` is current
- [ ] `RELEASE_CHECKLIST.md` completed
- [ ] `MODULE_32_COMPLETION_REPORT.md` completed
- [ ] API documentation (Swagger/OpenAPI) accessible at `/swagger`
- [ ] Changelog updated

### Infrastructure
- [ ] Health endpoints respond correctly (`/health/live`, `/health/ready`)
- [ ] Reverse proxy configuration tested (nginx/Traefik)
- [ ] TLS termination configured
- [ ] Media volume mount configured
- [ ] Log aggregation configured (Serilog → stdout + file)

### Monitoring & Observability
- [ ] Structured logging working
- [ ] Audit endpoints accessible to admins
- [ ] Analytics endpoints accessible to authorized roles
- [ ] AI usage tracking functional
- [ ] Rate limiting configured and tested

### Rollback Plan
- [ ] Previous Docker image tag identified
- [ ] Database backup taken before deployment
- [ ] Migration rollback procedure documented
- [ ] RPO ≤ 24h, RTO ≤ 2h verified

## Release Sign-Off

| Role | Name | Date | Signature |
|------|------|------|-----------|
| Tech Lead | | | |
| QA Lead | | | |
| Security Reviewer | | | |
| Product Owner | | | |

## Post-Release
- [ ] Smoke test production endpoints
- [ ] Monitor error rates for 30 minutes
- [ ] Verify AI features work with production config
- [ ] Confirm health checks pass
- [ ] Update deployment status in tracking system
# Existing Architecture Report

## Executive summary

Alpha Medical Academy is currently a two-project .NET 10 modular monolith plus React/Vite SPA. The solution is functionally rich and already contains authentication, course authoring, learning, assessments, certificates, discussions, assignments, wishlist, notifications, analytics, and managed video foundations. It has good incremental feature growth but limited automated testing, weak deployment infrastructure, and no formal application service/repository boundary.

## Solution inventory

- `AlphaMedicalAcademy.slnx` loads the React ES project and ASP.NET Core server project.
- Server: `net10.0`, ASP.NET Core Web API, Identity, EF Core 10.0.15, SQL Server.
- Frontend: React 19.3.1, React Router 7.18.7, TypeScript 6.0.3, Vite 8.3.6, ESLint 10, HLS.js, tus-js-client.
- Server hosts the built SPA from `wwwroot/client` and uses a SPA proxy for development.
- Database: SQL Server LocalDB for local development; EF migrations are committed and applied during startup.

## Major backend areas

| Area | Evidence |
|---|---|
| Authentication | ASP.NET Identity, JWT access tokens, hashed rotating refresh tokens, TOTP MFA, email confirmation/recovery |
| Authorization | Role and permission claims; policy registration for permission catalog |
| Catalog | Department/category/course search and draft-review-publish workflow |
| Learning | Sections, lessons, progress, assessments, assignments, certificates |
| Collaboration | Course discussions and private in-app notifications |
| Administration | User directory, role assignment, role permissions |
| Analytics | Course aggregate enrollment/completion/assessment metrics |
| Video | Provider abstraction for Mux, Cloudflare Stream, and Bunny Stream; asset, upload, playback, subtitle, transcript, bookmark, event entities |

## Existing architectural model

```mermaid
flowchart LR
  R[React SPA] -->|REST + refresh cookie| A[ASP.NET Core API]
  A --> I[ASP.NET Identity]
  A --> C[EF Core DbContext]
  C --> S[(SQL Server)]
  A --> P[IVideoProvider implementations]
  P --> M[Mux]
  P --> CF[Cloudflare Stream]
  P --> B[Bunny Stream]
  A --> E[SMTP sender]
```

The server is a feature-controller monolith: controllers contain HTTP behavior, EF queries, authorization decisions, transactions, and some domain workflows. Identity, role seeding, SMTP, JWT, and video providers are registered directly from `Program.cs`.

## Reuse assessment

The project already has reusable foundations for:
- `ApplicationDbContext` and EF entity configuration.
- Identity and role/permission claim setup.
- JWT and refresh-token lifecycle.
- Protected routes and shared API request handling.
- Public layout and shared CSS design system.
- Course/lesson/assessment/assignment/certificate entities and workflows.
- Video provider abstraction and provider factory.

There is no evidence of duplicate business entities or services for the modules already implemented. New work should continue through existing feature-controller and EF patterns unless the duplication or transaction complexity warrants extraction.

## Key technical risks

1. No persistent test project or discovered test suite.
2. No Docker, Compose, CI workflow, release pipeline, or deployment manifest found.
3. `Program.cs` performs startup migrations and role/database seeding, with no separately controlled migration process in deployment documentation.
4. Controllers mix API, authorization, persistence, transaction, notification, and provider orchestration concerns.
5. Role permission updates and role seeding behavior need long-term consistency rules and integration tests.
6. Provider implementations contain real provider API calls but provider credentials and credentials behavior require external account validation.
7. The frontend is feature-oriented, but it still has a large shared `App.css` and large page components.
8. The React ES project and solution build integration are unusual; a Visual Studio solution build reported misleading frontend diagnostic failures while direct server and frontend builds passed. This should be investigated as build-tool integration debt.

## Build evidence

- Frontend `npm run lint`: passed.
- Frontend `npm run build`: passed.
- Server project build: passed in the latest media implementation validation.
- EF migration inventory includes the initial identity migration through `20261126090540_VideoMediaFoundation`.
- No test project or test source was found.
- Full `.slnx` build returned frontend/Visual Studio TypeScript diagnostic noise not reproduced by direct server and frontend builds.

## Conclusion

Do not rewrite or introduce microservices. A modular-monolith evolution of the current solution is the best fit. The first priorities are test foundations, service extraction for high-risk workflows, deployment automation, and build-system repair.
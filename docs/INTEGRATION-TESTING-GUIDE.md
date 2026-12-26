# Integration Testing Guide

Use `WebApplicationFactory` or the existing ASP.NET pipeline infrastructure for HTTP integration tests.

Use SQL Server for:

- foreign keys;
- unique indexes;
- check constraints;
- migrations;
- transactions;
- concurrency.

InMemory and SQLite tests can supplement relational tests but are not the only evidence for SQL Server behavior.

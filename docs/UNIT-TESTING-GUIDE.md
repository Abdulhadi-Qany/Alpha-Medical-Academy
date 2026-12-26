# Unit Testing Guide

Run backend tests:

```powershell
dotnet test AlphaMedicalAcademy.Server.Tests/AlphaMedicalAcademy.Server.Tests.csproj --configuration Release
```

Use descriptive MSTest names that state state and expected behavior.

Test services and controllers as observable behavior. Do not assert implementation details or merely assert object construction.

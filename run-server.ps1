$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = 'http://localhost:5555'
$env:ConnectionStrings__Academy = 'Server=localhost;Database=AlphaMedicalAcademy;Integrated Security=true;MultipleActiveResultSets=true;Encrypt=False;TrustServerCertificate=True'
Set-Location 'C:\Users\farha_gmeogsk\source\AlphaMedicalAcademy'
dotnet run --project AlphaMedicalAcademy.Server --no-launch-profile

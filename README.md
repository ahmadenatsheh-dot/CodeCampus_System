# CodeCampus.API
Open CodeCampus.slnx with a .NET 10 compatible IDE. Set CodeCampus.API as the startup project. MySQL 8 and Pomelo are retained.

## Local setup
From the extracted directory, run the following commands. Use your own values instead of placeholders. Keep credentials outside source control. Existing user secrets for this project are preserved on your computer.

```powershell
dotnet build CodeCampus.slnx -c Release -m:1
cd CodeCampus.API
dotnet user-secrets set "ConnectionStrings:Connection" "Server=localhost;Database=codecampus;User ID=<user>;Password=<password>"
dotnet user-secrets set "Jwt:Key" "<random signing secret of at least 32 bytes>"
dotnet user-secrets set "Smtp:Username" "<mailbox>"
dotnet user-secrets set "Smtp:Password" "<smtp app password>"
dotnet user-secrets set "Smtp:FromEmail" "<mailbox>"
```

For an empty database set AdminSeed:Email, AdminSeed:FullName and AdminSeed:Password using the same mechanism. Use a strong unique password. Use Development locally so user secrets are loaded. For deployment supply environment variables (double underscore between key components) and Cors__AllowedOrigins__0 for the client.
Back up any existing database. Use dotnet-ef 9.0.20 for this EF Core 9 project. Run only pending migrations. Apply migrations through AcademicLedger before starting 4.0. Configure Academic:StudentDomains with real student mail domains and set up SMTP. Instructor self-registration grants instructor access upon email verification. See START_AR.md for the Visual Studio command.
```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet ef database update
dotnet run --launch-profile https
```
Swagger is off by default. For local development only, set Swagger:Enabled to true in User Secrets to enable API docs.

## Integration checks
From the solution directory, set CODECAMPUS_TEST_MYSQL to a local MySQL connection string with permission to create and drop a disposable database. Run `dotnet run -c Release --project Checks`. The runner creates a unique cc_check_ database and cleans it up. It uses a test mail service. See CHECKS.txt for the recorded results. Live SMTP delivery, production TLS, load and the frontend are outside the tests.

## Phase 4
Use MySQL 8.4 for SKIP LOCKED. See START_AR.md for backup and upgrade. The API serves the bilingual theme-aware client at /. The separate HTML preview contains synthetic data and runs offline. Real data and sign-in require the API. Retain the private App_Data directory across deployments. S3 and Redis are optional for local use. Read deploy/README.md before enabling distributed operation.

See CodeCampus_Phase4_Report.md for scope and remaining release gates, TRACEABILITY.md for evidence, tests/qa.md for test prerequisites and reports/screens for preview captures. Earlier phase test files are historical.

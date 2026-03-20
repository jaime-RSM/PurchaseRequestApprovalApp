## Secrets and sensitive configuration

For local development do not store passwords in `appsettings.json`. Use one of the following methods:

- `dotnet user-secrets` (recommended for dev):
  - Run `dotnet user-secrets init` in the project directory once.
  - Set the DB password: `dotnet user-secrets set "DB_PASSWORD" "<your-password>"`.

- Environment variable (works in CI and production):
  - Set the environment variable `DB_PASSWORD` for the process or deployment environment.

In production consider using a secrets store such as Azure Key Vault and wire it into the configuration providers.

The app now reads the `DefaultConnection` (without password) from `appsettings.json` and appends the password at runtime from the `DB_PASSWORD` configuration key or the `DB_PASSWORD` environment variable.
PurchaseRequestApprovalApp

Simple ASP.NET Core MVC app for creating purchase requests with line items and status workflow.

Quick start

1. Ensure .NET 7 SDK is installed.
2. Update connection string in `appsettings.json` if needed.
3. From the project folder run:

```powershell
dotnet restore
dotnet ef migrations add InitialCreate
dotnet ef database update
dotnet run
```

The app opens at `https://localhost:5001` (or as printed by the CLI). The `PurchaseRequests` page lets you create requests, add line items, and move requests through statuses: Draft, Submitted, Approved, Rejected, Received.

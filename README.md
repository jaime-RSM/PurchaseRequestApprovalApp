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

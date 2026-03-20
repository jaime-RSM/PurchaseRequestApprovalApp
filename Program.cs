using Microsoft.EntityFrameworkCore;
using PurchaseRequestApprovalApp.Data;
using DotNetEnv;
using System.Data.Common;

var builder = WebApplication.CreateBuilder(args);
Env.Load();

builder.Services.AddControllersWithViews();

// Build DB connection string without keeping the password in source control.
var baseConn = builder.Configuration.GetConnectionString("DefaultConnection") ?? "Server=localhost,1433;Database=PurchaseRequestDb;User Id=sa;TrustServerCertificate=True;Encrypt=False;MultipleActiveResultSets=true";
// Prefer configuration sources (User Secrets in development, then environment variables).
var dbPassword = builder.Configuration["DB_PASSWORD"] ?? Environment.GetEnvironmentVariable("DB_PASSWORD");
var finalConn = baseConn;
if (!string.IsNullOrEmpty(dbPassword))
{
    var csb = new DbConnectionStringBuilder();
    csb.ConnectionString = baseConn;
    csb["Password"] = dbPassword;
    finalConn = csb.ConnectionString;
}

builder.Services.AddDbContext<PurchaseRequestApprovalApp.Data.AppDbContext>(options =>
    options.UseSqlServer(finalConn));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=PurchaseRequests}/{action=Index}/{id?}");

// Seed demo data (runs only when DB is empty)
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var db = services.GetRequiredService<PurchaseRequestApprovalApp.Data.AppDbContext>();
        // top-level await is available in Program.cs; ensure synchronous completion here
        SeedData.InitializeAsync(db).GetAwaiter().GetResult();
    }
    catch
    {
        // ignore seed errors for now; surface them while running migrations or in logs if needed
    }
}

app.Run();

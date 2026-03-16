using Microsoft.EntityFrameworkCore;
using PurchaseRequestApprovalApp.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<PurchaseRequestApprovalApp.Data.AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection") ?? "Server=localhost,1433;Database=PurchaseRequestDb;User Id=sa;Password=Admin123;TrustServerCertificate=True;Encrypt=False;MultipleActiveResultSets=true"));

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

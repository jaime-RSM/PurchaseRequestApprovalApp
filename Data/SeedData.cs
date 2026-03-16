using Microsoft.EntityFrameworkCore;
using PurchaseRequestApprovalApp.Models;

namespace PurchaseRequestApprovalApp.Data
{
    public static class SeedData
    {
        public static async Task InitializeAsync(AppDbContext db)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));

            // apply pending migrations (safe for dev/demo)
            try
            {
                await db.Database.MigrateAsync();
            }
            catch
            {
                // ignore migration errors here; migration step can be managed separately in production
            }

            if (await db.PurchaseRequests.AnyAsync()) return; // already seeded

            var pr1 = new PurchaseRequest
            {
                RequestNumber = "PR-1001",
                RequesterName = "Alice Johnson",
                VendorName = "Office Supplies Co.",
                RequestDate = DateTime.Today.AddDays(-10),
                Status = PurchaseRequestStatus.Draft,
                LineItems = new List<PurchaseRequestLine>
                {
                    new PurchaseRequestLine { ItemName = "Staplers (pack)", Quantity = 2, UnitPrice = 12.50m },
                    new PurchaseRequestLine { ItemName = "Printer Paper (500ct)", Quantity = 5, UnitPrice = 6.75m }
                }
            };
            pr1.TotalAmount = Math.Round(pr1.LineItems.Sum(l => l.Quantity * l.UnitPrice), 2);

            var pr2 = new PurchaseRequest
            {
                RequestNumber = "PR-1002",
                RequesterName = "Marcus Lee",
                VendorName = "Tech Components Inc.",
                RequestDate = DateTime.Today.AddDays(-3),
                Status = PurchaseRequestStatus.Approved,
                LineItems = new List<PurchaseRequestLine>
                {
                    new PurchaseRequestLine { ItemName = "Ethernet Switch", Quantity = 1, UnitPrice = 149.99m },
                    new PurchaseRequestLine { ItemName = "Cat6 Cables (10ft)", Quantity = 10, UnitPrice = 4.50m },
                    new PurchaseRequestLine { ItemName = "Rack Mount Kit", Quantity = 1, UnitPrice = 24.00m }
                }
            };
            pr2.TotalAmount = Math.Round(pr2.LineItems.Sum(l => l.Quantity * l.UnitPrice), 2);

            db.PurchaseRequests.AddRange(pr1, pr2);
            await db.SaveChangesAsync();
        }
    }
}

using Microsoft.EntityFrameworkCore;
using PurchaseRequestApprovalApp.Models;

namespace PurchaseRequestApprovalApp.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<PurchaseRequest> PurchaseRequests => Set<PurchaseRequest>();
        public DbSet<PurchaseRequestLine> PurchaseRequestLines => Set<PurchaseRequestLine>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<PurchaseRequest>(pr =>
            {
                pr.HasKey(p => p.Id);
                pr.HasMany(p => p.LineItems)
                  .WithOne(li => li.PurchaseRequest)
                  .HasForeignKey(li => li.PurchaseRequestId)
                  .OnDelete(DeleteBehavior.Cascade);
                                pr.Property(p => p.TotalAmount).HasColumnType("decimal(18,2)");
                        });

            modelBuilder.Entity<PurchaseRequestLine>(li =>
            {
                li.HasKey(x => x.Id);
                li.Property(x => x.UnitPrice).HasColumnType("decimal(18,2)");
            });
        }
    }
}

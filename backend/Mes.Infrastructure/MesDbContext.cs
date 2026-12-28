using Mes.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Mes.Infrastructure;

public class MesDbContext(DbContextOptions<MesDbContext> options) : DbContext(options)
{
    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();
    public DbSet<WorkOrderOperation> WorkOrderOperations => Set<WorkOrderOperation>();
    public DbSet<Bundle> Bundles => Set<Bundle>();
    public DbSet<BundleScan> BundleScans => Set<BundleScan>();
    public DbSet<Defect> Defects => Set<Defect>();
    public DbSet<Downtime> Downtimes => Set<Downtime>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WorkOrder>(e =>
        {
            e.Property(x => x.OrderNo).HasMaxLength(30);
            e.HasIndex(x => x.OrderNo).IsUnique();
            e.Property(x => x.ProductName).HasMaxLength(150);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.ErpOrderNo).HasMaxLength(20);
            e.HasIndex(x => x.ErpOrderNo).IsUnique();
        });

        modelBuilder.Entity<WorkOrderOperation>(e =>
        {
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.StandardMinutes).HasPrecision(6, 2);
            e.HasIndex(x => new { x.WorkOrderId, x.Sequence }).IsUnique();
        });

        modelBuilder.Entity<Bundle>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(40);
            e.HasIndex(x => x.Code).IsUnique();
        });

        modelBuilder.Entity<BundleScan>(e =>
        {
            e.HasIndex(x => new { x.BundleId, x.WorkOrderOperationId }).IsUnique();
            e.HasOne(x => x.WorkOrderOperation)
                .WithMany()
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Defect>(e =>
        {
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
        });

        modelBuilder.Entity<Downtime>(e =>
        {
            e.Property(x => x.Station).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Reason).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Station).IsUnique().HasFilter("[EndedAt] IS NULL");
        });
    }
}
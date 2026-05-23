using Microsoft.EntityFrameworkCore;
using IPTracker.Models;

namespace IPTracker.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Network> Networks { get; set; }
    public DbSet<IpAddress> IpAddresses { get; set; }
    public DbSet<ImportHistory> ImportHistories { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<IpAddress>()
            .HasOne(ip => ip.Network)
            .WithMany(n => n.IpAddresses)
            .HasForeignKey(ip => ip.NetworkId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<IpAddress>()
            .HasOne(ip => ip.ImportHistory)
            .WithMany(ih => ih.IpAddresses)
            .HasForeignKey(ip => ip.ImportHistoryId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<IpAddress>()
            .HasIndex(ip => ip.Address)
            .IsUnique();

        modelBuilder.Entity<Network>()
            .HasIndex(n => new { n.NetworkAddress, n.CidrPrefix })
            .IsUnique();
    }
}

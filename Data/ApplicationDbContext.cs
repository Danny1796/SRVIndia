using Microsoft.EntityFrameworkCore;
using SRVIndia.Models;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext()
    {
    }

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Enquiries> Enquiries { get; set; }
    public DbSet<MainBanners> MainBanners { get; set; }
    public DbSet<Distributor> Distributors { get; set; }
    public DbSet<AdminUser> AdminUsers { get; set; }
    public DbSet<UserPermission> UserPermissions { get; set; }
    public DbSet<CatalogProduct> CatalogProducts { get; set; }
    public DbSet<CatalogProductFeature> CatalogProductFeatures { get; set; }
    public DbSet<CatalogProductImage> CatalogProductImages { get; set; }
    public DbSet<ProductAvailability> ProductAvailabilities { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AdminUser>(e =>
        {
            e.HasIndex(u => u.Username).IsUnique();
            e.Ignore(u => u.IsSuperAdmin);
            e.HasMany(u => u.Permissions)
             .WithOne(p => p.AdminUser)
             .HasForeignKey(p => p.AdminUserId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserPermission>(e =>
        {
            e.HasIndex(p => new { p.AdminUserId, p.PageKey }).IsUnique();
            e.Ignore(p => p.CanEdit);
        });

        modelBuilder.Entity<ProductAvailability>()
            .HasIndex(p => p.PageKey).IsUnique();

        modelBuilder.Entity<CatalogProduct>(e =>
        {
            e.HasIndex(p => new { p.IsActive, p.Category });
            e.HasMany(p => p.Features)
             .WithOne(f => f.Product)
             .HasForeignKey(f => f.CatalogProductId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasMany(p => p.Images)
             .WithOne(i => i.Product)
             .HasForeignKey(i => i.CatalogProductId)
             .OnDelete(DeleteBehavior.Cascade);
        });
    }
}

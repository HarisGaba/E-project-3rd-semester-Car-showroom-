using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using vehicle_showroom.Models;

namespace vehicle_showroom.Areas.Identity.Data;

public class VehicleShowroomContext : IdentityDbContext<ApplicationUser>
{
    public VehicleShowroomContext(DbContextOptions<VehicleShowroomContext> options)
        : base(options)
    {
    }

    public DbSet<Vehicle> Vehicles => Set<Vehicle>();

    public DbSet<CartItem> CartItems => Set<CartItem>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // [StringLength] is for input validation only: keep existing columns as nvarchar(max)
        // so upgrading a database with older data can never truncate or fail.
        foreach (var type in new[] { typeof(Vehicle), typeof(ServiceRequest) })
        {
            foreach (var property in builder.Model.FindEntityType(type)!.GetProperties()
                         .Where(p => p.ClrType == typeof(string) && p.Name != "UserId"))
            {
                property.SetMaxLength(null);
            }
        }

        builder.Entity<Vehicle>(entity =>
        {
            entity.Property(v => v.Price).HasPrecision(18, 2);
        });

        builder.Entity<CartItem>(entity =>
        {
            entity.Property(c => c.UserId).HasMaxLength(450);
            entity.HasIndex(c => c.UserId);
            entity.HasOne(c => c.Vehicle)
                .WithMany()
                .HasForeignKey(c => c.VehicleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Order>(entity =>
        {
            entity.Property(o => o.TotalAmount).HasPrecision(18, 2);
            entity.Property(o => o.UserId).HasMaxLength(450);
            entity.HasIndex(o => o.UserId);

            // Sales history must survive inventory changes, so never cascade-delete orders.
            entity.HasOne(o => o.Vehicle)
                .WithMany()
                .HasForeignKey(o => o.VehicleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ServiceRequest>(entity =>
        {
            entity.Property(s => s.UserId).HasMaxLength(450);
            entity.HasIndex(s => s.UserId);
        });
    }
}

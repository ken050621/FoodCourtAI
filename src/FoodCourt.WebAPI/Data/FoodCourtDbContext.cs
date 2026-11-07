using Microsoft.EntityFrameworkCore;
using FoodCourt.WebAPI.Models;

namespace FoodCourt.WebAPI.Data
{
    public class FoodCourtDbContext : DbContext
    {
        public FoodCourtDbContext(DbContextOptions<FoodCourtDbContext> options) : base(options)
        {
        }

        public DbSet<SystemUser> SystemUsers { get; set; }
        public DbSet<Vendor> Vendors { get; set; }
        public DbSet<Table> Tables { get; set; }
        public DbSet<MenuItem> MenuItems { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<VendorOrder> VendorOrders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<ModifierSection> ModifierSections { get; set; }
        public DbSet<ModifierOption> ModifierOptions { get; set; }
        public DbSet<AssociationRule> AssociationRules { get; set; }
        public DbSet<PasswordResetToken> PasswordResetTokens { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // SystemUser constraints
            modelBuilder.Entity<SystemUser>()
                .HasKey(u => u.UserId);
            modelBuilder.Entity<SystemUser>()
                .HasIndex(u => u.Username)
                .IsUnique();
            modelBuilder.Entity<SystemUser>()
                .HasIndex(u => u.Email)
                .IsUnique();

            // PasswordResetToken constraints
            modelBuilder.Entity<PasswordResetToken>(entity =>
            {
                entity.HasKey(t => t.TokenId);
                entity.HasIndex(t => t.TokenHash);
                entity.HasOne(t => t.User)
                      .WithMany()
                      .HasForeignKey(t => t.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // 1-to-1 SystemUser to Vendor
            modelBuilder.Entity<Vendor>()
                .HasOne(v => v.SystemUser)
                .WithOne(u => u.Vendor)
                .HasForeignKey<Vendor>(v => v.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Table constraints
            modelBuilder.Entity<Table>()
                .HasIndex(t => t.TableNumber)
                .IsUnique();

            // MenuItems price precision
            modelBuilder.Entity<MenuItem>()
                .Property(m => m.Price)
                .HasPrecision(10, 2);

                        // Orders constraints
            modelBuilder.Entity<Order>()
                .HasOne(o => o.Customer)
                .WithMany()
                .HasForeignKey(o => o.CustomerId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Order>()
                .Property(o => o.TotalAmount)
                .HasPrecision(10, 2);

            // VendorOrder constraints
            modelBuilder.Entity<VendorOrder>()
                .HasIndex(vo => new { vo.OrderId, vo.VendorId })
                .IsUnique();
            modelBuilder.Entity<VendorOrder>()
                .Property(vo => vo.VendorTotal)
                .HasPrecision(10, 2);

            // OrderItem constraints
            modelBuilder.Entity<OrderItem>()
                .Property(oi => oi.UnitPrice)
                .HasPrecision(10, 2);
            modelBuilder.Entity<OrderItem>()
                .Property(oi => oi.Subtotal)
                .HasPrecision(10, 2);

            // AssociationRules constraints
            modelBuilder.Entity<AssociationRule>()
                .HasKey(ar => ar.RuleId);
            modelBuilder.Entity<AssociationRule>()
                .HasIndex(ar => new { ar.AntecedentItemId, ar.ConsequentItemId })
                .IsUnique();
            modelBuilder.Entity<AssociationRule>()
                .Property(ar => ar.Support)
                .HasPrecision(5, 4);
            modelBuilder.Entity<AssociationRule>()
                .Property(ar => ar.Confidence)
                .HasPrecision(5, 4);
            modelBuilder.Entity<AssociationRule>()
                .Property(ar => ar.Lift)
                .HasPrecision(5, 4);

            // AssociationRule relationships (resolving multiple cascade paths)
            modelBuilder.Entity<AssociationRule>()
                .HasOne(ar => ar.AntecedentItem)
                .WithMany(m => m.RulesAsAntecedent)
                .HasForeignKey(ar => ar.AntecedentItemId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AssociationRule>()
                .HasOne(ar => ar.ConsequentItem)
                .WithMany(m => m.RulesAsConsequent)
                .HasForeignKey(ar => ar.ConsequentItemId)
                .OnDelete(DeleteBehavior.Restrict);
                
            modelBuilder.Entity<VendorOrder>()
                .HasOne(vo => vo.Order)
                .WithMany(o => o.VendorOrders)
                .HasForeignKey(vo => vo.OrderId)
                .OnDelete(DeleteBehavior.Restrict);
                
            modelBuilder.Entity<OrderItem>()
                .HasOne(oi => oi.VendorOrder)
                .WithMany(vo => vo.OrderItems)
                .HasForeignKey(oi => oi.VendorOrderId)
                .OnDelete(DeleteBehavior.Restrict);

            // Additional Restrict behaviors for transaction history protection
            modelBuilder.Entity<Order>()
                .HasOne(o => o.Table)
                .WithMany(t => t.Orders)
                .HasForeignKey(o => o.TableId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<VendorOrder>()
                .HasOne(vo => vo.Vendor)
                .WithMany(v => v.VendorOrders)
                .HasForeignKey(vo => vo.VendorId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<MenuItem>()
                .HasOne(m => m.Vendor)
                .WithMany(v => v.MenuItems)
                .HasForeignKey(m => m.VendorId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OrderItem>()
                .HasOne(oi => oi.MenuItem)
                .WithMany(m => m.OrderItems)
                .HasForeignKey(oi => oi.MenuItemId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}

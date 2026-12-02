
using Microsoft.EntityFrameworkCore;
using AgriConnect.SupplierService.Models;

namespace AgriConnect.SupplierService.Data
{
    public class SupplierDbContext : DbContext
    {
        public SupplierDbContext(
            DbContextOptions<SupplierDbContext> options)
            : base(options)
        {
        }

        public DbSet<Supplier> Suppliers { get; set; }
        public DbSet<SupplierResponse> SupplierResponses { get; set; }
        public DbSet<SupplierProduct> SupplierProducts { get; set; }
        public DbSet<SupplierNotification> SupplierNotifications { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // =====================================
            // SUPPLIER
            // =====================================

            modelBuilder.Entity<Supplier>(entity =>
            {
                entity.HasKey(x => x.SupplierId);

                entity.Property(x => x.CompanyName)
                    .HasMaxLength(100)
                    .IsUnicode(false);

                entity.Property(x => x.ContactPerson)
                    .HasMaxLength(100)
                    .IsUnicode(false);

                entity.Property(x => x.Email)
                    .HasMaxLength(150)
                    .IsUnicode(false);

                entity.Property(x => x.PasswordHash)
                    .HasColumnType("varchar(max)");

                entity.Property(x => x.Phone)
                    .HasMaxLength(20)
                    .IsUnicode(false);

                entity.Property(x => x.Address)
                    .HasMaxLength(500)
                    .IsUnicode(false);

                entity.Property(x => x.District)
                    .HasMaxLength(100)
                    .IsUnicode(false);

                entity.Property(x => x.CreatedAt)
                    .HasDefaultValueSql("SYSUTCDATETIME()");

                entity.Property(x => x.IsActive)
                    .HasDefaultValue(true);

                entity.HasIndex(x => x.Email)
                    .IsUnique()
                    .HasDatabaseName("UQ__Supplier__A9D1053436725F51");
            });

            // =====================================
            // SUPPLIER PRODUCTS
            // =====================================

            modelBuilder.Entity<SupplierProduct>(entity =>
            {
                entity.HasKey(x => x.ProductId);

                entity.Property(x => x.ProductName)
                    .HasMaxLength(100)
                    .IsUnicode(false);

                entity.Property(x => x.Category)
                    .HasMaxLength(100)
                    .IsUnicode(false);

                entity.Property(x => x.Description)
                    .HasMaxLength(500)
                    .IsUnicode(false);

                entity.Property(x => x.Unit)
                    .HasMaxLength(20)
                    .IsUnicode(false);

                entity.Property(x => x.UnitPrice)
                    .HasPrecision(10, 2);

                entity.Property(x => x.AvailableStock)
                    .HasPrecision(10, 2);

                entity.Property(x => x.IsAvailable)
                    .HasDefaultValue(true);

                entity.Property(x => x.CreatedAt)
                    .HasDefaultValueSql("SYSUTCDATETIME()");

                entity.HasOne<Supplier>()
                    .WithMany()
                    .HasForeignKey(x => x.SupplierId)
                    .OnDelete(DeleteBehavior.NoAction)
                    .HasConstraintName("FK_SupplierProducts_Suppliers");

                entity.HasIndex(x => x.SupplierId)
                    .HasDatabaseName("IX_SupplierProducts_SupplierId");
            });

            // =====================================
            // SUPPLIER RESPONSES
            // =====================================

            modelBuilder.Entity<SupplierResponse>(entity =>
            {
                entity.HasKey(x => x.ResponseId);

                entity.Property(x => x.OfferedPrice)
                    .HasPrecision(10, 2);

                entity.Property(x => x.AvailableQuantity)
                    .HasPrecision(10, 2);

                entity.Property(x => x.DeliveryCharge)
                    .HasPrecision(10, 2)
                    .HasDefaultValue(0m);

                entity.Property(x => x.ResponseMessage)
                    .HasMaxLength(500)
                    .IsUnicode(false);

                entity.Property(x => x.ResponseStatus)
                    .HasMaxLength(30)
                    .IsUnicode(false)
                    .HasDefaultValue("Pending");

                entity.Property(x => x.CreatedAt)
                    .HasDefaultValueSql("SYSUTCDATETIME()");

                entity.HasOne<Supplier>()
                    .WithMany()
                    .HasForeignKey(x => x.SupplierId)
                    .OnDelete(DeleteBehavior.NoAction)
                    .HasConstraintName("FK_SupplierResponses_Suppliers");

                entity.HasIndex(x => x.RequestId)
                    .HasDatabaseName("IX_SupplierResponses_RequestId");

                entity.HasIndex(x => x.SupplierId)
                    .HasDatabaseName("IX_SupplierResponses_SupplierId");
            });

            // =====================================
            // SUPPLIER NOTIFICATIONS
            // =====================================

            modelBuilder.Entity<SupplierNotification>(entity =>
            {
                entity.HasKey(x => x.NotificationId);

                entity.Property(x => x.Message)
                    .HasMaxLength(500)
                    .IsUnicode(false);

                entity.Property(x => x.IsRead)
                    .HasDefaultValue(false);

                entity.Property(x => x.CreatedAt)
                    .HasDefaultValueSql("SYSUTCDATETIME()");

                entity.HasOne<Supplier>()
                    .WithMany()
                    .HasForeignKey(x => x.SupplierId)
                    .OnDelete(DeleteBehavior.NoAction)
                    .HasConstraintName("FK_SupplierNotifications_Suppliers");

                entity.HasIndex(x => new { x.SupplierId, x.CreatedAt })
                    .HasDatabaseName("IX_SupplierNotifications_SupplierId_CreatedAt");
            });
        }
    }
}

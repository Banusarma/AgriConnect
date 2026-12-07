
using AgriConnect.FramerService.Models;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.FramerService.Data
{
    public class FarmerDbContext : DbContext
    {
        public FarmerDbContext(
            DbContextOptions<FarmerDbContext> options)
            : base(options)
        {
        }

        public DbSet<Farmer> Farmers { get; set; }
        public DbSet<SupplyRequest> SupplyRequests { get; set; }
        public DbSet<CropListing> CropListings { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<Notification> Notifications { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // =====================================
            // FARMER
            // =====================================

            modelBuilder.Entity<Farmer>(entity =>
            {
                entity.Property(x => x.FullName)
                    .HasMaxLength(50)
                    .IsUnicode(false);

                entity.Property(x => x.Email)
                    .HasMaxLength(50)
                    .IsUnicode(false);

                entity.Property(x => x.PasswordHash)
                    .HasColumnType("varchar(500)");

                entity.Property(x => x.Phone)
                    .HasMaxLength(10)
                    .IsUnicode(false);

                entity.Property(x => x.Address)
                    .HasMaxLength(500)
                    .IsUnicode(false);

                entity.Property(x => x.District)
                    .HasMaxLength(50)
                    .IsUnicode(false);

                entity.HasIndex(x => x.Email)
                    .IsUnique();
            });

            // =====================================
            // SUPPLY REQUEST
            // =====================================

            modelBuilder.Entity<SupplyRequest>(entity =>
            {
                entity.Property(x => x.Quantity)
                    .HasPrecision(10, 2);

                entity.Property(x => x.ProductName)
                    .HasMaxLength(100)
                    .IsUnicode(false);

                entity.Property(x => x.Unit)
                    .HasMaxLength(20)
                    .IsUnicode(false);

                entity.Property(x => x.DeliveryLocation)
                    .HasMaxLength(200)
                    .IsUnicode(false);

                // District uses nvarchar(100)
                entity.Property(x => x.District)
                    .HasMaxLength(100);

                entity.Property(x => x.Description)
                    .HasMaxLength(500)
                    .IsUnicode(false);

                entity.Property(x => x.RequestStatus)
                    .HasMaxLength(30)
                    .IsUnicode(false);
            });

            // =====================================
            // CROP LISTING
            // =====================================

            modelBuilder.Entity<CropListing>(entity =>
            {
                entity.Property(x => x.QuantityAvailable)
                    .HasPrecision(10, 2);

                entity.Property(x => x.PricePerUnit)
                    .HasPrecision(10, 2);

                entity.Property(x => x.CropName)
                    .HasMaxLength(100)
                    .IsUnicode(false);

                entity.Property(x => x.Unit)
                    .HasMaxLength(20)
                    .IsUnicode(false);

                entity.Property(x => x.Location)
                    .HasMaxLength(200)
                    .IsUnicode(false);

                entity.Property(x => x.ListingStatus)
                    .HasMaxLength(30)
                    .IsUnicode(false);
            });

            // =====================================
            // ORDER
            // =====================================

            modelBuilder.Entity<Order>(entity =>
            {
                entity.Property(x => x.Quantity)
                    .HasPrecision(10, 2);

                entity.Property(x => x.PricePerUnit)
                    .HasPrecision(10, 2);

                entity.Property(x => x.DeliveryCharge)
                    .HasPrecision(10, 2);

                entity.Property(x => x.TotalAmount)
                    .HasPrecision(12, 2);

                entity.Property(x => x.ProductName)
                    .HasMaxLength(100);

                entity.Property(x => x.Unit)
                    .HasMaxLength(20);

                entity.Property(x => x.DeliveryLocation)
                    .HasMaxLength(200);

                entity.Property(x => x.OrderStatus)
                    .HasMaxLength(30);

                // Only one order is allowed for each supply request
                entity.HasIndex(x => x.RequestId)
                    .IsUnique();
            });

            // =====================================
            // NOTIFICATION
            // =====================================

            modelBuilder.Entity<Notification>(entity =>
            {
                entity.Property(x => x.Message)
                    .HasMaxLength(500);
            });
            // =====================================
            // FOREIGN KEY RELATIONSHIPS
            // =====================================

            // CropListing -> Farmer
            modelBuilder.Entity<CropListing>()
                .HasOne<Farmer>()
                .WithMany()
                .HasForeignKey(x => x.FarmerId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_CropListings_Farmers");

            // SupplyRequest -> Farmer
            modelBuilder.Entity<SupplyRequest>()
                .HasOne<Farmer>()
                .WithMany()
                .HasForeignKey(x => x.FarmerId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_SupplyRequests_Farmers");

            // Order -> Farmer
            modelBuilder.Entity<Order>()
                .HasOne<Farmer>()
                .WithMany()
                .HasForeignKey(x => x.FarmerId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_Orders_Farmers");

            // Order -> SupplyRequest
            modelBuilder.Entity<Order>()
                .HasOne<SupplyRequest>()
                .WithOne()
                .HasForeignKey<Order>(x => x.RequestId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_Orders_SupplyRequests");

            // Notification -> Farmer
            modelBuilder.Entity<Notification>()
                .HasOne<Farmer>()
                .WithMany()
                .HasForeignKey(x => x.FarmerId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_Notifications_Farmers");

            // Notification -> Order
            modelBuilder.Entity<Notification>()
                .HasOne<Order>()
                .WithMany()
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_Notifications_Orders");
            modelBuilder.Entity<CropListing>()
    .HasIndex(x => x.FarmerId);

            modelBuilder.Entity<SupplyRequest>()
                .HasIndex(x => x.FarmerId);

            modelBuilder.Entity<Order>()
                .HasIndex(x => x.FarmerId);

            modelBuilder.Entity<Order>()
                .HasIndex(x => x.SupplierId);

            modelBuilder.Entity<Notification>()
                .HasIndex(x => new { x.FarmerId, x.CreatedAt });
        }
    }
}

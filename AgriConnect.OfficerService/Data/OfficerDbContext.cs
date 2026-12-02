
using AgriConnect.OfficerService.Models;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.OfficerService.Data
{
    public class OfficerDbContext : DbContext
    {
        public OfficerDbContext(
            DbContextOptions<OfficerDbContext> options)
            : base(options)
        {
        }

        public DbSet<AgricultureOfficer> AgricultureOfficers { get; set; }

        public DbSet<SupplyVerification> SupplyVerifications { get; set; }

        public DbSet<OfficerActivity> OfficerActivities { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // =====================================
            // AGRICULTURE OFFICERS
            // =====================================

            modelBuilder.Entity<AgricultureOfficer>(entity =>
            {
                entity.ToTable("AgricultureOfficers");

                entity.HasKey(x => x.OfficerId);

                entity.Property(x => x.FullName)
                    .HasColumnType("varchar(50)")
                    .IsRequired();

                entity.Property(x => x.Email)
                    .HasColumnType("varchar(50)")
                    .IsRequired();

                entity.HasIndex(x => x.Email)
                    .IsUnique();

                entity.Property(x => x.PasswordHash)
                    .HasColumnType("varchar(max)")
                    .IsRequired();

                entity.Property(x => x.Phone)
                    .HasColumnType("varchar(10)")
                    .IsRequired(false);

                entity.Property(x => x.District)
                    .HasColumnType("varchar(50)")
                    .IsRequired(false);

                entity.Property(x => x.Designation)
                    .HasColumnType("varchar(50)")
                    .IsRequired(false);

                entity.Property(x => x.CreatedAt)
                    .HasColumnType("datetime2")
                    .IsRequired()
                    .HasDefaultValueSql("SYSUTCDATETIME()");

                entity.Property(x => x.IsActive)
                    .IsRequired()
                    .HasDefaultValue(true);
            });

            // =====================================
            // SUPPLY VERIFICATIONS
            // =====================================

            modelBuilder.Entity<SupplyVerification>(entity =>
            {
                entity.ToTable("SupplyVerifications");

                entity.HasKey(x => x.VerificationId);

                entity.Property(x => x.RequestId)
                    .IsRequired();

                entity.Property(x => x.ResponseId)
                    .IsRequired(false);

                entity.Property(x => x.OfficerId)
                    .IsRequired();

                entity.Property(x => x.VerificationStatus)
                    .HasColumnType("varchar(30)")
                    .IsRequired()
                    .HasDefaultValue("Pending");

                entity.Property(x => x.VerificationRemarks)
                    .HasColumnType("varchar(500)")
                    .IsRequired(false);

                entity.Property(x => x.VerifiedAt)
                    .HasColumnType("datetime2")
                    .IsRequired(false);

                // Performance indexes
                entity.HasIndex(x => x.OfficerId)
                    .HasDatabaseName("IX_SupplyVerifications_OfficerId");

                entity.HasIndex(x => x.RequestId)
                    .HasDatabaseName("IX_SupplyVerifications_RequestId");
            });

            // =====================================
            // OFFICER ACTIVITIES
            // =====================================

            modelBuilder.Entity<OfficerActivity>(entity =>
            {
                entity.ToTable("OfficerActivities");

                entity.HasKey(x => x.ActivityId);

                entity.Property(x => x.OfficerId)
                    .IsRequired();

                entity.Property(x => x.RequestId)
                    .IsRequired(false);

                entity.Property(x => x.ActivityType)
                    .HasColumnType("varchar(50)")
                    .IsRequired();

                entity.Property(x => x.ActivityDescription)
                    .HasColumnType("varchar(500)")
                    .IsRequired(false);

                entity.Property(x => x.ActivityDate)
                    .HasColumnType("datetime2")
                    .IsRequired()
                    .HasDefaultValueSql("SYSUTCDATETIME()");

                // Performance indexes
                entity.HasIndex(x => x.OfficerId)
                    .HasDatabaseName("IX_OfficerActivities_OfficerId");

                entity.HasIndex(x => x.RequestId)
                    .HasDatabaseName("IX_OfficerActivities_RequestId");
            });

            // =====================================
            // FOREIGN KEY RELATIONSHIPS
            // =====================================

            modelBuilder.Entity<SupplyVerification>()
                .HasOne<AgricultureOfficer>()
                .WithMany()
                .HasForeignKey(x => x.OfficerId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_SupplyVerifications_Officers");

            modelBuilder.Entity<OfficerActivity>()
                .HasOne<AgricultureOfficer>()
                .WithMany()
                .HasForeignKey(x => x.OfficerId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_OfficerActivities_Officers");
        }
    }
}

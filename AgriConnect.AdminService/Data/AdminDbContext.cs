
using AgriConnect.AdminService.Models;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.AdminService.Data
{
    public class AdminDbContext : DbContext
    {
        public AdminDbContext(DbContextOptions<AdminDbContext> options)
            : base(options)
        {
        }

        public DbSet<Administrator> Administrators { get; set; }
        public DbSet<UserManagement> UserManagement { get; set; }
        public DbSet<SystemActivityLog> SystemActivityLogs { get; set; }
        public DbSet<FinancialTransaction> FinancialTransactions { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // =====================================
            // ADMINISTRATORS
            // =====================================

            modelBuilder.Entity<Administrator>(entity =>
            {
                entity.ToTable("Administrators");

                entity.HasKey(x => x.AdminId);

                entity.Property(x => x.FullName)
                    .HasColumnType("varchar(50)")
                    .IsRequired();

                entity.Property(x => x.Email)
                    .HasColumnType("varchar(50)")
                    .IsRequired();

                entity.Property(x => x.PasswordHash)
                    .HasColumnType("varchar(255)")
                    .IsRequired();

                entity.Property(x => x.Phone)
                    .HasColumnType("varchar(10)")
                    .IsRequired(false);

                entity.Property(x => x.CreatedAt)
                    .HasColumnType("datetime2")
                    .IsRequired(false)
                    .HasDefaultValueSql("SYSUTCDATETIME()");


                entity.Property(x => x.IsActive)
                    .IsRequired(false)
                    .HasDefaultValue(true);

                entity.HasIndex(x => x.Email)
                    .IsUnique()
                    .HasDatabaseName("UQ__Administ__A9D10534DC220537");
            });

            // =====================================
            // USER MANAGEMENT
            // =====================================

            modelBuilder.Entity<UserManagement>(entity =>
            {
                entity.ToTable("UserManagement");

                entity.HasKey(x => x.UserManagementId);

                entity.Property(x => x.UserRole)
                    .HasColumnType("varchar(50)")
                    .IsRequired();

                entity.Property(x => x.FullName)
                    .HasColumnType("varchar(100)")
                    .IsRequired();

                entity.Property(x => x.Email)
                    .HasColumnType("varchar(150)")
                    .IsRequired();

                entity.Property(x => x.RegistrationDate)
                     .HasColumnType("datetime2")
                     .IsRequired(false)
                     .HasDefaultValueSql("SYSUTCDATETIME()");


                entity.Property(x => x.AccountStatus)
                    .HasColumnType("varchar(30)")
                    .IsRequired(false)
                    .HasDefaultValue("Active");

                entity.HasIndex(x => x.UserId)
                    .HasDatabaseName("IX_UserManagement_UserId");

                entity.HasIndex(x => x.RegistrationDate)
                    .HasDatabaseName("IX_UserManagement_RegistrationDate");
            });

            // =====================================
            // SYSTEM ACTIVITY LOGS
            // =====================================

            modelBuilder.Entity<SystemActivityLog>(entity =>
            {
                entity.ToTable("SystemActivityLogs");

                entity.HasKey(x => x.LogId);

                entity.Property(x => x.UserId)
                    .IsRequired(false);

                entity.Property(x => x.UserRole)
                    .HasColumnType("varchar(50)")
                    .IsRequired(false);

                entity.Property(x => x.ActivityType)
                    .HasColumnType("varchar(50)")
                    .IsRequired();

                entity.Property(x => x.ActivityDescription)
                    .HasColumnType("varchar(500)")
                    .IsRequired(false);

                entity.Property(x => x.ActivityDate)
                     .HasColumnType("datetime2")
                     .IsRequired(false)
                      .HasDefaultValueSql("SYSUTCDATETIME()");

                
                entity.HasIndex(x => new { x.UserId, x.ActivityDate })
                    .HasDatabaseName("IX_SystemActivityLogs_UserId_ActivityDate");

                entity.HasIndex(x => x.ActivityDate)
                    .HasDatabaseName("IX_SystemActivityLogs_ActivityDate");
            });
            // =====================================
            // FINANCIAL TRANSACTIONS
            // =====================================

            modelBuilder.Entity<FinancialTransaction>(entity =>
            {
                entity.ToTable("FinancialTransactions");

                entity.HasKey(x => x.FinancialTransactionId);

                entity.Property(x => x.OrderId)
                    .IsRequired();

                entity.Property(x => x.FarmerId)
                    .IsRequired();

                entity.Property(x => x.SupplierId)
                    .IsRequired();

                entity.Property(x => x.Amount)
                    .HasColumnType("decimal(18,2)")
                    .IsRequired();

                entity.Property(x => x.PaymentMethod)
                    .HasColumnType("varchar(30)")
                    .IsRequired();

                entity.Property(x => x.PaymentDate)
                    .HasColumnType("datetime2")
                    .IsRequired();

                entity.Property(x => x.PaymentStatus)
                    .HasColumnType("varchar(30)")
                    .IsRequired()
                    .HasDefaultValue("Pending");

                entity.Property(x => x.ReferenceNumber)
                    .HasColumnType("varchar(100)")
                    .IsRequired(false);

                entity.Property(x => x.Description)
                    .HasColumnType("varchar(500)")
                    .IsRequired(false);

                entity.Property(x => x.CreatedAt)
                    .HasColumnType("datetime2")
                    .IsRequired()
                    .HasDefaultValueSql("SYSUTCDATETIME()");

                entity.HasIndex(x => x.OrderId)
                    .HasDatabaseName("IX_FinancialTransactions_OrderId");

                entity.HasIndex(x => x.PaymentStatus)
                    .HasDatabaseName("IX_FinancialTransactions_PaymentStatus");

                entity.HasIndex(x => x.PaymentDate)
                    .HasDatabaseName("IX_FinancialTransactions_PaymentDate");
            });

        }
    }
}

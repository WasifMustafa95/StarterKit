using Application.Interfaces;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Infrastructure.Data
{
    public class ApplicationDbContext : DbContext, IApplicationDbContext
    {
        private const string SchemaName = "starterkit";

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // DbSets for all entities
        public DbSet<User> Users { get; set; } = null!;
        public DbSet<UserDevice> UserDevices { get; set; } = null!;
        public DbSet<PasswordReset> PasswordResets { get; set; } = null!;
        public DbSet<UserSession> UserSessions { get; set; } = null!;

        public async Task<IApplicationTransaction> BeginTransactionAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            if (userId == Guid.Empty)
                throw new ArgumentException("A valid user ID is required.", nameof(userId));

            var transaction = await Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
            try
            {
                // Serialize authentication changes for this user across API instances.
                // The lock is released automatically on commit, rollback or disconnect.
                var resource = $"StarterKit:User:{userId:N}";
                await Database.ExecuteSqlInterpolatedAsync($"""
                    DECLARE @result int;
                    EXEC @result = sys.sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
                    IF @result < 0 THROW 51000, 'The user authentication state is busy. Please try again.', 1;
                    """, cancellationToken);
                return new ApplicationTransaction(transaction);
            }
            catch
            {
                await transaction.DisposeAsync();
                throw;
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Set default schema for all entities
            modelBuilder.HasDefaultSchema(SchemaName);

            ConfigureUser(modelBuilder);
            ConfigureUserDevice(modelBuilder);
            ConfigurePasswordReset(modelBuilder);
            ConfigureUserSession(modelBuilder);
        }

        private static void ConfigureUser(
        ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("Users");

                entity.HasKey(user => user.UserId);

                entity.Property(user => user.UserId)
                    .ValueGeneratedNever();

                entity.Property(user => user.Username)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(user => user.Email)
                    .IsRequired()
                    .HasMaxLength(254);

                entity.Property(user => user.PasswordHash)
                    .IsRequired()
                    .HasMaxLength(512);

                entity.Property(user => user.Role)
                    .IsRequired()
                    .HasConversion<int>();

                entity.Property(user => user.IsActive)
                    .IsRequired();

                entity.Property(user => user.CreatedAt)
                    .IsRequired()
                    .HasColumnType("datetime2");

                entity.HasIndex(user => user.Username)
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_Users_Username");

                entity.HasIndex(user => user.Email)
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_Users_Email");

                entity.HasMany(user => user.Devices)
                    .WithOne(device => device.User)
                    .HasForeignKey(device => device.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }

        private static void ConfigureUserDevice(
            ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<UserDevice>(entity =>
            {
                entity.ToTable("UserDevices");

                entity.HasKey(device =>
                    device.UserDeviceId);

                entity.Property(device =>
                        device.UserDeviceId)
                    .ValueGeneratedNever();

                entity.Property(device =>
                        device.DeviceToken)
                    .IsRequired()
                    .HasMaxLength(500);

                entity.Property(device =>
                        device.Platform)
                    .IsRequired()
                    .HasConversion<int>();

                entity.Property(device =>
                        device.DeviceId)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.Property(device =>
                        device.DeviceName)
                    .HasMaxLength(200);

                entity.Property(device =>
                        device.AppVersion)
                    .HasMaxLength(50);

                entity.Property(device =>
                        device.IsActive)
                    .IsRequired();

                entity.Property(device =>
                        device.CreatedAt)
                    .IsRequired()
                    .HasColumnType("datetime2");

                entity.Property(device =>
                        device.LastUsedAt)
                    .HasColumnType("datetime2");

                entity.HasIndex(device =>
                        device.DeviceToken)
                    .HasDatabaseName(
                        "IX_UserDevices_DeviceToken");

                entity.HasIndex(device => new
                {
                    device.UserId,
                    device.DeviceId
                })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_UserDevices_UserId_DeviceId");
            });
        }

        private static void ConfigurePasswordReset(
            ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<PasswordReset>(entity =>
            {
                entity.ToTable(
                    "PasswordResetRequests");

                entity.HasKey(reset => reset.Id);

                entity.Property(reset => reset.Id)
                    .ValueGeneratedNever();

                entity.Property(reset => reset.CodeHash)
                    .IsRequired()
                    .HasMaxLength(64);

                entity.Property(reset => reset.ExpiresAtUtc)
                    .IsRequired()
                    .HasColumnType("datetime2");

                entity.Property(reset => reset.CreatedAtUtc)
                    .IsRequired()
                    .HasColumnType("datetime2");

                entity.Property(reset => reset.UsedAtUtc)
                    .HasColumnType("datetime2");

                entity.Property(reset => reset.AttemptCount)
                    .IsRequired()
                    .HasDefaultValue(0);

                entity.HasOne(reset => reset.User)
                    .WithMany()
                    .HasForeignKey(reset => reset.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(reset => new
                {
                    reset.UserId,
                    reset.ExpiresAtUtc
                })
                    .HasDatabaseName(
                        "IX_PasswordReset_UserId_Expiry");

                entity.HasIndex(reset => new
                {
                    reset.UserId,
                    reset.UsedAtUtc,
                    reset.ExpiresAtUtc
                })
                    .HasDatabaseName(
                        "IX_PasswordReset_ActiveLookup");
            });
        }

        private static void ConfigureUserSession(
            ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<UserSession>(entity =>
            {
                entity.ToTable("UserSessions");

                entity.HasKey(session =>
                    session.UserSessionId);

                entity.Property(session =>
                        session.UserSessionId)
                    .ValueGeneratedNever();

                entity.Property(session =>
                        session.ClientType)
                    .IsRequired()
                    .HasConversion<int>();

                entity.Property(session =>
                        session.RefreshTokenHash)
                    .IsRequired()
                    .HasMaxLength(64);

                entity.Property(session =>
                        session.RefreshTokenExpiresAtUtc)
                    .IsRequired()
                    .HasColumnType("datetime2");

                entity.Property(session =>
                        session.CreatedAtUtc)
                    .IsRequired()
                    .HasColumnType("datetime2");

                entity.Property(session =>
                        session.LastUsedAtUtc)
                    .IsRequired()
                    .HasColumnType("datetime2");

                entity.Property(session =>
                        session.DeviceId)
                    .HasMaxLength(200);

                entity.Property(session =>
                        session.UserAgent)
                    .HasMaxLength(512);

                entity.Property(session =>
                        session.IpAddress)
                    .HasMaxLength(45);

                entity.Property(session =>
                        session.RowVersion)
                    .IsRowVersion();

                entity.HasOne(session => session.User)
                    .WithMany()
                    .HasForeignKey(session => session.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                /*
                 * This is the rule that permits exactly:
                 *
                 * one Mobile row per user
                 * one Browser row per user
                 */
                entity.HasIndex(session => new
                {
                    session.UserId,
                    session.ClientType
                })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_UserSessions_UserId_ClientType");

                entity.HasIndex(session =>
                        session.RefreshTokenExpiresAtUtc)
                    .HasDatabaseName(
                        "IX_UserSessions_Expiry");
            });
        }
    }
}

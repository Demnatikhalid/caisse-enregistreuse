using MercaPOS.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MercaPOS.Infrastructure.Persistence;

public sealed class MercaPosDbContext : DbContext
{
    public MercaPosDbContext(DbContextOptions<MercaPosDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<UserPermission> UserPermissions => Set<UserPermission>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<StoreSettings> StoreSettings => Set<StoreSettings>();
    public DbSet<AuditLogEntry> AuditLogs => Set<AuditLogEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(u => u.Id);
            entity.Property(u => u.FullName).HasMaxLength(150).IsRequired();
            entity.Property(u => u.Username).HasMaxLength(80).IsRequired();
            entity.Property(u => u.PasswordHash).HasMaxLength(500).IsRequired();
            entity.Property(u => u.Role).HasConversion<int>().IsRequired();
            entity.HasIndex(u => u.Username).IsUnique();
        });

        modelBuilder.Entity<UserPermission>(entity =>
        {
            entity.ToTable("UserPermissions");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Permission).HasConversion<int>().IsRequired();
            entity.HasIndex(p => new { p.UserId, p.Permission }).IsUnique();
            entity.HasOne(p => p.User)
                  .WithMany(u => u.Permissions)
                  .HasForeignKey(p => p.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserSession>(entity =>
        {
            entity.ToTable("UserSessions");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.MachineName).HasMaxLength(120).IsRequired();
            entity.Property(s => s.EndReason).HasConversion<int>().IsRequired();
            entity.HasIndex(s => s.StartedAtUtc);
            entity.HasOne(s => s.User)
                  .WithMany(u => u.Sessions)
                  .HasForeignKey(s => s.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<StoreSettings>(entity =>
        {
            entity.ToTable("StoreSettings");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.StoreName).HasMaxLength(160).IsRequired();
            entity.Property(s => s.Slogan).HasMaxLength(240);
            entity.Property(s => s.Address).HasMaxLength(300);
            entity.Property(s => s.Phone).HasMaxLength(40);
            entity.Property(s => s.LegalInfo).HasMaxLength(400);
            entity.Property(s => s.LogoPath).HasMaxLength(500);
            entity.Property(s => s.Country).HasMaxLength(80).IsRequired();
            entity.Property(s => s.CurrencyCode).HasMaxLength(10).IsRequired();
            entity.Property(s => s.CurrencySymbol).HasMaxLength(10).IsRequired();
            entity.Property(s => s.Language).HasMaxLength(20).IsRequired();
            entity.Property(s => s.DateFormat).HasMaxLength(30).IsRequired();
            entity.Property(s => s.DefaultVatRate).HasPrecision(5, 2);
            entity.Property(s => s.Sector).HasConversion<int>();
        });

        modelBuilder.Entity<AuditLogEntry>(entity =>
        {
            entity.ToTable("AuditLogs");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Username).HasMaxLength(80);
            entity.Property(a => a.Action).HasMaxLength(120).IsRequired();
            entity.Property(a => a.TargetObject).HasMaxLength(200).IsRequired();
            entity.Property(a => a.OldValue).HasMaxLength(500);
            entity.Property(a => a.NewValue).HasMaxLength(500);
            entity.Property(a => a.Details).HasMaxLength(1000);
            entity.Property(a => a.Outcome).HasConversion<int>().IsRequired();
            entity.HasIndex(a => a.OccurredAtUtc);
        });
    }
}

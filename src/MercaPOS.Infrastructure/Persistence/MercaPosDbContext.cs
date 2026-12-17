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

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleLine> SaleLines => Set<SaleLine>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<HeldCart> HeldCarts => Set<HeldCart>();
    public DbSet<CashClosureReport> CashClosureReports => Set<CashClosureReport>();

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

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("Categories");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Name).HasMaxLength(100).IsRequired();
            entity.Property(c => c.ColorHex).HasMaxLength(20).IsRequired();
            entity.HasIndex(c => c.Name).IsUnique();
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Barcode).HasMaxLength(64);
            entity.Property(p => p.Reference).HasMaxLength(64).IsRequired();
            entity.Property(p => p.Name).HasMaxLength(180).IsRequired();
            entity.Property(p => p.Description).HasMaxLength(500);
            entity.Property(p => p.PurchasePrice).HasPrecision(18, 2);
            entity.Property(p => p.SalePrice).HasPrecision(18, 2);
            entity.Property(p => p.StockQuantity).HasPrecision(18, 3);
            entity.Property(p => p.MinStockAlert).HasPrecision(18, 3);
            entity.Property(p => p.Unit).HasMaxLength(30).IsRequired();
            entity.Property(p => p.VatRate).HasPrecision(5, 2);
            entity.Property(p => p.ImagePath).HasMaxLength(500);
            entity.HasIndex(p => p.Barcode).IsUnique();
            entity.HasIndex(p => p.Reference).IsUnique();
            entity.HasIndex(p => p.Name);
            entity.HasOne(p => p.Category)
                  .WithMany(c => c.Products)
                  .HasForeignKey(p => p.CategoryId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StockMovement>(entity =>
        {
            entity.ToTable("StockMovements");
            entity.HasKey(m => m.Id);
            entity.Property(m => m.MovementType).HasConversion<int>().IsRequired();
            entity.Property(m => m.QuantityDelta).HasPrecision(18, 3);
            entity.Property(m => m.QuantityBefore).HasPrecision(18, 3);
            entity.Property(m => m.QuantityAfter).HasPrecision(18, 3);
            entity.Property(m => m.Reason).HasMaxLength(300).IsRequired();
            entity.Property(m => m.Username).HasMaxLength(80);
            entity.HasIndex(m => m.OccurredAtUtc);
            entity.HasOne(m => m.Product)
                  .WithMany(p => p.StockMovements)
                  .HasForeignKey(m => m.ProductId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Sale>(entity =>
        {
            entity.ToTable("Sales");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.TicketNumber).HasMaxLength(40).IsRequired();
            entity.Property(s => s.CashierName).HasMaxLength(150).IsRequired();
            entity.Property(s => s.Subtotal).HasPrecision(18, 2);
            entity.Property(s => s.DiscountAmount).HasPrecision(18, 2);
            entity.Property(s => s.TaxAmount).HasPrecision(18, 2);
            entity.Property(s => s.TotalAmount).HasPrecision(18, 2);
            entity.Property(s => s.AmountTendered).HasPrecision(18, 2);
            entity.Property(s => s.ChangeDue).HasPrecision(18, 2);
            entity.Property(s => s.PrimaryPaymentMethod).HasConversion<int>().IsRequired();
            entity.Property(s => s.Status).HasConversion<int>().IsRequired();
            entity.Property(s => s.Notes).HasMaxLength(400);
            entity.HasIndex(s => s.TicketNumber).IsUnique();
            entity.HasIndex(s => s.OccurredAtUtc);
        });

        modelBuilder.Entity<SaleLine>(entity =>
        {
            entity.ToTable("SaleLines");
            entity.HasKey(l => l.Id);
            entity.Property(l => l.ProductName).HasMaxLength(180).IsRequired();
            entity.Property(l => l.Barcode).HasMaxLength(64);
            entity.Property(l => l.Quantity).HasPrecision(18, 3);
            entity.Property(l => l.UnitPrice).HasPrecision(18, 2);
            entity.Property(l => l.DiscountAmount).HasPrecision(18, 2);
            entity.Property(l => l.VatRate).HasPrecision(5, 2);
            entity.Property(l => l.TaxAmount).HasPrecision(18, 2);
            entity.Property(l => l.LineTotal).HasPrecision(18, 2);
            entity.HasOne(l => l.Sale)
                  .WithMany(s => s.Lines)
                  .HasForeignKey(l => l.SaleId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable("Payments");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Method).HasConversion<int>().IsRequired();
            entity.Property(p => p.Amount).HasPrecision(18, 2);
            entity.Property(p => p.Reference).HasMaxLength(100);
            entity.HasOne(p => p.Sale)
                  .WithMany(s => s.Payments)
                  .HasForeignKey(p => p.SaleId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<HeldCart>(entity =>
        {
            entity.ToTable("HeldCarts");
            entity.HasKey(h => h.Id);
            entity.Property(h => h.Label).HasMaxLength(120).IsRequired();
            entity.Property(h => h.CashierName).HasMaxLength(150).IsRequired();
            entity.Property(h => h.TotalAmount).HasPrecision(18, 2);
            entity.Property(h => h.PayloadJson).IsRequired();
            entity.HasIndex(h => h.CreatedAtUtc);
        });

        modelBuilder.Entity<CashClosureReport>(entity =>
        {
            entity.ToTable("CashClosureReports");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.ReportNumber).HasMaxLength(40).IsRequired();
            entity.Property(r => r.ClosedByUsername).HasMaxLength(80).IsRequired();
            entity.Property(r => r.GrossSalesTotal).HasPrecision(18, 2);
            entity.Property(r => r.TotalDiscount).HasPrecision(18, 2);
            entity.Property(r => r.TotalTax).HasPrecision(18, 2);
            entity.Property(r => r.NetSalesTotal).HasPrecision(18, 2);
            entity.Property(r => r.CashTotal).HasPrecision(18, 2);
            entity.Property(r => r.CardTotal).HasPrecision(18, 2);
            entity.Property(r => r.OtherTotal).HasPrecision(18, 2);
            entity.Property(r => r.OpeningFloat).HasPrecision(18, 2);
            entity.Property(r => r.DeclaredCash).HasPrecision(18, 2);
            entity.Property(r => r.CashDifference).HasPrecision(18, 2);
            entity.Property(r => r.Notes).HasMaxLength(400);
            entity.HasIndex(r => r.ReportNumber).IsUnique();
            entity.HasIndex(r => r.ClosedAtUtc);
        });
    }
}

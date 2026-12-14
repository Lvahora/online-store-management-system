using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL;
using OnlineStore.Data.Entities;

namespace OnlineStore.Data;

public class StoreDbContext : DbContext
{
    public StoreDbContext(DbContextOptions<StoreDbContext> options) : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<AppUser> Users => Set<AppUser>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("categories");
            entity.Property(c => c.Name).HasMaxLength(100).IsRequired();
            entity.HasIndex(c => c.Name).IsUnique();
        });
        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("products", t =>
            {
                t.HasCheckConstraint("CK_products_stock", "\"StockQuantity\" >= 0");
                t.HasCheckConstraint("CK_products_price", "\"Price\" > 0");
            });
            entity.Property(p => p.Name).HasMaxLength(200).IsRequired();
            entity.Property(p => p.Price).HasPrecision(18, 2);
            entity.HasOne(p => p.Category).WithMany(c => c.Products).HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);
            entity.Property(p => p.StockQuantity).IsConcurrencyToken();
        });
        modelBuilder.Entity<Customer>(entity =>
        {
            entity.ToTable("customers");
            entity.Property(c => c.FullName).HasMaxLength(200).IsRequired();
            entity.Property(c => c.Email).HasMaxLength(200).IsRequired();
            entity.Property(c => c.Phone).HasMaxLength(40);
            entity.Property(c => c.City).HasMaxLength(100);
            entity.HasIndex(c => c.Email).IsUnique();
        });
        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("orders", t => t.HasCheckConstraint("CK_orders_total", "\"TotalPrice\" >= 0"));
            entity.Property(o => o.Number).ValueGeneratedOnAdd();
            entity.HasIndex(o => o.Number).IsUnique();
            entity.Property(o => o.TotalPrice).HasPrecision(18, 2);
            entity.Property(o => o.Status).HasMaxLength(20).IsRequired();
            entity.HasOne(o => o.Customer).WithMany(c => c.Orders).HasForeignKey(o => o.CustomerId).OnDelete(DeleteBehavior.Restrict);
            entity.Property(o => o.Status).IsConcurrencyToken();
        });
        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.ToTable("order_items", t =>
            {
                t.HasCheckConstraint("CK_items_qty", "\"Quantity\" > 0");
                t.HasCheckConstraint("CK_items_price", "\"Price\" >= 0");
            });
            entity.Property(i => i.ProductName).HasMaxLength(200).IsRequired();
            entity.Property(i => i.Price).HasPrecision(18, 2);
            entity.HasOne(i => i.Order).WithMany(o => o.Items).HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.ToTable("users");
            entity.Property(u => u.Login).HasMaxLength(50).IsRequired();
            entity.Property(u => u.PasswordHash).HasMaxLength(200).IsRequired();
            entity.Property(u => u.FullName).HasMaxLength(200).IsRequired();
            entity.Property(u => u.Role).HasMaxLength(20).IsRequired();
            entity.HasIndex(u => u.Login).IsUnique();
        });
    }
}

using Masaofashion.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Masaofashion.Data
{
    //=================================================
    // LỚP USER MỞ RỘNG TỪ IDENTITY
    //=================================================
    public class ApplicationUser : IdentityUser
    {
        public string? FullName { get; set; }
        // Bạn có thể thêm thuộc tính khác cho User ở đây (Address, Dob, ...)
    }

    //=================================================
    // LỚP DATABASE CONTEXT CHÍNH
    //=================================================
    public class AppDbContext : IdentityDbContext<ApplicationUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        // ===== DbSet =====
        public DbSet<Review> Reviews { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<ProductColor> ProductColors { get; set; }
        public DbSet<ProductSize> ProductSizes { get; set; }

        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderDetail> OrderDetails { get; set; }

        public DbSet<Voucher> Vouchers { get; set; }
        public DbSet<InventoryTransaction> InventoryTransactions { get; set; }

        // ▼▼▼ THÊM DÒNG NÀY ▼▼▼
        public DbSet<WishlistItem> WishlistItems { get; set; }


        // ===== Fluent API =====
        protected override void OnModelCreating(ModelBuilder builder)
        {
            // BẮT BUỘC: gọi base trước
            base.OnModelCreating(builder);

            // 0) Product.Sku unique
            builder.Entity<Product>()
                .HasIndex(p => p.Sku)
                .IsUnique();

            // 1) Product (1) -> (n) ProductColor
            builder.Entity<ProductColor>()
                .HasOne(pc => pc.Product)
                .WithMany(p => p.ProductColors)
                .HasForeignKey(pc => pc.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            // 2) ProductColor (1) -> (n) ProductSize
            builder.Entity<ProductSize>()
                .HasOne(ps => ps.ProductColor)
                .WithMany(pc => pc.ProductSizes)
                .HasForeignKey(ps => ps.ProductColorId)
                .OnDelete(DeleteBehavior.Cascade);

            // 3) Order (n) -> (1) ApplicationUser
            builder.Entity<Order>()
                .HasOne(o => o.User)
                .WithMany() // không cần nav collection
                .HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // 4) Order (1) -> (n) OrderDetail
            builder.Entity<OrderDetail>()
                .HasOne(od => od.Order)
                .WithMany(o => o.OrderDetails) // đảm bảo Order có ICollection<OrderDetail> OrderDetails
                .HasForeignKey(od => od.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            // 5) Product (1) -> (n) OrderDetail
            builder.Entity<OrderDetail>()
                .HasOne(od => od.Product)
                .WithMany() // nếu muốn, có thể thêm ICollection<OrderDetail> vào Product rồi .WithMany(p => p.OrderDetails)
                .HasForeignKey(od => od.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            // 6) ProductSize (1) -> (n) InventoryTransaction
            builder.Entity<InventoryTransaction>()
                .HasOne(it => it.ProductSize)
                .WithMany() // không cần nav collection
                .HasForeignKey(it => it.ProductSizeId)
                .OnDelete(DeleteBehavior.Cascade);


            // ▼▼▼ THÊM KHỐI NÀY ▼▼▼
            // 7) Cấu hình Wishlist
            builder.Entity<WishlistItem>()
                .HasOne(w => w.User)
                .WithMany() // không cần nav collection
                .HasForeignKey(w => w.UserId)
                .OnDelete(DeleteBehavior.Cascade); // Xóa mục yêu thích nếu user bị xóa

            builder.Entity<WishlistItem>()
                .HasOne(w => w.Product)
                .WithMany() // không cần nav collection
                .HasForeignKey(w => w.ProductId)
                .OnDelete(DeleteBehavior.Cascade); // Xóa mục yêu thích nếu sản phẩm bị xóa

            // Đảm bảo user không thể thích 1 sản phẩm 2 lần
            builder.Entity<WishlistItem>()
                .HasIndex(w => new { w.UserId, w.ProductId })
                .IsUnique();
            // ▲▲▲ HẾT KHỐI THÊM MỚI ▲▲▲


            // ===== DECIMAL PRECISION =====
            builder.Entity<Product>().Property(p => p.Price).HasPrecision(18, 2);
            builder.Entity<Product>().Property(p => p.SalePrice).HasPrecision(18, 2);

            builder.Entity<Order>().Property(o => o.TotalAmount).HasPrecision(18, 2);
            builder.Entity<OrderDetail>().Property(od => od.UnitPrice).HasPrecision(18, 2);

            builder.Entity<Voucher>().Property(v => v.DiscountValue).HasPrecision(18, 2);
            builder.Entity<Voucher>().Property(v => v.MinimumOrderAmount).HasPrecision(18, 2);
        }
    }
}

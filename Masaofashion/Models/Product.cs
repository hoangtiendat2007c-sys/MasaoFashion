using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Collections.Generic; // <-- THÊM USING NÀY
using System; // <-- THÊM USING NÀY

namespace Masaofashion.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required]
        public string Sku { get; set; } // <-- MÃ SẢN PHẨM MỚI

        [Required]
        public string Name { get; set; }
        public decimal Price { get; set; }
        public string Brand { get; set; }
        public string? Description { get; set; }
        public string Gender { get; set; }
        public DateTime CreatedAt { get; set; }

        [Display(Name = "Đã bán")]
        public int SoldCount { get; set; } = 0; // Mặc định là 0

        // ... các thuộc tính điều hướng như ProductColors, etc.

        // Bạn cũng nên thêm các thuộc tính không ánh xạ (NotMapped)
        // để tính toán đánh giá trung bình.
        [NotMapped]
        public double AverageRating { get; set; }

        [NotMapped]
        public int ReviewCount { get; set; }


        // Khuyến mãi (giữ nguyên)
        public decimal? SalePrice { get; set; }
        public DateTime? SaleStartDate { get; set; }
        public DateTime? SaleEndDate { get; set; }

        public virtual ICollection<ProductColor> ProductColors { get; set; } = new List<ProductColor>();

        // ▼▼▼ CẬP NHẬT: THÊM DÒNG NÀY ▼▼▼
        // (Khắc phục lỗi: 'Product' does not contain a definition for 'Reviews')
        public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();
    }
}
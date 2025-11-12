// Vị trí: Models/ProductPromotionViewModel.cs (Hoặc ViewModels/)
using System.ComponentModel.DataAnnotations;
using System; // Required for DateTime

namespace Masaofashion.Models // Ensure this namespace matches your project structure
{
    public class ProductPromotionViewModel
    {
        // === CÁC TRƯỜNG BỊ THIẾU ===
        public int ProductId { get; set; } // ID của sản phẩm gốc
        public string Name { get; set; } = string.Empty; // Tên sản phẩm
        public string ImagePath { get; set; } = string.Empty; // Đường dẫn ảnh (lấy từ ProductColor)
        // === KẾT THÚC ===

        public decimal OriginalPrice { get; set; } // Giá gốc

        [Display(Name = "Giá khuyến mãi")]
        public decimal? SalePrice { get; set; }

        [Display(Name = "Ngày bắt đầu")]
        [DataType(DataType.Date)]
        public DateTime? SaleStartDate { get; set; }

        [Display(Name = "Ngày kết thúc")]
        [DataType(DataType.Date)]
        public DateTime? SaleEndDate { get; set; }

        // Dùng cho form
        [Display(Name = "Giảm giá (%)")]
        [Range(0, 100, ErrorMessage = "Phần trăm giảm giá phải từ 0 đến 100.")]
        public int? DiscountPercentage { get; set; }
    }
}
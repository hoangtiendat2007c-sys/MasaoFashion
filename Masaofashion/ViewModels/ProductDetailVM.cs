using Masaofashion.Models;
using System.Collections.Generic;
using System; // <-- THÊM
using System.ComponentModel.DataAnnotations; // <-- THÊM

namespace Masaofashion.ViewModels
{
    public class ProductDetailVM
    {
        public int ProductId { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string Brand { get; set; } = string.Empty;
        public string? Description { get; set; }

        // Thông tin khuyến mãi
        public decimal? SalePrice { get; set; }
        public DateTime? SaleStartDate { get; set; }
        public DateTime? SaleEndDate { get; set; }

        public List<ProductColorViewModel> AvailableColors { get; set; } = new List<ProductColorViewModel>();

        // Các trường cho Form Post
        public string SelectedColorName { get; set; } = string.Empty;
        public string SelectedSizeName { get; set; } = string.Empty;
        public int Quantity { get; set; } = 1;

        // ▼▼▼ CẬP NHẬT: THÊM CÁC THUỘC TÍNH ĐÁNH GIÁ ▼▼▼

        // 1. Để hiển thị sao trung bình
        public double AverageRating { get; set; }
        public int ReviewCount { get; set; }

        // 2. Để hiển thị các bình luận đã có
        public List<Review> ExistingReviews { get; set; } = new List<Review>();

        // 3. Để kiểm soát việc hiển thị form (Logic: Đã mua VÀ Chưa đánh giá)
        public bool CanUserReview { get; set; } = false;

        // 4. (Tùy chọn) Hiển thị đánh giá của riêng user này (nếu đã đánh giá)
        public Review? CurrentUserReview { get; set; }
    }
}
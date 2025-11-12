// Vị trí: ViewModels/AddStockViewModel.cs

using System.ComponentModel.DataAnnotations;

namespace Masaofashion.ViewModels
{
    public class AddStockViewModel
    {
        // --- Dùng để xác định biến thể cần nhập ---
        [Required]
        public int ProductSizeId { get; set; }

        // --- Thông tin hiển thị ---
        [Display(Name = "Sản phẩm")]
        public string ProductName { get; set; } = string.Empty;

        [Display(Name = "Màu")]
        public string ColorName { get; set; } = string.Empty;

        [Display(Name = "Size")]
        public string SizeName { get; set; } = string.Empty;

        [Display(Name = "Tồn hiện tại")]
        public int CurrentStock { get; set; }

        // --- Dữ liệu do người dùng nhập ---
        [Display(Name = "Số lượng nhập")]
        [Required(ErrorMessage = "Vui lòng nhập số lượng")]
        [Range(1, 1000000, ErrorMessage = "Số lượng phải lớn hơn 0")]
        public int QuantityToAdd { get; set; }

        [Display(Name = "Ghi chú")]
        [MaxLength(500, ErrorMessage = "Ghi chú quá dài (tối đa 500 ký tự)")]
        public string? Notes { get; set; }
    }
}

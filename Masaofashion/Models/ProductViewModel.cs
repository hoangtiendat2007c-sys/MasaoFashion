using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Masaofashion.ViewModels
{
    // --- 1. VIEWMODEL MỚI CHO SIZE ---
    public class ProductSizeViewModel
    {
        public int Id { get; set; } // Dùng khi Edit

        [Required(ErrorMessage = "Vui lòng nhập tên Size")]
        public string SizeName { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập số lượng")]
        [Range(0, int.MaxValue, ErrorMessage = "Số lượng không hợp lệ")]
        public int StockQuantity { get; set; }
    }

    // --- 2. VIEWMODEL CẬP NHẬT CHO COLOR ---
    public class ProductColorViewModel
    {
        public int Id { get; set; } // Dùng khi Edit

        [Required(ErrorMessage = "Vui lòng nhập tên màu")]
        public string ColorName { get; set; } = "";

        public string? ImagePath { get; set; } // Dùng để hiển thị ảnh cũ khi Edit
        public IFormFile? ImageFile { get; set; } // Dùng để tải ảnh mới

        // XÓA: StockQuantity
        // public int StockQuantity { get; set; } 

        // THÊM: Danh sách các size cho màu này
        public List<ProductSizeViewModel> Sizes { get; set; } = new List<ProductSizeViewModel>();
    }

    // --- 3. VIEWMODEL CẬP NHẬT CHO PRODUCT ---
    public class ProductViewModel
    {
        public int Id { get; set; }

        // --- THÊM MÃ SẢN PHẨM (SKU) ---
        [Required(ErrorMessage = "Vui lòng nhập Mã sản phẩm (SKU)")]
        public string Sku { get; set; } = "";
        // --- KẾT THÚC THÊM SKU ---

        [Required(ErrorMessage = "Vui lòng nhập Tên sản phẩm")]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập Giá")]
        [Range(1, double.MaxValue, ErrorMessage = "Giá phải lớn hơn 0")]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập Thương hiệu")]
        public string Brand { get; set; } = "";

        public string? Description { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn Giới tính")]
        public string Gender { get; set; } = "";

        // Danh sách các màu (vẫn giữ nguyên)
        public List<ProductColorViewModel> Colors { get; set; } = new List<ProductColorViewModel>();

        // SelectList cho Gender (vẫn giữ nguyên)
        public List<SelectListItem> GenderOptions { get; } = new List<SelectListItem>
        {
            new SelectListItem { Value = "Nam", Text = "Nam" },
            new SelectListItem { Value = "Nữ", Text = "Nữ" },
            new SelectListItem { Value = "Unisex", Text = "Unisex" }
        };
    }
}
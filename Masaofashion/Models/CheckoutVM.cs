// File: ViewModels/CheckoutVM.cs
using System.ComponentModel.DataAnnotations;

namespace Masaofashion.ViewModels
{
    /// <summary>
    /// ViewModel dùng cho FORM Checkout (GET/POST)
    /// </summary>
    public class CheckoutVM
    {
        // ----- Thông tin giao hàng -----
        [Required(ErrorMessage = "Vui lòng nhập họ tên người nhận.")]
        [Display(Name = "Họ tên người nhận")]
        public string ReceiverName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")]
        [Display(Name = "Số điện thoại")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ email.")]
        [EmailAddress(ErrorMessage = "Địa chỉ email không hợp lệ.")]
        [Display(Name = "Địa chỉ Email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số nhà, tên đường.")]
        [Display(Name = "Số nhà, Tên đường")]
        public string StreetAddress { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập Phường/Xã.")]
        [Display(Name = "Phường/Xã")]
        public string Ward { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập Quận/Huyện.")]
        [Display(Name = "Quận/Huyện")]
        public string District { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập Tỉnh/Thành phố.")]
        [Display(Name = "Tỉnh/Thành phố")]
        public string City { get; set; } = string.Empty;

        // ----- Thanh toán -----
        [Display(Name = "Phương thức thanh toán")]
        public string PaymentMethod { get; set; } = "COD";

        // Mã voucher do người dùng nhập
        [Display(Name = "Mã giảm giá")]
        public string? VoucherCode { get; set; }

        // ----- Các giá trị tính toán (hiển thị) -----
        [Display(Name = "Tạm tính")]
        public decimal TotalAmount { get; set; }      // Tạm tính gốc

        [Display(Name = "Giảm giá")]
        public decimal DiscountAmount { get; set; }   // Số tiền giảm

        [Display(Name = "Tổng thanh toán")]
        public decimal FinalAmount { get; set; }      // Tổng cuối (đã VAT)
    }

    /// <summary>
    /// Dùng để lưu nhẹ vào Session
    /// </summary>
    public class CheckoutSessionVM
    {
        public string? VoucherCode { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal FinalAmount { get; set; }
    }
}

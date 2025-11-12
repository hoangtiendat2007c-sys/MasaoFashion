// Vị trí: Models/Voucher.cs

using System;
using System.ComponentModel.DataAnnotations;

namespace Masaofashion.Models
{
    public class Voucher
    {
        public int Id { get; set; }
        [Required]
        [StringLength(20)]
        public string Code { get; set; } = string.Empty;
        [Required]
        public decimal DiscountValue { get; set; }
        [Required]
        public string DiscountType { get; set; } = "Percent"; // "Percent" hoặc "Fixed"
        public DateTime ExpirationDate { get; set; } = DateTime.UtcNow.AddDays(30);
        public decimal MinimumOrderAmount { get; set; }
        public bool IsActive { get; set; } = true;
    }
}

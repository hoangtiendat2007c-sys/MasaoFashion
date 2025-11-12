// Vị trí: Models/InventoryTransaction.cs

using Masaofashion.Data; // Hoặc namespace chứa ApplicationUser của bạn
using System;
using System.ComponentModel.DataAnnotations;

namespace Masaofashion.Models
{
    public class InventoryTransaction
    {
        public int Id { get; set; }

        [Required]
        public int ProductSizeId { get; set; } // Khóa ngoại tới ProductSize
        public virtual ProductSize ProductSize { get; set; }

        [Required]
        public int QuantityChange { get; set; } // Số lượng thay đổi

        [Required]
        public DateTime TransactionDate { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; } // PHẢI CÓ DẤU ? (cho phép null)

        public string? UserId { get; set; } // PHẢI LÀ string? (cho phép null)
        public virtual ApplicationUser? User { get; set; } // PHẢI CÓ DẤU ? (cho phép null)
    }
}
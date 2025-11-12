using Masaofashion.Data;
using System;
using System.ComponentModel.DataAnnotations;

namespace Masaofashion.Models
{
    public class Review
    {
        public int Id { get; set; }

        [Required]
        [Range(1, 5)]
        public int Rating { get; set; } // 1-5 sao

        public string? Comment { get; set; }
        public DateTime ReviewDate { get; set; }

        // Khóa ngoại tới Product (Giữ nguyên)
        public int ProductId { get; set; }
        public virtual Product Product { get; set; }

        // ▼▼▼ PHẦN QUAN TRỌNG ▼▼▼
        // Khóa ngoại tới User (DÙNG ApplicationUser)
        [Required]
        public string UserId { get; set; }

        // Trỏ tới lớp ApplicationUser của Identity
        public virtual ApplicationUser User { get; set; }
    }
}
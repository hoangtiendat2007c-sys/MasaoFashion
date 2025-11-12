using Masaofashion.Data;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Masaofashion.Models
{
    public class WishlistItem
    {
        [Key]
        public int Id { get; set; }

        // Khóa ngoại tới Bảng Users (AspNetUsers)
        [Required]
        public string UserId { get; set; }
        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; }

        // Khóa ngoại tới Bảng Products
        [Required]
        public int ProductId { get; set; }
        [ForeignKey("ProductId")]
        public virtual Product Product { get; set; }

        public DateTime DateAdded { get; set; } = DateTime.UtcNow;
    }
}

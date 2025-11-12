// Vị trí: Models/OrderDetail.cs

using System.ComponentModel.DataAnnotations;

namespace Masaofashion.Models
{
    public class OrderDetail
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int ProductId { get; set; }
        public string ColorName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public Order Order { get; set; } = null!;
        public Product Product { get; set; } = null!;
        [Required]
        public string SizeName { get; set; } // <-- THÊM THUỘC TÍNH NÀY
    }
}

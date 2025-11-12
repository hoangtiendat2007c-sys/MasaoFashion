// Vị trí: Models/Order.cs

using System;
using System.Collections.Generic;

namespace Masaofashion.Models
{
    public class Order
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string ShippingAddress { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string ReceiverName { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public DateTime OrderDate { get; set; } = DateTime.UtcNow;
        public string Status { get; set; } = "Pending";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Data.ApplicationUser User { get; set; } = null!;
        public ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
    }
}

namespace Masaofashion.Models
{
    // Đảm bảo bạn đã có file này
    // Vị trí: Models/CartItem.cs

    public class CartItem
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }

        // Sử dụng decimal cho tiền tệ
        public decimal Price { get; set; }

        public string ColorName { get; set; }

        // BẮT BUỘC: Phải có SizeName để phân biệt sản phẩm
        public string SizeName { get; set; }

        public string ImagePath { get; set; }
        public int Quantity { get; set; }

        // Thuộc tính tiện ích để tính tổng tiền cho mỗi dòng
        public decimal Total => Price * Quantity;
    }
}
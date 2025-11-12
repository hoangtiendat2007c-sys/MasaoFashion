namespace Masaofashion.Models
{
    // TẠO MODEL MỚI NÀY
    public class ProductSize
    {
        public int Id { get; set; }
        public string SizeName { get; set; } // S, M, L, 40, 41...
        public int StockQuantity { get; set; } // Số lượng tồn kho cho size này

        // Khóa ngoại liên kết ngược lại ProductColor
        public int ProductColorId { get; set; }
        public virtual ProductColor ProductColor { get; set; }
    }
}
namespace Masaofashion.Models
{
    public class ProductColor
    {
        public int Id { get; set; }
        public string ColorName { get; set; }
        public string? ImagePath { get; set; }

        // public int StockQuantity { get; set; } // <-- XÓA DÒNG NÀY

        public int ProductId { get; set; }
        public virtual Product Product { get; set; }

        // THÊM LIÊN KẾT TỚI SIZE
        public virtual ICollection<ProductSize> ProductSizes { get; set; } = new List<ProductSize>();
    }
}
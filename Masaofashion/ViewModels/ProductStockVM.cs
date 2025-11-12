namespace Masaofashion.ViewModels
{
    public class ProductStockVM
    {
        public string ProductName { get; set; } = string.Empty;
        public int StockQuantity { get; set; }
        public string Sku { get; set; }
        public string ColorName { get; set; }
        public string SizeName { get; set; }
    }
}
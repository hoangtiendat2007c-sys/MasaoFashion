namespace Masaofashion.ViewModels
{
    // Model cho dữ liệu Doanh thu hàng tháng
    public class MonthlySalesDataVM
    {
        public string MonthYear { get; set; } = string.Empty;
        public decimal Total { get; set; }
    }

    // Model cho dữ liệu Sản phẩm bán chạy
    public class TopSellingDataVM
    {
        public string ProductName { get; set; } = string.Empty;
        public int UnitsSold { get; set; }
    }
}
// In ViewModels/AdminDashboardViewModel.cs
namespace Masaofashion.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalProducts { get; set; }
        public int TotalProductVariants { get; set; } // Tổng số màu sắc/biến thể
        public int TotalStockQuantity { get; set; }
        public int NewOrders { get; set; } // Giả sử sau này bạn có quản lý đơn hàng
    }
}
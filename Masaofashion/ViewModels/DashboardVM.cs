// Vị trí: ViewModels/DashboardVM.cs
using System.Collections.Generic;

namespace Masaofashion.ViewModels
{
    public class DashboardVM
    {
        // Doanh thu theo ngày (30 ngày gần nhất)
        public List<string> DailyLabels { get; set; } = new();
        public List<decimal> DailySalesData { get; set; } = new();

        // Doanh thu theo tháng (6 tháng gần nhất)
        public List<string> MonthlyLabels { get; set; } = new();
        public List<decimal> MonthlySalesData { get; set; } = new();

        // Top bán chạy (90 ngày)
        public List<string> TopSellingLabels { get; set; } = new();
        public List<int> TopSellingData { get; set; } = new();

        // Bán ít nhất (90 ngày)
        public List<string> LeastSellingLabels { get; set; } = new();
        public List<int> LeastSellingData { get; set; } = new();
    }
}

// Vị trí: Services/DashboardDataService.cs
using System;
using System.Linq;
using System.Threading.Tasks;
using Masaofashion.Data;
using Masaofashion.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Masaofashion.Services
{
    public interface IDashboardDataService
    {
        Task<(DashboardVM vm, decimal totalSales, int totalOrders, int totalProducts)> BuildAsync();
    }

    public class DashboardDataService : IDashboardDataService
    {
        private readonly AppDbContext _context;

        public DashboardDataService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<(DashboardVM vm, decimal totalSales, int totalOrders, int totalProducts)> BuildAsync()
        {
            var paidStatuses = new[] { "Paid", "Completed", "Done", "ThanhToan", "DaThanhToan" };
            var baseOrders = _context.Orders.AsQueryable();
            var hasPaidStatuses = await _context.Orders.AnyAsync(o => paidStatuses.Contains(o.Status));
            if (hasPaidStatuses)
                baseOrders = baseOrders.Where(o => paidStatuses.Contains(o.Status));

            var totalSales = await (
                from od in _context.OrderDetails
                join o in baseOrders on od.OrderId equals o.Id
                select (decimal)(od.Quantity * od.UnitPrice)
            ).SumAsync();

            var totalOrders = await _context.Orders.CountAsync();
            var totalProducts = await _context.Products.CountAsync();

            var vm = new DashboardVM();

            var today = DateTime.Today;
            var startDay = today.AddDays(-29);

            var dailyQuery = await (
                from od in _context.OrderDetails
                join o in baseOrders on od.OrderId equals o.Id
                where o.OrderDate >= startDay && o.OrderDate <= today
                group (decimal)(od.Quantity * od.UnitPrice) by o.OrderDate.Date into g
                select new { Day = g.Key, Sum = g.Sum() }
            ).ToListAsync();

            for (var d = 0; d < 30; d++)
            {
                var day = startDay.AddDays(d).Date;
                var rec = dailyQuery.FirstOrDefault(x => x.Day == day);
                vm.DailyLabels.Add(day.ToString("dd/MM"));
                vm.DailySalesData.Add(rec?.Sum ?? 0m);
            }

            var monthEnd = new DateTime(today.Year, today.Month, 1);
            var monthStart = monthEnd.AddMonths(-5);

            var monthlyQuery = await (
                from od in _context.OrderDetails
                join o in baseOrders on od.OrderId equals o.Id
                where o.OrderDate >= monthStart && o.OrderDate < monthEnd.AddMonths(1)
                group (decimal)(od.Quantity * od.UnitPrice) by new { o.OrderDate.Year, o.OrderDate.Month } into g
                select new { g.Key.Year, g.Key.Month, Sum = g.Sum() }
            ).ToListAsync();

            for (var m = 0; m < 6; m++)
            {
                var month = monthStart.AddMonths(m);
                var rec = monthlyQuery.FirstOrDefault(x => x.Year == month.Year && x.Month == month.Month);
                vm.MonthlyLabels.Add(month.ToString("MM/yyyy"));
                vm.MonthlySalesData.Add(rec?.Sum ?? 0m);
            }

            var from90 = today.AddDays(-90);

            var topSelling = await (
                from od in _context.OrderDetails
                join o in baseOrders on od.OrderId equals o.Id
                join p in _context.Products on od.ProductId equals p.Id
                where o.OrderDate >= from90
                group od by new { od.ProductId, p.Sku, p.Name } into g
                orderby g.Sum(x => x.Quantity) descending
                select new { Label = (g.Key.Sku ?? "N/A") + " - " + g.Key.Name, Qty = g.Sum(x => x.Quantity) }
            ).Take(10).ToListAsync();

            vm.TopSellingLabels = topSelling.Select(x => x.Label).ToList();
            vm.TopSellingData = topSelling.Select(x => x.Qty).ToList();

            var leastSelling = await (
                from od in _context.OrderDetails
                join o in baseOrders on od.OrderId equals o.Id
                join p in _context.Products on od.ProductId equals p.Id
                where o.OrderDate >= from90
                group od by new { od.ProductId, p.Sku, p.Name } into g
                orderby g.Sum(x => x.Quantity) ascending
                select new { Label = (g.Key.Sku ?? "N/A") + " - " + g.Key.Name, Qty = g.Sum(x => x.Quantity) }
            ).Take(10).ToListAsync();

            vm.LeastSellingLabels = leastSelling.Select(x => x.Label).ToList();
            vm.LeastSellingData = leastSelling.Select(x => x.Qty).ToList();

            return (vm, totalSales, totalOrders, totalProducts);
        }
    }
}

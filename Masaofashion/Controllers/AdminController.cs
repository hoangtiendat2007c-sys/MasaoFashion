// Vị trí: Controllers/AdminController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Masaofashion.Data;
using Microsoft.EntityFrameworkCore;
using Masaofashion.ViewModels;
using Masaofashion.Models;        // Sử dụng Models
using Masaofashion.Utility;       // Sử dụng PaginatedList từ Utility
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic; // Sử dụng List
using System;                     // Sử dụng DateTime

namespace Masaofashion.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;

        public AdminController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Admin/Dashboard (Giữ nguyên)
        public async Task<IActionResult> Dashboard()
        {
            // 1. Basic Stats
            decimal totalSales = await _context.Orders
                                         .Where(o => o.Status == "Completed")
                                         .SumAsync(o => (decimal?)o.TotalAmount) ?? 0m;
            int totalOrders = await _context.Orders.CountAsync();
            int totalProducts = await _context.Products.CountAsync();
            int totalCustomers = await _context.Users.CountAsync(); // Giả định dùng Identity

            ViewData["TotalSales"] = totalSales;
            ViewData["TotalOrders"] = totalOrders;
            ViewData["TotalProducts"] = totalProducts;
            ViewData["TotalCustomers"] = totalCustomers;

            // 2. Chart Data
            var monthlySalesData = await GetMonthlySalesDataAsync();
            var topSellingData = await GetTopSellingProductsAsync(5);

            var viewModel = new DashboardVM
            {
                MonthlyLabels = monthlySalesData.Select(x => x.MonthYear).ToList(),
                MonthlySalesData = monthlySalesData.Select(x => x.Total).ToList(),
                TopSellingLabels = topSellingData.Select(x => x.ProductName).ToList(),
                TopSellingData = topSellingData.Select(x => x.UnitsSold).ToList()
            };

            return View(viewModel); // Views/Admin/Dashboard.cshtml
        }

        // ======= BỔ SUNG: API JSON để Dashboard làm mới dữ liệu (không ảnh hưởng chức năng cũ) =======
        // GET: /Admin/DashboardData
        [HttpGet]
        public async Task<IActionResult> DashboardData()
        {
            decimal totalSales = await _context.Orders
                                         .Where(o => o.Status == "Completed")
                                         .SumAsync(o => (decimal?)o.TotalAmount) ?? 0m;
            int totalOrders = await _context.Orders.CountAsync();
            int totalProducts = await _context.Products.CountAsync();

            var monthlySalesData = await GetMonthlySalesDataAsync();
            var topSellingData = await GetTopSellingProductsAsync(5);

            var vm = new DashboardVM
            {
                MonthlyLabels = monthlySalesData.Select(x => x.MonthYear).ToList(),
                MonthlySalesData = monthlySalesData.Select(x => x.Total).ToList(),
                TopSellingLabels = topSellingData.Select(x => x.ProductName).ToList(),
                TopSellingData = topSellingData.Select(x => x.UnitsSold).ToList()
            };

            return Json(new
            {
                totals = new
                {
                    totalSales,
                    totalOrders,
                    totalProducts
                },
                charts = new
                {
                    monthlyLabels = vm.MonthlyLabels,
                    monthlySalesData = vm.MonthlySalesData,
                    topSellingLabels = vm.TopSellingLabels,
                    topSellingData = vm.TopSellingData
                }
            });
        }
        // ======= HẾT PHẦN BỔ SUNG =======


        // =================================================================
        // GET: /Admin/ProductStock (ĐÃ SỬA LỖI LỌC)
        // Lấy TẤT CẢ chi tiết tồn kho theo Size/Màu/SKU
        // =================================================================
        public async Task<IActionResult> ProductStock()
        {
            // Lấy TẤT CẢ chi tiết tồn kho (đã xóa bộ lọc .Where và .Take)
            var allStockDetails = await _context.ProductSizes
                .Include(ps => ps.ProductColor)     // Nối đến ProductColor
                    .ThenInclude(pc => pc.Product)  // Từ ProductColor nối đến Product
                .Select(ps => new ProductStockVM
                {
                    // Lấy thông tin từ các bảng đã Join
                    ProductName = ps.ProductColor.Product.Name,
                    Sku = ps.ProductColor.Product.Sku,
                    ColorName = ps.ProductColor.ColorName,
                    SizeName = ps.SizeName,
                    StockQuantity = ps.StockQuantity
                })
                .OrderBy(vm => vm.ProductName)      // Sắp xếp theo Tên SP
                .ThenBy(vm => vm.ColorName)         // Sau đó theo Màu
                .ThenBy(vm => vm.SizeName)          // Sau đó theo Size
                .ToListAsync();

            // Sắp xếp lại: Hiển thị tồn kho thấp nhất lên đầu (hoặc 0)
            var sortedStock = allStockDetails.OrderBy(s => s.StockQuantity).ToList();

            // Trả về View với @model IEnumerable<ProductStockVM>
            return View(sortedStock);
        }
        // =================================================================
        // HẾT PHẦN CẬP NHẬT
        // =================================================================


        // GET: /Admin/Orders (Giữ nguyên)
        [HttpGet]
        public async Task<IActionResult> Orders(string statusFilter = null, string sortOrder = "date_desc", int page = 1)
        {
            const int PageSize = 10;
            if (page < 1) page = 1;

            var ordersQuery = _context.Orders.Include(o => o.User).AsQueryable();

            // 1. Lọc
            if (!string.IsNullOrEmpty(statusFilter))
            {
                ordersQuery = ordersQuery.Where(o => o.Status == statusFilter);
            }

            // 2. Sắp xếp
            ViewData["CurrentSort"] = sortOrder;
            ViewData["DateSortParm"] = sortOrder == "date_asc" ? "date_desc" : "date_asc";
            ViewData["TotalSortParm"] = sortOrder == "total_asc" ? "total_desc" : "total_asc";
            ViewData["StatusSortParm"] = sortOrder == "status_asc" ? "status_desc" : "status_asc";

            switch (sortOrder)
            {
                case "date_asc":
                    ordersQuery = ordersQuery.OrderBy(o => o.OrderDate);
                    break;
                case "total_desc":
                    ordersQuery = ordersQuery.OrderByDescending(o => o.TotalAmount);
                    break;
                case "total_asc":
                    ordersQuery = ordersQuery.OrderBy(o => o.TotalAmount);
                    break;
                case "status_desc":
                    ordersQuery = ordersQuery.OrderByDescending(o => o.Status);
                    break;
                case "status_asc":
                    ordersQuery = ordersQuery.OrderBy(o => o.Status);
                    break;
                default: // date_desc
                    ordersQuery = ordersQuery.OrderByDescending(o => o.OrderDate);
                    break;
            }

            // 3. Phân trang bằng PaginatedList.CreateAsync
            var paginatedOrders = await PaginatedList<Order>.CreateAsync(ordersQuery, page, PageSize);

            ViewData["CurrentFilter"] = statusFilter;
            return View(paginatedOrders);
        }

        // GET: /Admin/OrderDetails/{id} (Giữ nguyên)
        public async Task<IActionResult> OrderDetails(int id)
        {
            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }
            return View(order); // Views/Admin/OrderDetails.cshtml
        }

        // POST: /Admin/UpdateOrderStatus/{id} (Giữ nguyên)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateOrderStatus(int id, string newStatus)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order == null)
            {
                TempData["Error"] = "Không tìm thấy đơn hàng.";
                return RedirectToAction(nameof(Orders));
            }

            var validStatuses = new[] { "Pending", "Processing", "Shipped", "Completed", "Cancelled" };
            if (!validStatuses.Contains(newStatus))
            {
                TempData["Error"] = "Trạng thái cập nhật không hợp lệ.";
                return RedirectToAction(nameof(OrderDetails), new { id = id });
            }

            order.Status = newStatus;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã cập nhật trạng thái đơn hàng #{id} thành '{newStatus}'.";

            return RedirectToAction(nameof(OrderDetails), new { id = id });
        }

        // =================================================================
        // CÁC HÀM TRỢ GIÚP LẤY DỮ LIỆU BIỂU ĐỒ (Giữ nguyên)
        // =================================================================

        private async Task<List<MonthlySalesDataVM>> GetMonthlySalesDataAsync()
        {
            var sixMonthsAgo = DateTime.Today.AddMonths(-6).Date;

            var rawSalesData = await _context.Orders
                .Where(o => o.OrderDate >= sixMonthsAgo && o.Status == "Completed")
                .GroupBy(o => new { o.OrderDate.Year, o.OrderDate.Month })
                .Select(g => new
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    Total = g.Sum(o => o.TotalAmount)
                })
                .OrderBy(g => g.Year).ThenBy(g => g.Month)
                .ToListAsync();

            var sales = rawSalesData.Select(s => new MonthlySalesDataVM
            {
                MonthYear = $"{s.Month}/{s.Year}",
                Total = s.Total
            }).ToList();

            // Điền các tháng thiếu dữ liệu với giá trị 0
            var result = new List<MonthlySalesDataVM>();
            var currentDateLoop = sixMonthsAgo;
            while (currentDateLoop.Year < DateTime.Today.Year ||
                  (currentDateLoop.Year == DateTime.Today.Year && currentDateLoop.Month <= DateTime.Today.Month))
            {
                var monthYear = $"{currentDateLoop.Month}/{currentDateLoop.Year}";
                var existingData = sales.FirstOrDefault(s => s.MonthYear == monthYear);
                result.Add(existingData ?? new MonthlySalesDataVM { MonthYear = monthYear, Total = 0 });
                currentDateLoop = currentDateLoop.AddMonths(1);
            }

            return result.OrderBy(x => DateTime.Parse($"01/{x.MonthYear}")).ToList();
        }

        private async Task<List<TopSellingDataVM>> GetTopSellingProductsAsync(int count)
        {
            var topSelling = await _context.OrderDetails
                .Where(od => od.Order.Status == "Completed")
                .Include(od => od.Product)
                .GroupBy(od => od.Product.Name) // Nhóm theo Tên Sản phẩm
                .Select(g => new TopSellingDataVM
                {
                    ProductName = g.Key ?? "N/A",
                    UnitsSold = g.Sum(od => od.Quantity)
                })
                .OrderByDescending(x => x.UnitsSold)
                .Take(count)
                .ToListAsync();

            return topSelling;
        }
    }
}

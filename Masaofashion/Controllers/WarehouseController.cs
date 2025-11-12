// Vị trí: Controllers/WarehouseController.cs

using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Masaofashion.Data;
using Masaofashion.Models;
using Masaofashion.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Masaofashion.Controllers
{
    // Chỉ Admin mới được truy cập Controller này
    [Authorize(Roles = "Admin")]
    public class WarehouseController : Controller
    {
        private readonly AppDbContext _context;

        public WarehouseController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Warehouse/Index
        // Hiển thị danh sách các biến thể Size (nơi quản lý tồn kho)
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // Lấy danh sách ProductSizes thay vì ProductColors
            var productVariants = await _context.ProductSizes
                .Include(ps => ps.ProductColor)          // Lấy thông tin Màu
                    .ThenInclude(pc => pc.Product)       // Lấy thông tin Sản phẩm từ Màu
                .OrderBy(ps => ps.ProductColor.Product.Name) // Sắp xếp theo Tên SP
                .ThenBy(ps => ps.ProductColor.ColorName)     // Rồi đến Tên Màu
                .ThenBy(ps => ps.SizeName)                   // Rồi đến Tên Size
                .AsNoTracking()
                .ToListAsync();

            // View Views/Warehouse/Index.cshtml cần dùng @model List<ProductSize>
            return View(productVariants);
        }

        // GET: /Warehouse/AddStock/{id} (id là ProductSizeId)
        // Form để nhập kho cho một Size cụ thể
        [HttpGet]
        public async Task<IActionResult> AddStock(int? id) // id bây giờ là ProductSizeId
        {
            if (id == null)
                return NotFound();

            // Tìm ProductSize theo Id, lấy kèm thông tin Màu và Sản phẩm
            var productSize = await _context.ProductSizes
                .Include(ps => ps.ProductColor)
                    .ThenInclude(pc => pc.Product)
                .FirstOrDefaultAsync(ps => ps.Id == id); // Tìm theo ProductSize.Id

            if (productSize == null)
                return NotFound();

            // Tạo ViewModel cho form nhập kho
            var model = new AddStockViewModel
            {
                ProductSizeId = productSize.Id, // <-- Id của Size
                ProductName = productSize.ProductColor?.Product?.Name ?? "(N/A)",
                ColorName = productSize.ProductColor?.ColorName ?? "(N/A)",
                SizeName = productSize.SizeName ?? "(N/A)", // <-- Thêm SizeName
                CurrentStock = productSize.StockQuantity     // <-- Lấy tồn kho từ ProductSize
            };

            // View Views/Warehouse/AddStock.cshtml cần dùng @model AddStockViewModel
            return View(model);
        }

        // POST: /Warehouse/AddStock
        // Xử lý việc nhập kho
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddStock([FromForm] AddStockViewModel model) // Model binding từ form
        {
            if (!ModelState.IsValid)
            {
                // Nếu ModelState không hợp lệ ngay từ đầu, load lại thông tin và trả về View
                return await ReloadAddStockViewWithError(model);
            }

            // Tìm ProductSize cần cập nhật kho dựa trên ProductSizeId từ model
            var productSize = await _context.ProductSizes
                .Include(ps => ps.ProductColor)
                    .ThenInclude(pc => pc.Product)
                .FirstOrDefaultAsync(ps => ps.Id == model.ProductSizeId);

            if (productSize == null)
            {
                ModelState.AddModelError("", $"Không tìm thấy biến thể Size với ID {model.ProductSizeId}");
                return await ReloadAddStockViewWithError(model);
            }

            // Bắt đầu Transaction để đảm bảo tính toàn vẹn
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // 1) Cập nhật số lượng tồn kho của ProductSize
                checked
                {
                    productSize.StockQuantity += model.QuantityToAdd; // Cộng thêm số lượng mới nhập
                }
                _context.ProductSizes.Update(productSize);

                // Lấy User ID của admin đang thực hiện
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

                // 2) Tạo bản ghi lịch sử nhập kho (InventoryTransaction)
                // Lưu ý: InventoryTransaction phải có các cột tương ứng trong Model/DbContext
                var inventoryTransaction = new InventoryTransaction
                {
                    ProductSizeId = model.ProductSizeId,      // Liên kết với ProductSizeId
                    QuantityChange = model.QuantityToAdd,     // Số lượng nhập vào (dương)
                    TransactionDate = DateTime.UtcNow,        // UtcNow cho server
                    Notes = model.Notes,
                    UserId = userId                           // Lưu User thực hiện (kiểu string?)
                };

                _context.InventoryTransactions.Add(inventoryTransaction);

                // 3) Lưu thay đổi vào CSDL (cả StockQuantity và InventoryTransaction)
                await _context.SaveChangesAsync();

                // 4) Commit Transaction nếu mọi thứ thành công
                await transaction.CommitAsync();

                TempData["Success"] =
                    $"Nhập kho thành công +{model.QuantityToAdd} cho {productSize.ProductColor?.Product?.Name} - {productSize.ProductColor?.ColorName} - Size {productSize.SizeName}.";
                return RedirectToAction(nameof(Index)); // Quay về trang danh sách kho
            }
            catch (Exception ex)
            {
                // Rollback Transaction nếu có lỗi xảy ra
                await transaction.RollbackAsync();
                ModelState.AddModelError("", "Đã xảy ra lỗi trong quá trình nhập kho: " + ex.Message);
                return await ReloadAddStockViewWithError(model);
            }
        }

        // GET: /Warehouse/History/{id} (id là ProductSizeId)
        // Xem lịch sử nhập/xuất kho của một Size cụ thể
        [HttpGet]
        public async Task<IActionResult> History(int? id) // id bây giờ là ProductSizeId
        {
            if (id == null)
                return NotFound();

            // Tìm ProductSize để hiển thị thông tin tiêu đề
            var productSize = await _context.ProductSizes
                .Include(ps => ps.ProductColor)
                    .ThenInclude(pc => pc.Product)
                .AsNoTracking()
                .FirstOrDefaultAsync(ps => ps.Id == id);

            if (productSize == null)
                return NotFound($"Không tìm thấy biến thể Size với ID {id}");

            // Truyền thông tin SP/Màu/Size sang View qua ViewBag
            ViewBag.ProductInfo = $"{productSize.ProductColor?.Product?.Name} - Màu: {productSize.ProductColor?.ColorName} - Size: {productSize.SizeName}";
            ViewBag.ProductSizeId = id; // Truyền ID để View có thể link lại AddStock

            // Lấy lịch sử giao dịch của ProductSize này
            var history = await _context.InventoryTransactions
                .Include(t => t.User) // Nếu có nav User
                .Where(t => t.ProductSizeId == id) // Lọc theo ProductSizeId
                .OrderByDescending(t => t.TransactionDate)
                .AsNoTracking()
                .ToListAsync();

            // View Views/Warehouse/History.cshtml: @model List<InventoryTransaction>
            return View(history);
        }

        // ===== Helpers =====

        // Hàm trợ giúp để tải lại thông tin cho View AddStock khi có lỗi
        private async Task<IActionResult> ReloadAddStockViewWithError(AddStockViewModel model)
        {
            if (model.ProductSizeId > 0)
            {
                var productInfo = await _context.ProductSizes
                    .Include(ps => ps.ProductColor)
                        .ThenInclude(pc => pc.Product)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(ps => ps.Id == model.ProductSizeId);

                if (productInfo != null)
                {
                    // Gán lại thông tin hiển thị vào model (không gán lại QuantityToAdd và Notes)
                    model.ProductName = productInfo.ProductColor?.Product?.Name ?? "Không rõ";
                    model.ColorName = productInfo.ProductColor?.ColorName ?? "Không rõ";
                    model.SizeName = productInfo.SizeName ?? "Không rõ";
                    model.CurrentStock = productInfo.StockQuantity;
                }
                else
                {
                    // Nếu ID không hợp lệ, xóa thông tin hiển thị để tránh lỗi
                    model.ProductName = "Không rõ";
                    model.ColorName = "Không rõ";
                    model.SizeName = "Không rõ";
                    model.CurrentStock = 0;
                    ModelState.AddModelError("ProductSizeId", "ID Biến thể Size không hợp lệ.");
                }
            }
            else
            {
                model.ProductName = "Không rõ";
                model.ColorName = "Không rõ";
                model.SizeName = "Không rõ";
                model.CurrentStock = 0;
            }

            return View("AddStock", model);
        }
    }
}

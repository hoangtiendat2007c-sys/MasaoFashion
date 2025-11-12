    using Masaofashion.Data;
    using Masaofashion.Models;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.EntityFrameworkCore;
    using System.Linq;
    using System.Threading.Tasks;

    [Authorize(Roles = "Admin")] // Bắt buộc là Admin
    public class PromotionController : Controller
    {
        private readonly AppDbContext _context;

        public PromotionController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Promotion
        // Trang chính: Hiển thị TẤT CẢ sản phẩm và trạng thái KM
        public async Task<IActionResult> Index()
        {
            var products = await _context.Products
                .Include(p => p.ProductColors)
                .Select(p => new ProductPromotionViewModel
                {
                    ProductId = p.Id,
                    Name = p.Name,
                    OriginalPrice = p.Price,
                    SalePrice = p.SalePrice,
                    SaleStartDate = p.SaleStartDate, // Include start date
                    SaleEndDate = p.SaleEndDate,
                    ImagePath = p.ProductColors.Select(pc => pc.ImagePath).FirstOrDefault() ?? "/images/placeholder.png" // Provide placeholder
                })
                .OrderBy(p => p.Name)
                .ToListAsync();

            return View(products);
        }

        // GET: /Promotion/Edit/5
        // Trang sửa khuyến mãi cho 1 sản phẩm
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();

            var model = new ProductPromotionViewModel
            {
                ProductId = product.Id,
                Name = product.Name,
                OriginalPrice = product.Price,
                SalePrice = product.SalePrice,
                SaleStartDate = product.SaleStartDate, // Include start date
                SaleEndDate = product.SaleEndDate
            };

            return View(model);
        }

        // POST: /Promotion/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ProductPromotionViewModel model)
        {
            var product = await _context.Products.FindAsync(model.ProductId);
            if (product == null) return NotFound();

            // Validate dates: Start date must be before or same as end date if both exist
            if (model.SaleStartDate.HasValue && model.SaleEndDate.HasValue && model.SaleStartDate > model.SaleEndDate)
            {
                ModelState.AddModelError("SaleStartDate", "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.");
                // Re-populate necessary data for the view if validation fails
                return View(model); // Return the view with the validation error
            }


            // Save promotion only if all required fields are present and valid
            if (model.SalePrice.HasValue && model.SaleStartDate.HasValue && model.SaleEndDate.HasValue && model.SaleStartDate <= model.SaleEndDate)
            {
                // Ensure SalePrice is not greater than OriginalPrice
                if (model.SalePrice > product.Price)
                {
                    ModelState.AddModelError("SalePrice", "Giá khuyến mãi không được lớn hơn giá gốc.");
                    return View(model);
                }

                product.SalePrice = model.SalePrice;
                product.SaleStartDate = model.SaleStartDate; // Save start date
                product.SaleEndDate = model.SaleEndDate;
                TempData["Success"] = $"Áp dụng khuyến mãi cho '{product.Name}' thành công!";
            }
            else
            {
                // If any of the required fields are missing or dates invalid, remove the promotion
                product.SalePrice = null;
                product.SaleStartDate = null; // Remove start date
                product.SaleEndDate = null;
                TempData["Success"] = $"Đã xóa khuyến mãi khỏi '{product.Name}'.";
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
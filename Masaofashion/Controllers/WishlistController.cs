using Masaofashion.Data;
using Masaofashion.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Masaofashion.Controllers
{
    // Yêu cầu người dùng phải đăng nhập để xem/dùng Yêu thích
    [Authorize]
    public class WishlistController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public WishlistController(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Lấy UserId của người dùng đang đăng nhập
        private string GetUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        // GET: /Wishlist/Index
        // Trang hiển thị danh sách yêu thích
        public async Task<IActionResult> Index()
        {
            var userId = GetUserId();

            var wishlistItems = await _context.WishlistItems
                .Where(w => w.UserId == userId)
                .Include(w => w.Product)                // Lấy thông tin Sản phẩm
                .ThenInclude(p => p.ProductColors) // Lấy thông tin Màu sắc (để hiển thị ảnh)
                .OrderByDescending(w => w.DateAdded)
                .ToListAsync();

            return View(wishlistItems);
        }

        // POST: /Wishlist/Add
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId)
        {
            var userId = GetUserId();
            var product = await _context.Products.FindAsync(productId);

            if (product == null)
            {
                TempData["Error"] = "Sản phẩm không tồn tại.";
                return RedirectToAction("Index", "Shop");
            }

            // Kiểm tra xem đã yêu thích sản phẩm này chưa
            bool alreadyExists = await _context.WishlistItems
                .AnyAsync(w => w.UserId == userId && w.ProductId == productId);

            if (alreadyExists)
            {
                TempData["Success"] = $"Sản phẩm '{product.Name}' đã có trong danh sách yêu thích của bạn.";
                // Quay lại trang trước đó
                return Redirect(Request.Headers["Referer"].ToString() ?? Url.Action("Index", "Shop"));
            }

            // Nếu chưa, thêm mới
            var wishlistItem = new WishlistItem
            {
                UserId = userId,
                ProductId = productId
            };

            _context.WishlistItems.Add(wishlistItem);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã thêm '{product.Name}' vào danh sách yêu thích!";
            // Quay lại trang trước đó
            return Redirect(Request.Headers["Referer"].ToString() ?? Url.Action("Index", "Shop"));
        }

        // POST: /Wishlist/Remove
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int productId)
        {
            var userId = GetUserId();

            // Tìm mục yêu thích để xóa
            var wishlistItem = await _context.WishlistItems
                .FirstOrDefaultAsync(w => w.UserId == userId && w.ProductId == productId);

            if (wishlistItem != null)
            {
                _context.WishlistItems.Remove(wishlistItem);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Đã xóa sản phẩm khỏi danh sách yêu thích.";
            }
            else
            {
                TempData["Error"] = "Không tìm thấy sản phẩm trong danh sách yêu thích.";
            }

            // Quay lại trang Yêu thích (hoặc trang trước đó nếu muốn)
            return RedirectToAction("Index");
        }
    }
}

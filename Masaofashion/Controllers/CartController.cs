using Masaofashion.Models;
using Masaofashion.Utility; // Sử dụng SessionExtensions
using Microsoft.AspNetCore.Mvc;
using Masaofashion.Data;
using Microsoft.EntityFrameworkCore;

namespace Masaofashion.Controllers
{
    // Vị trí: Controllers/CartController.cs

    public class CartController : Controller
    {
        private readonly AppDbContext _context;

        public CartController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Cart/Index (Trang Giỏ hàng)
        // Hành động này sẽ trả về view tại: Views/Cart/Index.cshtml
        public IActionResult Index()
        {
            List<CartItem> cart = HttpContext.Session.GetJson<List<CartItem>>("Cart") ?? new List<CartItem>();
            return View(cart);
        }

        // POST: /Cart/AddToCart
        [HttpPost]
        public IActionResult AddToCart(int productId, string colorName, string sizeName, int quantity) // PHẢI CÓ sizeName
        {
            // 1. Lấy giỏ hàng
            List<CartItem> cart = HttpContext.Session.GetJson<List<CartItem>>("Cart") ?? new List<CartItem>();

            // 2. Tìm kiếm (Dựa trên ProductId, ColorName VÀ SizeName)
            var existingItem = cart.FirstOrDefault(i => i.ProductId == productId &&
                                                        i.ColorName == colorName &&
                                                        i.SizeName == sizeName); // Thêm điều kiện sizeName

            // LẤY DỮ LIỆU TỪ DB
            var productInfo = _context.Products
                .Include(p => p.ProductColors)
                .FirstOrDefault(p => p.Id == productId);

            if (productInfo == null) return NotFound("Không tìm thấy sản phẩm");

            var colorInfo = productInfo.ProductColors.FirstOrDefault(c => c.ColorName == colorName);
            if (colorInfo == null) return NotFound("Màu sắc không hợp lệ");

            // TODO: Bạn nên kiểm tra tồn kho (StockQuantity) của sizeName ở đây trước khi thêm
            // var sizeInfo = _context.ProductSizes.FirstOrDefault(s => s.ProductColorId == colorInfo.Id && s.SizeName == sizeName);
            // if (sizeInfo == null || sizeInfo.StockQuantity < quantity)
            // {
            //     TempData["Error"] = "Sản phẩm với size này đã hết hàng hoặc số lượng không đủ!";
            //     return RedirectToAction("Details", "Shop", new { id = productId });
            // }

            if (existingItem != null)
            {
                // Nếu đã có: Tăng số lượng
                // (Nên kiểm tra tồn kho: existingItem.Quantity + quantity <= sizeInfo.StockQuantity)
                existingItem.Quantity += quantity;
            }
            else
            {
                // Nếu chưa có: Thêm mới
                var newItem = new CartItem
                {
                    ProductId = productId,
                    ProductName = productInfo.Name,
                    // Lấy giá Sale nếu có, nếu không lấy giá gốc
                    Price = (productInfo.SalePrice.HasValue) ? productInfo.SalePrice.Value : productInfo.Price,
                    ColorName = colorName,
                    SizeName = sizeName, // <-- LƯU SIZE
                    ImagePath = colorInfo.ImagePath,
                    Quantity = quantity
                };
                cart.Add(newItem);
            }

            // 3. Lưu lại giỏ hàng
            HttpContext.Session.SetJson("Cart", cart);

            TempData["Success"] = $"Đã thêm {quantity} {productInfo.Name} (Màu: {colorName}, Size: {sizeName}) vào giỏ!";

            // Chuyển hướng đến trang Index của CartController (Views/Cart/Index.cshtml)
            return RedirectToAction("Index");
        }

        // POST: /Cart/Update
        [HttpPost]
        public IActionResult Update(int productId, string colorName, string sizeName, int newQuantity) // PHẢI CÓ sizeName
        {
            List<CartItem> cart = HttpContext.Session.GetJson<List<CartItem>>("Cart") ?? new List<CartItem>();

            // Thêm sizeName vào điều kiện tìm
            var item = cart.FirstOrDefault(i => i.ProductId == productId &&
                                                i.ColorName == colorName &&
                                                i.SizeName == sizeName);

            if (item != null)
            {
                if (newQuantity > 0)
                {
                    // (Nên kiểm tra tồn kho trước khi cập nhật)
                    item.Quantity = newQuantity;
                    TempData["Success"] = "Cập nhật giỏ hàng thành công!";
                }
                else
                {
                    // Nếu số lượng <= 0, coi như là xóa
                    cart.Remove(item);
                    TempData["Success"] = "Đã xóa sản phẩm khỏi giỏ hàng.";
                }

                HttpContext.Session.SetJson("Cart", cart);
            }

            return RedirectToAction("Index");
        }

        // GET: /Cart/Remove
        public IActionResult Remove(int productId, string colorName, string sizeName) // PHẢI CÓ sizeName
        {
            List<CartItem> cart = HttpContext.Session.GetJson<List<CartItem>>("Cart") ?? new List<CartItem>();

            // Thêm sizeName vào điều kiện xóa
            cart.RemoveAll(i => i.ProductId == productId &&
                                i.ColorName == colorName &&
                                i.SizeName == sizeName);

            HttpContext.Session.SetJson("Cart", cart);

            TempData["Success"] = "Đã xóa sản phẩm khỏi giỏ hàng.";
            return RedirectToAction("Index");
        }
    }
}
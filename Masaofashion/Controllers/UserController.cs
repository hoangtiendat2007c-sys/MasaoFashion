using Masaofashion.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq; // <-- Thêm Using này
using System.Security.Claims;
using System.Threading.Tasks; // <-- Thêm Using này

namespace Masaofashion.Controllers
{
    [Authorize] // Yêu cầu đăng nhập để truy cập
    public class UserController : Controller
    {
        private readonly AppDbContext _context;

        public UserController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /User/Orders (Lịch sử Đơn hàng)
        // CẬP NHẬT: Chuyển sang async Task và thêm Include cho Reviews
        public async Task<IActionResult> Orders()
        {
            // Lấy ID người dùng hiện tại
            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // CẬP NHẬT: Thêm Include() để lấy Product và Reviews
            // Logic: Lấy tất cả Order của UserId này
            var orders = await _context.Orders
                .Where(o => o.UserId == userId)
                .Include(o => o.OrderDetails)
                    .ThenInclude(d => d.Product) // Lấy thông tin sản phẩm
                        .ThenInclude(p => p.Reviews.Where(r => r.UserId == userId)) // <-- CHỈ LẤY REVIEW CỦA USER NÀY
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync(); // Chuyển sang async

            return View(orders);
        }

        // GET: /User/OrderDetails/{id} (Chi tiết 1 Đơn hàng)
        // CẬP NHẬT: Chuyển sang async Task
        public async Task<IActionResult> OrderDetails(int id)
        {
            // Lấy Order và OrderDetails
            var order = await _context.Orders
                .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product)
                .FirstOrDefaultAsync(o => o.Id == id); // Chuyển sang async

            // Kiểm tra quyền sở hữu đơn hàng
            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (order == null || order.UserId != userId)
            {
                return Unauthorized();
            }

            return View(order);
        }
    }
}
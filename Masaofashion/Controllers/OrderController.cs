using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System;

using Microsoft.AspNetCore.Http;        // Session
using Masaofashion.Data;            // AppDbContext
using Masaofashion.Models;          // Order, OrderDetail, ProductSize, ...
using Masaofashion.ViewModels;      // CheckoutVM, CheckoutSessionVM, CartItem
using Masaofashion.Utility;         // Session GetJson/SetJson
using Masaofashion.Services;        // IEmailSender

namespace Masaofashion.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IEmailSender _emailSender;

        public OrderController(AppDbContext context, IEmailSender emailSender)
        {
            _context = context;
            _emailSender = emailSender;
        }

        // GET: /Order/Checkout
        [HttpGet]
        public async Task<IActionResult> Checkout(string? voucherCode)
        {
            var cartItems = HttpContext.Session.GetJson<List<CartItem>>("Cart") ?? new List<CartItem>();
            if (!cartItems.Any())
            {
                TempData["Error"] = "Giỏ hàng của bạn trống, không thể thanh toán.";
                return RedirectToAction("Index", "Cart");
            }

            // 1) Tính tạm tính
            decimal subtotal = cartItems.Sum(i => i.Total);

            var vm = new CheckoutVM
            {
                VoucherCode = voucherCode,
                TotalAmount = subtotal,
                DiscountAmount = 0m,
                FinalAmount = subtotal
            };

            // 2) Áp mã giảm giá (nếu có)
            if (!string.IsNullOrEmpty(voucherCode))
            {
                // Gọi logic đã sửa
                var result = await ApplyVoucherLogic(voucherCode, subtotal);
                if (result.Success)
                {
                    vm.DiscountAmount = result.Discount;
                    vm.FinalAmount = subtotal - result.Discount;
                    TempData["VoucherSuccess"] = $"Áp dụng mã {voucherCode} thành công! Giảm {result.Discount:N0} đ.";
                }
                else
                {
                    vm.VoucherCode = null;
                    TempData["VoucherError"] = result.ErrorMessage;
                }
            }

            // 3) VAT 10%
            decimal vat = (vm.FinalAmount) * 0.10m;
            vm.FinalAmount += vat;

            // 4) Tự động điền thông tin user nếu rỗng
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = await _context.Users.FindAsync(userId);
            if (user != null)
            {
                vm.ReceiverName = vm.ReceiverName ?? (user.FullName ?? "");
                vm.PhoneNumber = vm.PhoneNumber ?? (user.PhoneNumber ?? "");
                vm.Email = vm.Email ?? (user.Email ?? "");
            }

            ViewData["CartItems"] = cartItems;
            ViewData["VATAmount"] = vat;

            // 5) Lưu bản tĩnh vào Session (giá trị đã tính)
            HttpContext.Session.SetJson("CheckoutData", new CheckoutSessionVM
            {
                VoucherCode = vm.VoucherCode,
                DiscountAmount = vm.DiscountAmount,
                FinalAmount = vm.FinalAmount
            });

            return View(vm);
        }

        // POST: /Order/Checkout (Áp dụng voucher mà không mất dữ liệu form)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(CheckoutVM model)
        {
            var cartItems = HttpContext.Session.GetJson<List<CartItem>>("Cart") ?? new List<CartItem>();
            if (!cartItems.Any())
            {
                TempData["Error"] = "Giỏ hàng của bạn trống, không thể thanh toán.";
                return RedirectToAction("Index", "Cart");
            }

            // 1) Tính tạm tính
            decimal subtotal = cartItems.Sum(i => i.Total);

            // 2) Áp mã giảm giá dùng model.VoucherCode
            model.TotalAmount = subtotal;
            model.DiscountAmount = 0m;
            model.FinalAmount = subtotal;

            if (!string.IsNullOrWhiteSpace(model.VoucherCode))
            {
                // Gọi logic đã sửa
                var result = await ApplyVoucherLogic(model.VoucherCode, subtotal);
                if (result.Success)
                {
                    model.DiscountAmount = result.Discount;
                    model.FinalAmount = subtotal - result.Discount;
                    TempData["VoucherSuccess"] = $"Áp dụng mã {model.VoucherCode} thành công! Giảm {result.Discount:N0} đ.";
                }
                else
                {
                    model.VoucherCode = null;
                    TempData["VoucherError"] = result.ErrorMessage;
                    model.FinalAmount = subtotal;
                }
            }

            // 3) VAT 10%
            decimal vat = model.FinalAmount * 0.10m;
            model.FinalAmount += vat;

            // 4) Chỉ auto-fill nếu các field rỗng (không ghi đè người dùng đã nhập)
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = await _context.Users.FindAsync(userId);
            if (user != null)
            {
                if (string.IsNullOrWhiteSpace(model.ReceiverName)) model.ReceiverName = user.FullName ?? "";
                if (string.IsNullOrWhiteSpace(model.PhoneNumber)) model.PhoneNumber = user.PhoneNumber ?? "";
                if (string.IsNullOrWhiteSpace(model.Email)) model.Email = user.Email ?? "";
            }

            // 5) Truyền dữ liệu phụ sang View
            ViewData["CartItems"] = cartItems;
            ViewData["VATAmount"] = vat;

            // 6) Lưu bản tĩnh vào Session
            HttpContext.Session.SetJson("CheckoutData", new CheckoutSessionVM
            {
                VoucherCode = model.VoucherCode,
                DiscountAmount = model.DiscountAmount,
                FinalAmount = model.FinalAmount
            });

            // 7) Trả lại View với model đã bind (không mất dữ liệu)
            return View(model);
        }

        // POST: /Order/PlaceOrder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder(CheckoutVM model)
        {
            var cartItems = HttpContext.Session.GetJson<List<CartItem>>("Cart") ?? new List<CartItem>();
            var session = HttpContext.Session.GetJson<CheckoutSessionVM>("CheckoutData");

            if (!ModelState.IsValid || !cartItems.Any() || session == null)
            {
                TempData["Error"] = "Dữ liệu thanh toán không hợp lệ. Vui lòng kiểm tra lại.";
                return RedirectToAction("Checkout", new { voucherCode = model.VoucherCode });
            }

            // === 1) KIỂM TRA TỒN KHO (ĐỒNG THỜI LẤY SẢN PHẨM) ===
            var productIdsInCart = cartItems.Select(i => i.ProductId).Distinct().ToList();

            // Lấy cả ProductSizes VÀ Products để cập nhật
            var stockList = await _context.ProductSizes
                .Include(ps => ps.ProductColor)
                .Where(ps => productIdsInCart.Contains(ps.ProductColor.ProductId))
                .ToListAsync();

            // Lấy các Product chính để cập nhật SoldCount
            var productsToUpdate = await _context.Products
                .Where(p => productIdsInCart.Contains(p.Id))
                .ToListAsync();


            foreach (var item in cartItems)
            {
                var stock = stockList.FirstOrDefault(s =>
                    s.ProductColor.ProductId == item.ProductId &&
                    s.ProductColor.ColorName == item.ColorName &&
                    s.SizeName == item.SizeName);

                if (stock == null || stock.StockQuantity < item.Quantity)
                {
                    TempData["Error"] = $"Sản phẩm {item.ProductName} ({item.ColorName} - Size {item.SizeName}) chỉ còn {stock?.StockQuantity ?? 0} sản phẩm trong kho. Vui lòng cập nhật giỏ hàng.";
                    return RedirectToAction("Index", "Cart");
                }
            }
            // === KẾT THÚC KIỂM TRA TỒN KHO ===

            // 2) Tạo Order
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var fullAddress = $"{model.StreetAddress}, {model.Ward}, {model.District}, {model.City}";

            var order = new Order
            {
                UserId = userId,
                OrderDate = DateTime.UtcNow,
                TotalAmount = session.FinalAmount, // đã gồm VAT & trừ giảm giá
                ShippingAddress = fullAddress,
                PhoneNumber = model.PhoneNumber,
                ReceiverName = model.ReceiverName,
                Status = "Pending",
                OrderDetails = new List<OrderDetail>()
                // Nếu DB có cột VoucherCode, có thể lưu: VoucherCode = session.VoucherCode
            };

            // 3) Lưu Order + chi tiết, trừ kho trong transaction
            using var trx = await _context.Database.BeginTransactionAsync();
            try
            {
                _context.Orders.Add(order);
                await _context.SaveChangesAsync(); // Lưu để lấy OrderId

                foreach (var item in cartItems)
                {
                    var detail = new OrderDetail
                    {
                        OrderId = order.Id,
                        ProductId = item.ProductId,
                        ColorName = item.ColorName,
                        SizeName = item.SizeName,
                        Quantity = item.Quantity,
                        UnitPrice = item.Price
                    };
                    order.OrderDetails.Add(detail);

                    // === TRỪ KHO (CẬP NHẬT TỪ PRODUCT_SIZE) ===
                    var stockToUpdate = stockList.First(s =>
                        s.ProductColor.ProductId == item.ProductId &&
                        s.ProductColor.ColorName == item.ColorName &&
                        s.SizeName == item.SizeName);

                    stockToUpdate.StockQuantity -= item.Quantity;

                    // ▼▼▼ MỚI: CẬP NHẬT SỐ LƯỢNG ĐÃ BÁN (SOLDCOUNT) ▼▼▼
                    var productToUpdate = productsToUpdate.FirstOrDefault(p => p.Id == item.ProductId);
                    if (productToUpdate != null)
                    {
                        productToUpdate.SoldCount += item.Quantity;
                    }
                    // ▲▲▲ HẾT PHẦN CẬP NHẬT SOLDCOUNT ▲▲▲
                }

                await _context.SaveChangesAsync(); // Lưu OrderDetails, cập nhật Stock VÀ SoldCount
                await trx.CommitAsync();
            }
            catch (Exception ex)
            {
                await trx.RollbackAsync();
                TempData["Error"] = "Có lỗi khi xử lý đơn hàng. Vui lòng thử lại. " + ex.Message;
                return RedirectToAction("Checkout", new { voucherCode = model.VoucherCode });
            }

            // 4) Gửi mail xác nhận tới Email từ form (CheckoutVM.Email)
            string subject = $"Masaofashion: Xác nhận Đơn hàng #{order.Id}";
            string body = $"Chào {model.ReceiverName},<br/>" +
                                $"Đơn hàng của bạn đã được xác nhận. Tổng tiền: {order.TotalAmount:N0} đ (đã gồm VAT).";

            // Bỏ comment dòng dưới khi IEmailSender đã được cấu hình
            // await _emailSender.SendEmailAsync(model.Email, subject, body);

            // 5) Xoá Session giỏ hàng
            HttpContext.Session.Remove("Cart");
            HttpContext.Session.Remove("CheckoutData");

            TempData["Success"] = $"Đặt hàng thành công! Mã đơn hàng của bạn là #{order.Id}.";
            return RedirectToAction("Orders", "User"); // Chuyển đến trang Lịch sử đơn hàng
        }

        // ====================== Voucher logic (ĐÃ SỬA LỖI) =========================

        // Sửa: Thêm 'async Task<...>' vì logic DB là bất đồng bộ
        private async Task<(bool Success, decimal Discount, string ErrorMessage)> ApplyVoucherLogic(string code, decimal subtotal)
        {
            // === PHẦN CODE ĐÚNG (ĐÃ BỎ COMMENT) ===
            // Logic khi bạn có bảng Vouchers
            var voucher = await _context.Vouchers
                .FirstOrDefaultAsync(v => v.Code == code && v.IsActive && v.ExpirationDate >= DateTime.Today);

            if (voucher == null)
                return (false, 0m, "Mã voucher không tồn tại hoặc đã hết hạn.");

            if (subtotal < voucher.MinimumOrderAmount)
                return (false, 0m, $"Đơn hàng phải đạt tối thiểu {voucher.MinimumOrderAmount:N0} đ để áp dụng mã này.");

            // Giả định DiscountType là "Percent" hoặc "Amount" (giống như Edit.cshtml)
            decimal discount = voucher.DiscountType == "Percent"
                ? subtotal * (voucher.DiscountValue / 100m)
                : voucher.DiscountValue;

            if (discount > subtotal) discount = subtotal;
            return (true, discount, "");


            // === PHẦN CODE CỨNG (HARD-CODE) ĐÃ BỊ XÓA ===
        }
    }
}
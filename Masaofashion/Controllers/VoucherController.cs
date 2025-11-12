// Vị trí: Controllers/VoucherController.cs
// FILE NÀY ĐÃ CHÍNH XÁC. KHÔNG CẦN SỬA.

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Masaofashion.Data;
using System.Threading.Tasks;
using Masaofashion.Models; // Đảm bảo bạn đã using Model

namespace Masaofashion.Controllers
{
    // Yêu cầu quyền Admin để quản lý Voucher
    [Authorize(Roles = "Admin")]
    public class VoucherController : Controller
    {
        private readonly AppDbContext _context;

        public VoucherController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Voucher/Index
        // CẦN TỆP: /Views/Voucher/Index.cshtml (Bạn đã có)
        public async Task<IActionResult> Index()
        {
            var vouchers = await _context.Vouchers.ToListAsync();
            return View(vouchers);
        }

        // GET: /Voucher/Create
        // CẦN TỆP: /Views/Voucher/Create.cshtml (Bạn đã có)
        [HttpGet]
        public IActionResult Create()
        {
            return View(new Voucher());
        }

        // POST: /Voucher/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Voucher model)
        {
            if (ModelState.IsValid)
            {
                if (await _context.Vouchers.AnyAsync(v => v.Code == model.Code))
                {
                    ModelState.AddModelError("Code", "Mã Voucher này đã tồn tại.");
                    return View(model); // Trả về View 'Create' nếu lỗi
                }

                _context.Vouchers.Add(model);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Mã giảm giá '{model.Code}' đã được tạo thành công.";
                return RedirectToAction(nameof(Index));
            }
            return View(model); // Trả về View 'Create' nếu lỗi
        }

        // GET: /Voucher/Edit/{id}
        // *****************************************************************
        // LỖI CỦA BẠN BẮT ĐẦU TỪ ĐÂY
        // Dòng 'return View(voucher);' bên dưới yêu cầu tệp:
        // /Views/Voucher/Edit.cshtml
        // BẠN CẦN TẠO TỆP NÀY.
        // *****************************************************************
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var voucher = await _context.Vouchers.FindAsync(id);
            if (voucher == null)
            {
                return NotFound();
            }
            // Lệnh này tìm tệp /Views/Voucher/Edit.cshtml
            return View(voucher);
        }

        // POST: /Voucher/Edit/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id, Code, DiscountValue, DiscountType, ExpirationDate, MinimumOrderAmount, IsActive")] Voucher model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    if (await _context.Vouchers.AnyAsync(v => v.Code == model.Code && v.Id != model.Id))
                    {
                        ModelState.AddModelError("Code", "Mã Voucher này đã tồn tại.");
                        return View(model); // Trả về View 'Edit' nếu lỗi
                    }

                    _context.Update(model);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = $"Mã Voucher '{model.Code}' đã được cập nhật thành công.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Vouchers.Any(e => e.Id == id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            // Trả về View 'Edit' nếu lỗi
            return View(model);
        }

        // GET: /Voucher/Delete/{id}
        // *****************************************************************
        // LỖI Ở NÚT XÓA CỦA BẠN BẮT ĐẦU TỪ ĐÂY
        // Dòng 'return View(voucher);' bên dưới yêu cầu tệp:
        // /Views/Voucher/Delete.cshtml
        // BẠN CẦN TẠO TỆP NÀY.
        // *****************************************************************
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var voucher = await _context.Vouchers.FindAsync(id);
            if (voucher == null)
            {
                return NotFound();
            }
            // Lệnh này tìm tệp /Views/Voucher/Delete.cshtml
            return View(voucher);
        }

        // POST: /Voucher/Delete/{id}
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var voucher = await _context.Vouchers.FindAsync(id);
            if (voucher != null)
            {
                _context.Vouchers.Remove(voucher);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Mã Voucher '{voucher.Code}' đã được xóa.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
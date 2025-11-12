using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Masaofashion.Data;
using Masaofashion.Models;
using Microsoft.AspNetCore.Hosting;
using System.IO;
using Microsoft.AspNetCore.Mvc.Rendering;
using Masaofashion.ViewModels; // <-- THÊM USING VIEWMODELS
using Microsoft.AspNetCore.Http;  // <-- THÊM USING CHO IFormFile

namespace Masaofashion.Controllers
{
    [Authorize] // Giả sử bạn muốn bảo vệ tất cả
    public class ProductsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public ProductsController(AppDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        // GET: Products (CẬP NHẬT Include lồng cấp)
        public async Task<IActionResult> Index()
        {
            var products = await _context.Products
                .Include(p => p.ProductColors)
                    .ThenInclude(pc => pc.ProductSizes) // <-- THÊM ThenInclude
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
            return View(products);
        }

        // GET: Products/Create (CẬP NHẬT: Thêm 1 size mặc định)
        public IActionResult Create()
        {
            var model = new ProductViewModel();
            // Thêm 1 màu mặc định
            var defaultColor = new ProductColorViewModel();
            // Thêm 1 size mặc định cho màu đó
            defaultColor.Sizes.Add(new ProductSizeViewModel { SizeName = "S", StockQuantity = 0 });

            model.Colors.Add(defaultColor);

            return View(model);
        }

        // POST: Products/Create (CẬP NHẬT: Logic lồng cấp)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var product = new Product
                    {
                        Name = model.Name,
                        Sku = model.Sku, // <-- THÊM SKU
                        Price = model.Price,
                        Brand = model.Brand,
                        Description = model.Description,
                        Gender = model.Gender,
                        CreatedAt = DateTime.Now
                    };
                    _context.Products.Add(product);
                    // Không save vội, để EF tự liên kết

                    // Vòng lặp ngoài: Xử lý Màu (Color)
                    foreach (var colorModel in model.Colors)
                    {
                        if (!string.IsNullOrEmpty(colorModel.ColorName))
                        {
                            string imagePath = "";
                            if (colorModel.ImageFile != null)
                            {
                                imagePath = await SaveImageAsync(colorModel.ImageFile);
                            }

                            var productColor = new ProductColor
                            {
                                Product = product, // Liên kết với Product
                                ColorName = colorModel.ColorName,
                                ImagePath = imagePath,
                            };
                            _context.ProductColors.Add(productColor);
                            // Không save vội

                            // Vòng lặp trong: Xử lý Size và Tồn kho
                            foreach (var sizeModel in colorModel.Sizes)
                            {
                                if (!string.IsNullOrEmpty(sizeModel.SizeName))
                                {
                                    var productSize = new ProductSize
                                    {
                                        ProductColor = productColor, // Liên kết với ProductColor
                                        SizeName = sizeModel.SizeName,
                                        StockQuantity = sizeModel.StockQuantity
                                    };
                                    _context.ProductSizes.Add(productSize);
                                }
                            }
                        }
                    }

                    await _context.SaveChangesAsync(); // Lưu tất cả thay đổi 1 lần

                    TempData["Success"] = "Thêm sản phẩm thành công!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Có lỗi xảy ra: " + ex.Message);
                }
            }

            // Lỗi: Trả về model
            return View(model);
        }

        // GET: Products/Edit/5 (CẬP NHẬT: Include lồng cấp và map VM)
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var product = await _context.Products
                .Include(p => p.ProductColors)
                    .ThenInclude(pc => pc.ProductSizes) // <-- THÊM ThenInclude
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null) return NotFound();

            var model = new ProductViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Sku = product.Sku, // <-- THÊM SKU
                Price = product.Price,
                Brand = product.Brand,
                Description = product.Description,
                Gender = product.Gender,
                Colors = product.ProductColors.Select(pc => new ProductColorViewModel
                {
                    Id = pc.Id,
                    ColorName = pc.ColorName,
                    ImagePath = pc.ImagePath,
                    // Map danh sách Size con
                    Sizes = pc.ProductSizes.Select(ps => new ProductSizeViewModel
                    {
                        Id = ps.Id,
                        SizeName = ps.SizeName,
                        StockQuantity = ps.StockQuantity
                    }).ToList()
                }).ToList()
            };

            return View(model);
        }

        // POST: Products/Edit/5 (CẬP NHẬT: Logic xóa/tạo lại lồng cấp)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProductViewModel model)
        {
            if (id != model.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var product = await _context.Products
                        .Include(p => p.ProductColors)
                            .ThenInclude(pc => pc.ProductSizes) // <-- THÊM ThenInclude
                        .FirstOrDefaultAsync(p => p.Id == id);

                    if (product == null) return NotFound();

                    // --- CẬP NHẬT LOGIC XÓA/TẠO LẠI ---

                    // 1. Tìm tất cả Size cũ và xóa
                    var oldSizes = product.ProductColors.SelectMany(pc => pc.ProductSizes);
                    _context.ProductSizes.RemoveRange(oldSizes);

                    // 2. Xóa tất cả Color cũ
                    _context.ProductColors.RemoveRange(product.ProductColors);

                    // 3. Cập nhật thông tin Product
                    product.Name = model.Name;
                    product.Sku = model.Sku; // <-- THÊM SKU
                    product.Price = model.Price;
                    product.Brand = model.Brand;
                    product.Description = model.Description;
                    product.Gender = model.Gender;

                    // 4. Tạo lại Colors và Sizes (giống hệt logic Create)
                    foreach (var colorModel in model.Colors)
                    {
                        if (!string.IsNullOrEmpty(colorModel.ColorName))
                        {
                            string imagePath = colorModel.ImagePath ?? ""; // Giữ ảnh cũ nếu có
                            if (colorModel.ImageFile != null) // Nếu tải ảnh mới
                            {
                                if (!string.IsNullOrEmpty(imagePath))
                                {
                                    DeleteImage(imagePath); // Xóa ảnh cũ
                                }
                                imagePath = await SaveImageAsync(colorModel.ImageFile); // Lưu ảnh mới
                            }

                            var productColor = new ProductColor
                            {
                                ProductId = product.Id, // Liên kết với Product ID
                                ColorName = colorModel.ColorName,
                                ImagePath = imagePath
                            };
                            _context.ProductColors.Add(productColor);

                            // Vòng lặp trong: Xử lý Size
                            foreach (var sizeModel in colorModel.Sizes)
                            {
                                if (!string.IsNullOrEmpty(sizeModel.SizeName))
                                {
                                    var productSize = new ProductSize
                                    {
                                        ProductColor = productColor, // EF sẽ tự liên kết
                                        SizeName = sizeModel.SizeName,
                                        StockQuantity = sizeModel.StockQuantity
                                    };
                                    _context.ProductSizes.Add(productSize);
                                }
                            }
                        }
                    }

                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Cập nhật sản phẩm thành công!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProductExists(model.Id)) return NotFound();
                    throw;
                }
            }

            return View(model);
        }

        // GET: Products/Delete/5 (CẬP NHẬT: Include lồng cấp và map VM)
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var product = await _context.Products
                .Include(p => p.ProductColors)
                    .ThenInclude(pc => pc.ProductSizes) // <-- THÊM ThenInclude
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null) return NotFound();

            // Map sang VM để hiển thị (tương tự Edit GET)
            var model = new ProductViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Sku = product.Sku, // <-- THÊM SKU
                Price = product.Price,
                Brand = product.Brand,
                Description = product.Description,
                Gender = product.Gender,
                Colors = product.ProductColors.Select(pc => new ProductColorViewModel
                {
                    Id = pc.Id,
                    ColorName = pc.ColorName,
                    ImagePath = pc.ImagePath,
                    Sizes = pc.ProductSizes.Select(ps => new ProductSizeViewModel
                    {
                        Id = ps.Id,
                        SizeName = ps.SizeName,
                        StockQuantity = ps.StockQuantity
                    }).ToList()
                }).ToList()
            };

            return View(model);
        }

        // POST: Products/Delete/5 (Giữ nguyên, chỉ cần Include đúng)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = await _context.Products
                .Include(p => p.ProductColors) // Include này đủ để xóa ảnh
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product != null)
            {
                // Xóa tất cả ảnh liên quan
                foreach (var color in product.ProductColors)
                {
                    if (!string.IsNullOrEmpty(color.ImagePath))
                    {
                        DeleteImage(color.ImagePath);
                    }
                }
                _context.Products.Remove(product); // DB sẽ tự xóa Color và Size (Cascade Delete)
                await _context.SaveChangesAsync();
                TempData["Success"] = "Xóa sản phẩm thành công!";
            }

            return RedirectToAction(nameof(Index));
        }

        // (Các hàm helper SaveImageAsync, DeleteImage, ProductExists giữ nguyên)
        private async Task<string> SaveImageAsync(IFormFile imageFile)
        {
            string uploadsFolder = Path.Combine(_environment.WebRootPath, "images", "products");
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }
            string uniqueFileName = Guid.NewGuid().ToString() + "_" + imageFile.FileName;
            string filePath = Path.Combine(uploadsFolder, uniqueFileName);
            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await imageFile.CopyToAsync(fileStream);
            }
            return "/images/products/" + uniqueFileName;
        }

        private void DeleteImage(string imagePath)
        {
            if (!string.IsNullOrEmpty(imagePath))
            {
                string fullPath = Path.Combine(_environment.WebRootPath, imagePath.TrimStart('/'));
                if (System.IO.File.Exists(fullPath))
                {
                    System.IO.File.Delete(fullPath);
                }
            }
        }

        private bool ProductExists(int id)
        {
            return _context.Products.Any(e => e.Id == id);
        }
    }
}
using Masaofashion.Data;
using Masaofashion.Models;
using Masaofashion.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace Masaofashion.Controllers
{
    public class ShopController : Controller
    {
        private readonly AppDbContext _context;

        public ShopController(AppDbContext context)
        {
            _context = context;
        }

        // Action Index (ĐÃ CẬP NHẬT LOGIC SẮP XẾP GIÁ)
        public async Task<IActionResult> Index(string? category, string? searchQuery, string? sortBy)
        {
            ViewData["CurrentCategory"] = category;
            ViewData["SearchQuery"] = searchQuery;
            ViewData["SortBy"] = sortBy;

            var productsQuery = _context.Products.AsNoTracking()
                                        .Include(p => p.ProductColors)
                                        .Include(p => p.Reviews)
                                        .AsQueryable();

            if (!string.IsNullOrEmpty(category))
            {
                if (category == "Khuyến mãi")
                {
                    var now = DateTime.Now;
                    productsQuery = productsQuery.Where(p => p.SalePrice != null
                                                           && p.SaleStartDate.HasValue
                                                           && p.SaleEndDate.HasValue
                                                           && p.SaleStartDate <= now
                                                           && p.SaleEndDate >= now);
                }
                else
                {
                    productsQuery = productsQuery.Where(p => p.Gender == category);
                }
            }

            if (!string.IsNullOrEmpty(searchQuery))
            {
                productsQuery = productsQuery.Where(p => p.Name.Contains(searchQuery)
                                                       || p.Brand.Contains(searchQuery));
            }

            var productsWithRating = productsQuery.Select(p => new
            {
                Product = p,
                AverageRating = p.Reviews.Any() ? p.Reviews.Average(r => r.Rating) : 0,
                ReviewCount = p.Reviews.Count()
            });

            // ▼▼▼ CẬP NHẬT: THÊM LOGIC SẮP XẾP GIÁ ▼▼▼
            switch (sortBy)
            {
                case "best-selling":
                    productsWithRating = productsWithRating.OrderByDescending(p => p.Product.SoldCount);
                    break;
                case "top-rated":
                    productsWithRating = productsWithRating.OrderByDescending(p => p.AverageRating)
                                                            .ThenByDescending(p => p.ReviewCount);
                    break;
                // --- THÊM 2 CASE NÀY ---
                case "price-desc": // Giá cao nhất
                    productsWithRating = productsWithRating.OrderByDescending(p => p.Product.Price);
                    break;
                case "price-asc": // Giá thấp nhất
                    productsWithRating = productsWithRating.OrderBy(p => p.Product.Price);
                    break;
                // --- KẾT THÚC THÊM ---
                default:
                    productsWithRating = productsWithRating.OrderByDescending(p => p.Product.CreatedAt);
                    break;
            }
            // ▲▲▲ HẾT LOGIC SẮP XẾP ▲▲▲

            var finalQuery = productsWithRating.Take(50);

            var products = await finalQuery.Select(p => new Product
            {
                Id = p.Product.Id,
                Name = p.Product.Name,
                Brand = p.Product.Brand,
                Price = p.Product.Price, // Cần cho sắp xếp
                SalePrice = p.Product.SalePrice,
                SaleStartDate = p.Product.SaleStartDate,
                SaleEndDate = p.Product.SaleEndDate,
                CreatedAt = p.Product.CreatedAt,
                SoldCount = p.Product.SoldCount,
                ProductColors = p.Product.ProductColors,
                Reviews = p.Product.Reviews,
                AverageRating = p.AverageRating,
                ReviewCount = p.ReviewCount
            }).ToListAsync();


            return View(products);
        }

        // Action Details (Giữ nguyên, không thay đổi)
        public async Task<IActionResult> Details(int id)
        {
            var product = await _context.Products
                .AsNoTracking()
                .Include(p => p.ProductColors)
                    .ThenInclude(pc => pc.ProductSizes)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return NotFound("Không tìm thấy sản phẩm bạn yêu cầu.");
            }

            var reviews = await _context.Reviews
                .AsNoTracking()
                .Include(r => r.User)
                .Where(r => r.ProductId == id)
                .OrderByDescending(r => r.ReviewDate)
                .ToListAsync();

            double avgRating = 0;
            int reviewCount = 0;
            bool canUserReview = false;
            Review? currentUserReview = null;

            if (reviews.Any())
            {
                avgRating = reviews.Average(r => r.Rating);
                reviewCount = reviews.Count();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId != null)
            {
                currentUserReview = reviews.FirstOrDefault(r => r.UserId == userId);

                bool hasPurchased = await _context.Orders
                    .AnyAsync(o => o.UserId == userId
                                && o.OrderDetails.Any(d => d.ProductId == id));

                if (hasPurchased && currentUserReview == null)
                {
                    canUserReview = true;
                }
            }

            var viewModel = new ProductDetailVM
            {
                ProductId = product.Id,
                Sku = product.Sku,
                Name = product.Name,
                Brand = product.Brand,
                Description = product.Description,
                Price = product.Price,
                SalePrice = product.SalePrice,
                SaleStartDate = product.SaleStartDate,
                SaleEndDate = product.SaleEndDate,
                AvailableColors = product.ProductColors.Select(pc => new ProductColorViewModel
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
                }).ToList(),
                Quantity = 1,
                AverageRating = avgRating,
                ReviewCount = reviewCount,
                ExistingReviews = reviews,
                CanUserReview = canUserReview,
                CurrentUserReview = currentUserReview
            };

            return View(viewModel);
        }

        // Action AddReview (Giữ nguyên, không thay đổi)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddReview(int productId, int rating, string? comment)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
            {
                return Unauthorized();
            }

            bool hasPurchased = await _context.Orders
                .AnyAsync(o => o.UserId == userId
                            && o.OrderDetails.Any(d => d.ProductId == productId));

            if (!hasPurchased)
            {
                TempData["Error"] = "Bạn phải mua hàng mới được đánh giá.";
                return RedirectToAction("Details", new { id = productId });
            }

            bool hasAlreadyReviewed = await _context.Reviews
                .AnyAsync(r => r.ProductId == productId && r.UserId == userId);

            if (hasAlreadyReviewed)
            {
                TempData["Error"] = "Bạn đã đánh giá sản phẩm này rồi.";
                return RedirectToAction("Details", new { id = productId });
            }

            var review = new Review
            {
                ProductId = productId,
                UserId = userId,
                Rating = rating,
                Comment = comment,
                ReviewDate = DateTime.Now
            };

            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Gửi đánh giá thành công!";
            return RedirectToAction("Details", new { id = productId });
        }


        // Action LiveSearch (Giữ nguyên, không thay đổi)
        public async Task<IActionResult> LiveSearch(string query, string? sortBy)
        {
            if (string.IsNullOrEmpty(query) || query.Length < 3)
            {
                return Json(new List<object>());
            }

            var queryable = _context.Products
                .AsNoTracking()
                .Where(p => p.Name.Contains(query) || p.Brand.Contains(query));

            // ▼▼▼ CẬP NHẬT: Thêm logic sắp xếp giá cho LiveSearch ▼▼▼
            switch (sortBy)
            {
                case "best-selling":
                    queryable = queryable.OrderByDescending(p => p.SoldCount);
                    break;
                // --- THÊM 2 CASE NÀY ---
                case "price-desc":
                    queryable = queryable.OrderByDescending(p => p.Price);
                    break;
                case "price-asc":
                    queryable = queryable.OrderBy(p => p.Price);
                    break;
                // --- KẾT THÚC THÊM ---
                case "top-rated":
                default:
                    queryable = queryable.OrderByDescending(p => p.CreatedAt);
                    break;
            }
            // ▲▲▲ HẾT CẬP NHẬT ▲▲▲


            var results = await queryable
                .Take(5)
                .Select(p => new {
                    id = p.Id,
                    name = p.Name,
                    brand = p.Brand,
                    price = (p.SalePrice.HasValue && p.SaleEndDate > DateTime.Now)
                        ? p.SalePrice.Value.ToString("N0") + " đ"
                        : p.Price.ToString("N0") + " đ"
                })
                .ToListAsync();

            return Json(results);
        }
    }
}
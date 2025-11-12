using Masaofashion.Data; // Ensure you have this
using Masaofashion.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore; // Needed for Include, ToListAsync
using System.Diagnostics;
using System.Linq;              // Needed for Where, OrderByDescending
using System.Threading.Tasks;   // Needed for async/await

namespace Masaofashion.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context; // Inject DbContext

        // Constructor to receive the DbContext
        public HomeController(AppDbContext context)
        {
            _context = context;
        }

        // --- UPDATED INDEX ACTION for Public Shop View ---
        // Handles category filtering (including Khuyến mãi) and search
        public async Task<IActionResult> Index(string category, string searchString)
        {
            // Start query, include ProductColors to get images later
            var productsQuery = _context.Products
                                    .Include(p => p.ProductColors)
                                    .AsQueryable();

            // 1. Filter by Category (Gender or Promotion)
            if (!string.IsNullOrEmpty(category))
            {
                if (category == "Khuyến mãi")
                {
                    var now = DateTime.Now; // Get current time
                    // Filter for products that have a sale price, start date is past/now, end date is future/now
                    productsQuery = productsQuery.Where(p => p.SalePrice != null
                                                            && p.SaleStartDate.HasValue
                                                            && p.SaleEndDate.HasValue
                                                            && p.SaleStartDate <= now
                                                            && p.SaleEndDate >= now);
                }
                else // Filter by Gender (Nam, Nữ, etc.)
                {
                    productsQuery = productsQuery.Where(p => p.Gender == category);
                }
                ViewData["CurrentCategory"] = category; // Pass category back for active link styling
            }

            // 2. Filter by Search String (checks Name or Brand)
            if (!string.IsNullOrEmpty(searchString))
            {
                productsQuery = productsQuery.Where(p => p.Name.Contains(searchString)
                                                      || p.Brand.Contains(searchString));
                ViewData["CurrentSearch"] = searchString; // Pass search term back to display in input
            }

            // Order the results (e.g., newest first)
            var products = await productsQuery.OrderByDescending(p => p.CreatedAt).ToListAsync();

            // Pass the list of products to the View
            // *** IMPORTANT: Make sure your Views/Home/Index.cshtml (Public Shop View)
            // *** has `@model IEnumerable<Masaofashion.Models.Product>` at the top!
            return View(products);
        }
        // --- END OF UPDATED INDEX ACTION ---

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
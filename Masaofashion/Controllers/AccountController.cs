// Vị trí: Controllers/AccountController.cs
using Masaofashion.Data;
using Masaofashion.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace Masaofashion.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        // Vai trò mặc định
        private const string AdminRole = "Admin";
        private const string CustomerRole = "Customer";

        public AccountController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        // GET: /Account/Register
        public IActionResult Register()
        {
            return View();
        }

        // POST: /Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterVM model)
        {
            if (ModelState.IsValid)
            {
                var user = new ApplicationUser
                {
                    UserName = model.Email,
                    Email = model.Email,
                    FullName = model.FullName
                };

                var result = await _userManager.CreateAsync(user, model.Password);

                if (result.Succeeded)
                {
                    // Gán vai trò mặc định "Customer" (đảm bảo role đã tồn tại trong DB)
                    await _userManager.AddToRoleAsync(user, CustomerRole);

                    await _signInManager.SignInAsync(user, isPersistent: false);

                    // Sau khi đăng ký, chuyển tới trang cửa hàng
                    return RedirectToAction("Index", "Shop");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }
            return View(model);
        }

        // GET: /Account/Login
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // POST: /Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginVM model, string? returnUrl = null)
        {
            // URL mặc định (khách) là trang cửa hàng
            returnUrl ??= Url.Action("Index", "Shop");

            if (ModelState.IsValid)
            {
                var result = await _signInManager.PasswordSignInAsync(
                    model.Email, model.Password, model.RememberMe, lockoutOnFailure: false);

                if (result.Succeeded)
                {
                    // Lấy user để kiểm tra vai trò
                    var user = await _userManager.FindByEmailAsync(model.Email);

                    if (user != null && await _userManager.IsInRoleAsync(user, AdminRole))
                    {
                        // Admin: vào trang quản trị sản phẩm
                        return RedirectToAction("Index", "Products");
                    }

                    // Nếu returnUrl hợp lệ (local), quay lại trang trước đó
                    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    {
                        return LocalRedirect(returnUrl);
                    }

                    // Mặc định (khách): vào Shop
                    return RedirectToAction("Index", "Shop");
                }

                ModelState.AddModelError(string.Empty, "Đăng nhập thất bại. Vui lòng kiểm tra lại.");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View(model);
        }

        // POST: /Account/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            // Sau khi đăng xuất, quay lại trang cửa hàng
            return RedirectToAction("Index", "Shop");
        }

        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}

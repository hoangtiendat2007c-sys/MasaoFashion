using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Masaofashion.Data
{
    public static class SeedData
    {
        public static async Task EnsureSeedAsync(IServiceProvider services)
        {
            var roleMgr = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userMgr = services.GetRequiredService<UserManager<ApplicationUser>>();

            // *** SỬA LỖI TẠI ĐÂY ***
            // Phải là "Customer" để khớp với AccountController, không phải "User"
            var roles = new[] { "Admin", "Customer" };

            foreach (var r in roles)
            {
                if (!await roleMgr.RoleExistsAsync(r))
                {
                    await roleMgr.CreateAsync(new IdentityRole(r));
                }
            }

            // Admin theo yêu cầu
            var adminEmail = "tiendat5020@gmail.com";
            var adminPass = "tiendat5020"; // Mật khẩu này hoạt động vì bạn đã cấu hình trong Program.cs
            var admin = await userMgr.FindByEmailAsync(adminEmail);

            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true,
                    FullName = "Tiến Đạt (Admin)"
                };

                var created = await userMgr.CreateAsync(admin, adminPass);

                if (created.Succeeded)
                {
                    await userMgr.AddToRoleAsync(admin, "Admin");
                }
                else
                {
                    // Nếu thất bại (ví dụ: mật khẩu vẫn yếu), báo lỗi rõ ràng
                    var errorDetails = string.Join(", ", created.Errors.Select(e => e.Description));
                    throw new Exception($"Không thể tạo user Admin. Lỗi: {errorDetails}");
                }
            }
        }
    }
}

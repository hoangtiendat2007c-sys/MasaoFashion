using Masaofashion.Data;
using Masaofashion.Services; // <-- THÊM DÒNG NÀY để nhận diện IChatbotService
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging; // Thêm dòng này để dùng ILogger

var builder = WebApplication.CreateBuilder(args);

// === KHU VỰC ĐĂNG KÝ DỊCH VỤ (builder.Services) ===

// DbContext
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
);

// Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // Cài đặt mật khẩu của bạn (cho phép "tiendat5020" hoạt động)
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 6;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireNonAlphanumeric = false;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// Thêm dịch vụ MVC vào container.
builder.Services.AddControllersWithViews();

builder.Services.ConfigureApplicationCookie(opt =>
{
    opt.LoginPath = "/Account/Login";
    opt.AccessDeniedPath = "/Account/AccessDenied";
});


// === SESSION (Giỏ hàng) ===
builder.Services.AddDistributedMemoryCache(); // Cần cho Session
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
builder.Services.AddHttpContextAccessor(); // Tiện đọc Session ngoài Controller

// Email service
builder.Services.AddTransient<Masaofashion.Services.IEmailSender, Masaofashion.Services.EmailSender>();

// ▼▼▼ BẮT ĐẦU KHỐI CODE THÊM MỚI ▼▼▼

// Đăng ký HttpClient
builder.Services.AddHttpClient();

// Đăng ký Chatbot Service
builder.Services.AddScoped<IChatbotService, GeminiChatbotService>();

// QUAN TRỌNG: Thêm CORS để API/Webhook có thể được gọi từ bên ngoài
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        builder =>
        {
            builder.AllowAnyOrigin()
                   .AllowAnyMethod()
                   .AllowAnyHeader();
        });
});
// ▲▲▲ KẾT THÚC KHỐI CODE THÊM MỚI ▲▲▲


// === KẾT THÚC KHU VỰC ĐĂNG KÝ DỊCH VỤ ===

var app = builder.Build(); // Việc đăng ký service phải xong trước dòng này!

// === KHU VỰC CẤU HÌNH MIDDLEWARE (app.Use...) ===
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// ▼▼▼ THÊM DÒNG NÀY ▼▼▼
app.UseCors("AllowAll"); // Cho phép gọi API/Webhook

// Session phải bật trước khi map routes
app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

// === ROUTING ===
// Areas
app.MapControllerRoute(
    name: "MyArea",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

// Default
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Shop}/{action=Index}/{id?}");

// === SEED DATA (Đã thêm try-catch để log lỗi) ===
// Khối code này phải nằm SAU app.Build() và TRƯỚC app.Run()
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        // Gọi phương thức để tạo Roles và Admin
        await SeedData.EnsureSeedAsync(services);
    }
    catch (Exception ex)
     {
        // Ghi log lỗi nếu seeding thất bại
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Một lỗi đã xảy ra khi seeding Identity database.");
    }
    }

    app.Run();
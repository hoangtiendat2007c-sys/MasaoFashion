// File: Services/GeminiChatbotService.cs
using System;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Masaofashion.Data;

namespace Masaofashion.Services
{
    public class GeminiChatbotService : IChatbotService
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private readonly string _model;

        private const string BaseUrl = "https://generativelanguage.googleapis.com/v1beta";

        public GeminiChatbotService(
            AppDbContext context,
            IConfiguration configuration,
            IHttpClientFactory httpClientFactory)
        {
            _context = context;
            _configuration = configuration;
            _httpClient = httpClientFactory.CreateClient();

            _apiKey = _configuration["Gemini:ApiKey"] ?? string.Empty;
            _model = _configuration["Gemini:Model"] ?? "gemini-1.5-flash-latest";
        }

        public async Task<string> GetResponseAsync(string userMessage, string userId)
        {
            if (string.IsNullOrWhiteSpace(userMessage))
                return "⚠️ Câu hỏi không được để trống.";

            try
            {
                var contextData = await GetDatabaseContextAsync(userMessage);
                var prompt = BuildPrompt(userMessage, contextData, userId);
                var aiResponse = await CallGeminiApiAsync(prompt);
                return aiResponse;
            }
            catch (Exception ex)
            {
                return $"⚠️ Xin lỗi, tôi gặp lỗi khi xử lý câu hỏi của bạn: {ex.Message}";
            }
        }

        private async Task<string> GetDatabaseContextAsync(string userMessage)
        {
            var contextBuilder = new StringBuilder();
            var lowerMessage = userMessage.ToLowerInvariant();

            try
            {
                // --- Kiểm tra từ khóa kích hoạt "Bán chạy" ---
                if (CheckKeywords(lowerMessage, "bán chạy", "phổ biến", "hot", "top", "trending", "nhiều người mua", "best seller"))
                {
                    var topProducts = await _context.Products
                        .OrderByDescending(p => p.SoldCount)
                        .Take(5)
                        .Select(p => new { p.Id, p.Name, p.Price, p.SoldCount, p.Brand })
                        .ToListAsync();

                    if (topProducts.Any())
                    {
                        contextBuilder.AppendLine("🔥 SẢN PHẨM BÁN CHẠY NHẤT:");
                        foreach (var product in topProducts)
                        {
                            // ▼▼▼ ĐÃ SỬA: Detail -> Details ▼▼▼
                            contextBuilder.AppendLine($"- [{product.Name}](/Shop/Details/{product.Id}): {product.Price:N0}đ • Đã bán {product.SoldCount} • Thương hiệu: {product.Brand}");
                        }
                    }
                }

                // --- Kiểm tra từ khóa kích hoạt "Giá/Sale" ---
                if (CheckKeywords(lowerMessage, "giá", "rẻ", "khuyến mãi", "sale", "giảm giá", "ưu đãi", "bao nhiêu tiền"))
                {
                    var promoProducts = await _context.Products
                        .Where(p => p.SalePrice != null || p.Price < 200_000)
                        .OrderBy(p => p.SalePrice ?? p.Price)
                        .Take(5)
                        .Select(p => new { p.Id, p.Name, p.Price, p.SalePrice })
                        .ToListAsync();

                    if (promoProducts.Any())
                    {
                        contextBuilder.AppendLine("\n💰 SẢN PHẨM GIÁ TỐT / KHUYẾN MÃI:");
                        foreach (var product in promoProducts)
                        {
                            var displayPrice = product.SalePrice ?? product.Price;
                            // ▼▼▼ ĐÃ SỬA: Detail -> Details ▼▼▼
                            contextBuilder.AppendLine($"- [{product.Name}](/Shop/Details/{product.Id}): chỉ {displayPrice:N0}đ");
                        }
                    }
                }

                // --- Kiểm tra từ khóa kích hoạt "Nam" ---
                if (CheckKeywords(lowerMessage, "nam", "con trai", "phái mạnh"))
                {
                    var maleProducts = await _context.Products
                        .Where(p => p.Gender == "Nam")
                        .OrderByDescending(p => p.SoldCount)
                        .Take(5)
                        .Select(p => new { p.Id, p.Name, p.Price, p.SoldCount })
                        .ToListAsync();

                    if (maleProducts.Any())
                    {
                        contextBuilder.AppendLine("\n👔 SẢN PHẨM DÀNH CHO NAM:");
                        foreach (var product in maleProducts)
                            // ▼▼▼ ĐÃ SỬA: Detail -> Details ▼▼▼
                            contextBuilder.AppendLine($"- [{product.Name}](/Shop/Details/{product.Id}): {product.Price:N0}đ (đã bán: {product.SoldCount})");
                    }
                }

                // --- Kiểm tra từ khóa kích hoạt "Nữ" ---
                if (CheckKeywords(lowerMessage, "nữ", "con gái", "phái đẹp", "váy", "đầm"))
                {
                    var femaleProducts = await _context.Products
                        .Where(p => p.Gender == "Nữ")
                        .OrderByDescending(p => p.SoldCount)
                        .Take(5)
                        .Select(p => new { p.Id, p.Name, p.Price, p.SoldCount })
                        .ToListAsync();

                    if (femaleProducts.Any())
                    {
                        contextBuilder.AppendLine("\n👗 SẢN PHẨM DÀNH CHO NỮ:");
                        foreach (var product in femaleProducts)
                            // ▼▼▼ ĐÃ SỬA: Detail -> Details ▼▼▼
                            contextBuilder.AppendLine($"- [{product.Name}](/Shop/Details/{product.Id}): {product.Price:N0}đ (đã bán: {product.SoldCount})");
                    }
                }

                // (Các khối code "voucher", "order" khác giữ nguyên...)
                if (CheckKeywords(lowerMessage, "đơn hàng", "order", "tình trạng"))
                {
                    var orderStats = await _context.Orders
                        .GroupBy(o => o.Status)
                        .Select(g => new { Status = g.Key, Count = g.Count() })
                        .ToListAsync();

                    if (orderStats.Any())
                    {
                        contextBuilder.AppendLine("\n📊 THỐNG KÊ ĐƠN HÀNG:");
                        foreach (var stat in orderStats)
                            contextBuilder.AppendLine($"- {stat.Status}: {stat.Count} đơn");
                    }
                }

                if (CheckKeywords(lowerMessage, "voucher", "mã giảm giá", "coupon"))
                {
                    var activeVouchers = await _context.Vouchers
                        .Where(v => v.IsActive && v.ExpirationDate >= DateTime.Now)
                        .Select(v => new { v.Code, v.DiscountValue, v.DiscountType, v.MinimumOrderAmount, v.ExpirationDate })
                        .ToListAsync();

                    if (activeVouchers.Any())
                    {
                        contextBuilder.AppendLine("\n🎟️ VOUCHER ĐANG HOẠT ĐỘNG:");
                        foreach (var voucher in activeVouchers)
                        {
                            string discountDisplay = voucher.DiscountType == "Percent"
                                ? $"{voucher.DiscountValue}%"
                                : $"{voucher.DiscountValue:N0}đ";

                            contextBuilder.AppendLine($"- Mã {voucher.Code}: Giảm {discountDisplay} • Đơn tối thiểu {voucher.MinimumOrderAmount:N0}đ • Hết hạn {voucher.ExpirationDate:dd/MM/yyyy}");
                        }
                    }
                }
            }
            catch (Exception dbEx)
            {
                contextBuilder.AppendLine("\n⚠️ Lỗi khi truy vấn dữ liệu: " + dbEx.Message);
            }

            // --- Khối Mặc định (nếu không khớp từ khóa nào) ---
            if (contextBuilder.Length == 0)
            {
                var newProducts = await _context.Products
                    .OrderByDescending(p => p.CreatedAt)
                    .Take(3)
                    .Select(p => new { p.Id, p.Name, p.Price, p.Brand })
                    .ToListAsync();

                if (newProducts.Any())
                {
                    contextBuilder.AppendLine("🌟 MỘT SỐ SẢN PHẨM MỚI TẠI SHOP:");
                    foreach (var product in newProducts)
                    {
                        // ▼▼▼ ĐÃ SỬA: Detail -> Details ▼▼▼
                        contextBuilder.AppendLine($"- [{product.Name}](/Shop/Details/{product.Id}): Giá {product.Price:N0}đ (Thương hiệu: {product.Brand})");
                    }
                }
                var totalProducts = await _context.Products.CountAsync();
                contextBuilder.AppendLine($"\n(Shop hiện có tổng cộng {totalProducts} sản phẩm để bạn khám phá!)");
            }

            return contextBuilder.ToString();
        }

        private string BuildPrompt(string userMessage, string contextData, string userId)
        {
            // (Giữ nguyên prompt)
            return $@"Bạn là trợ lý AI của Masaofashion.
Nhiệm vụ của bạn là hỗ trợ khách hàng và bán được hàng.

---
KIẾN THỨC CHUNG CỦA SHOP (Dùng khi Dữ liệu DB bên dưới không có thông tin):
* Các loại sản phẩm: Bạn hiểu biết về mọi loại mặt hàng thời trang shop bán: áo (sơ mi, thun, polo, khoác, hoodie), quần (jean, kaki, short, quần âu), váy (váy ngắn, đầm dự tiệc), phụ kiện (nón, tất, thắt lưng)...
* Chính sách đổi trả: Shop hỗ trợ đổi trả MIỄN PHÍ trong vòng 7 ngày nếu sản phẩm còn nguyên tem mác và chưa qua sử dụng.
* Chính sách vận chuyển: Shop đồng giá ship 25.000đ nội thành và 35.000đ ngoại thành. MIỄN SHIP cho đơn hàng từ 500.000đ.
* Giờ làm việc: Hỗ trợ trực tuyến từ 8:00 - 22:00 hàng ngày.
---

Dữ liệu từ DB (đã tiền xử lý theo câu hỏi của khách):
{contextData}

---
Người dùng: {userId}
Câu hỏi: {userMessage}

---
YÊU CẦU TRẢ LỜI:
1.  **Ưu tiên Dữ liệu từ DB** để trả lời. Nếu Dữ liệu DB trống hoặc không liên quan, hãy dùng **Kiến thức chung của Shop**.
2.  Giọng điệu: Thân thiện, nhiệt tình, chuyên nghiệp (dùng emoji phù hợp).
3.  Nếu có link sản phẩm trong Dữ liệu DB (dạng [Tên](link)), hãy hiển thị chúng rõ ràng để người dùng biết mà nhấp vào.
4.  Luôn kết thúc bằng một câu hỏi mở hoặc gợi ý hành động.
5.  **QUAN TRỌNG:** Luôn trả lời bằng Tiếng Việt.
";
        }

        private async Task<string> CallGeminiApiAsync(string prompt)
        {
            // (Giữ nguyên hàm gọi API)
            if (string.IsNullOrWhiteSpace(_apiKey))
                return "⚠️ Hệ thống AI chưa được cấu hình (thiếu Gemini:ApiKey).";

            var url = $"{BaseUrl}/models/{_model}:generateContent?key={_apiKey}";

            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        role = "user",
                        parts = new[] { new { text = prompt } }
                    }
                },
                generationConfig = new
                {
                    temperature = 0.7,
                    topK = 40,
                    topP = 0.95,
                    maxOutputTokens = 1024
                }
            };

            var json = JsonSerializer.Serialize(requestBody);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            try
            {
                var resp = await _httpClient.PostAsync(url, content);
                var body = await resp.Content.ReadAsStringAsync();

                if (!resp.IsSuccessStatusCode)
                {
                    return $"⚠️ Không thể kết nối với AI. Lỗi: {(int)resp.StatusCode} {resp.StatusCode}. Chi tiết: {body}";
                }

                using var doc = JsonDocument.Parse(body);

                if (doc.RootElement.TryGetProperty("promptFeedback", out var feedback)
                    && feedback.TryGetProperty("blockReason", out var blockReason)
                    && blockReason.ValueKind == JsonValueKind.String)
                {
                    return $"⚠️ AI đã từ chối trả lời. Lý do: {blockReason.GetString()}";
                }

                if (!doc.RootElement.TryGetProperty("candidates", out var candidates)
                    || candidates.ValueKind != JsonValueKind.Array // Đã sửa
                    || candidates.GetArrayLength() == 0)
                {
                    return "⚠️ AI không thể tạo câu trả lời. Vui lòng thử lại.";
                }

                var first = candidates[0];
                if (!first.TryGetProperty("content", out var contentNode))
                    return "⚠️ Phản hồi AI không hợp lệ (thiếu content).";
                if (!contentNode.TryGetProperty("parts", out var partsNode) || partsNode.GetArrayLength() == 0)
                    return "⚠️ Phản hồi AI không hợp lệ (thiếu parts).";

                var text = partsNode[0].GetProperty("text").GetString();
                return string.IsNullOrWhiteSpace(text) ? "⚠️ AI trả về nội dung trống." : text;
            }
            catch (HttpRequestException ex)
            {
                return $"⚠️ Lỗi kết nối: {ex.Message}";
            }
            catch (JsonException ex)
            {
                return $"⚠️ Lỗi xử lý dữ liệu: {ex.Message}";
            }
            catch (Exception ex)
            {
                return $"⚠️ Lỗi không xác định: {ex.Message}";
            }
        }

        private bool CheckKeywords(string message, params string[] keywords)
        {
            // (Giữ nguyên)
            return keywords.Any(k => message.Contains(k, StringComparison.InvariantCultureIgnoreCase));
        }

        public async Task<string> ListAvailableModelsAsync()
        {
            // (Giữ nguyên)
            if (string.IsNullOrWhiteSpace(_apiKey))
                return "Thiếu Gemini:ApiKey.";

            var url = $"{BaseUrl}/models?key={_apiKey}";
            try
            {
                var resp = await _httpClient.GetAsync(url);
                var body = await resp.Content.ReadAsStringAsync();
                return resp.IsSuccessStatusCode ? body : $"HTTP {(int)resp.StatusCode}: {body}";
            }
            catch (Exception ex)
            {
                return $"Lỗi khi gọi ListModels: {ex.Message}";
            }
        }
    }
}
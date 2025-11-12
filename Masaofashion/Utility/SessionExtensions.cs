// Vị trí: Utility/SessionExtensions.cs
using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace Masaofashion.Utility
{
    /// <summary>
    /// Tiện ích mở rộng cho ISession: lưu/đọc đối tượng dưới dạng JSON.
    /// </summary>
    public static class SessionExtensions
    {
        /// <summary>
        /// Lưu một đối tượng bất kỳ vào Session dưới dạng JSON.
        /// </summary>
        public static void SetJson(this ISession session, string key, object value)
        {
            session.SetString(key, JsonSerializer.Serialize(value));
        }

        /// <summary>
        /// Lấy đối tượng từ Session và deserialize về kiểu T.
        /// Trả về default(T) nếu không có dữ liệu.
        /// </summary>
        public static T? GetJson<T>(this ISession session, string key)
        {
            var data = session.GetString(key);
            return data == null ? default : JsonSerializer.Deserialize<T>(data);
        }
    }
}

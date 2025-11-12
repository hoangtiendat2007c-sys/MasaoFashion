// Vị trí: Utility/PaginatedList.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

// Đảm bảo namespace này khớp với vị trí thư mục của bạn
namespace Masaofashion.Utility
{
    public class PaginatedList<T> : List<T>
    {
        public int PageIndex { get; private set; } // Trang hiện tại
        public int TotalPages { get; private set; } // Tổng số trang

        // Constructor để tạo đối tượng PaginatedList
        public PaginatedList(List<T> items, int count, int pageIndex, int pageSize)
        {
            PageIndex = pageIndex;
            TotalPages = (int)Math.Ceiling(count / (double)pageSize); // Tính tổng số trang

            this.AddRange(items); // Thêm các mục của trang hiện tại vào danh sách
        }

        // Thuộc tính kiểm tra xem có trang trước không
        public bool HasPreviousPage => PageIndex > 1;

        // Thuộc tính kiểm tra xem có trang sau không
        public bool HasNextPage => PageIndex < TotalPages;

        // Phương thức tĩnh tiện lợi để tạo PaginatedList từ IQueryable (dùng trong Controller)
        public static async Task<PaginatedList<T>> CreateAsync(IQueryable<T> source, int pageIndex, int pageSize)
        {
            var count = await source.CountAsync(); // Đếm tổng số mục
            // Lấy các mục cho trang hiện tại bằng Skip và Take
            var items = await source.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToListAsync();
            // Tạo và trả về đối tượng PaginatedList
            return new PaginatedList<T>(items, count, pageIndex, pageSize);
        }
    }
}
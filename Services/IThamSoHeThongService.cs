using System; // [QUAN TRỌNG] Thêm dòng này để dùng DateTime
using System.Collections.Generic;
using System.Threading.Tasks;
using BangLuong.ViewModels;
using static BangLuong.ViewModels.ThamSoHeThongViewModels;

namespace BangLuong.Services
{
    public interface IThamSoHeThongService
    {
        // 1. Lấy danh sách phân trang (Giữ nguyên)
        Task<PaginatedList<ThamSoHeThongViewModel>> GetAllFilter(string sortOrder, string currentFilter, string searchString, int? pageNumber, int pageSize);

        // 2. Lấy tất cả (Giữ nguyên)
        Task<IEnumerable<ThamSoHeThongViewModel>> GetAllAsync();

        // 3. [SỬA] GetById cần thêm ngày áp dụng để xác định chính xác bản ghi
        Task<ThamSoHeThongViewModel?> GetByIdAsync(string id, DateTime ngayApDung);

        // 3.5 [MỚI] Lấy bản ghi mới nhất theo Mã (dùng cho API/View khi không biết ngày)
        Task<ThamSoHeThongViewModel?> GetLatestByIdAsync(string id);

        // 4. [MỚI] Hàm kiểm tra xem cặp (Mã + Ngày) đã tồn tại chưa (Dùng cho Create)
        Task<bool> CheckExistsAsync(string id, DateTime ngayApDung);

        // 5. Create (Giữ nguyên, vì thông tin nằm trong request object)
        Task<bool> CreateAsync(ThamSoHeThongRequest request);

        // 6. [SỬA] Update cần khóa chính cũ (Mã + Ngày cũ) để tìm bản ghi cần sửa
        Task<bool> UpdateAsync(string id, DateTime ngayApDung, ThamSoHeThongViewModel request);

        // 7. [SỬA] Delete cần cả Mã và Ngày để xóa đúng dòng
        Task<bool> DeleteAsync(string id, DateTime ngayApDung);
    }
}
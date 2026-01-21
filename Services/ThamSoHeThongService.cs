using AutoMapper;
using BangLuong.Data;
using Microsoft.EntityFrameworkCore;
using System; // Thêm thư viện System cho DateTime
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static BangLuong.ViewModels.ThamSoHeThongViewModels;

namespace BangLuong.Services
{
    public class ThamSoHeThongService : IThamSoHeThongService
    {
        private readonly BangLuongDbContext _context;
        private readonly IMapper _mapper;

        public ThamSoHeThongService(BangLuongDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public async Task<PaginatedList<ThamSoHeThongViewModel>> GetAllFilter(
            string sortOrder,
            string currentFilter,
            string searchString,
            int? pageNumber,
            int pageSize)
        {
            if (searchString != null)
                pageNumber = 1;
            else
                searchString = currentFilter;

            var query = from ts in _context.ThamSoHeThong
                        select ts;

            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(ts =>
                    ts.MaTS.Contains(searchString) ||
                    ts.TenThamSo.Contains(searchString) ||
                    ts.GiaTri.Contains(searchString)
                );
            }

            query = sortOrder switch
            {
                "date_desc" => query.OrderByDescending(ts => ts.NgayApDung),
                "date" => query.OrderBy(ts => ts.NgayApDung),
                _ => query.OrderBy(ts => ts.MaTS).ThenByDescending(ts => ts.NgayApDung) // Sắp xếp theo Mã rồi đến Ngày mới nhất
            };

            var list = await query.ToListAsync();
            var viewModels = _mapper.Map<IEnumerable<ThamSoHeThongViewModel>>(list);

            return PaginatedList<ThamSoHeThongViewModel>.Create(viewModels, pageNumber ?? 1, pageSize);
        }

        public async Task<IEnumerable<ThamSoHeThongViewModel>> GetAllAsync()
        {
            var list = await _context.ThamSoHeThong.ToListAsync();
            return _mapper.Map<IEnumerable<ThamSoHeThongViewModel>>(list);
        }

        // [MỚI] Hàm kiểm tra trùng lặp logic Cặp khóa chính (MaTS + NgayApDung)
        public async Task<bool> CheckExistsAsync(string maTS, DateTime ngayApDung)
        {
            return await _context.ThamSoHeThong
                .AnyAsync(x => x.MaTS == maTS && x.NgayApDung == ngayApDung);
        }

        // [SỬA] GetById cần nhận thêm ngày áp dụng (composite key) - Implements interface requirement
        public async Task<ThamSoHeThongViewModel?> GetByIdAsync(string id, DateTime ngayApDung)
        {
            var entity = await _context.ThamSoHeThong.FindAsync(id, ngayApDung);
            return entity == null ? null : _mapper.Map<ThamSoHeThongViewModel>(entity);
        }

        // Hàm cũ để lấy bản ghi mới nhất theo Mã (không có trong interface)
        public async Task<ThamSoHeThongViewModel?> GetLatestByIdAsync(string id)
        {
            var entity = await _context.ThamSoHeThong
                .Where(x => x.MaTS == id)
                .OrderByDescending(x => x.NgayApDung)
                .FirstOrDefaultAsync();
                
            return entity == null ? null : _mapper.Map<ThamSoHeThongViewModel>(entity);
        }

        public async Task<bool> CreateAsync(ThamSoHeThongRequest request)
        {
            var entity = _mapper.Map<ThamSoHeThong>(request);
            _context.ThamSoHeThong.Add(entity);
            await _context.SaveChangesAsync();
            return true;
        }

        // [SỬA] Update cần nhận composite key
        public async Task<bool> UpdateAsync(string maTS, DateTime ngayApDung, ThamSoHeThongViewModel request)
        {
            if (maTS != request.MaTS) return false;

            var entity = await _context.ThamSoHeThong.FindAsync(maTS, ngayApDung);
            if (entity == null) return false;

            _mapper.Map(request, entity);
            _context.ThamSoHeThong.Update(entity);
            await _context.SaveChangesAsync();
            return true;
        }

        // [SỬA] Delete cần nhận composite key
        public async Task<bool> DeleteAsync(string maTS, DateTime ngayApDung)
        {
            var entity = await _context.ThamSoHeThong.FindAsync(maTS, ngayApDung);
            if (entity == null) return false;

            _context.ThamSoHeThong.Remove(entity);
            await _context.SaveChangesAsync();
            return true;
        }
        
        // Overload Delete cũ để giữ code biên dịch được (nhưng nên chuyển sang dùng bản mới)
        public async Task<bool> DeleteAsync(string id)
        {
             // Logic này rủi ro vì không biết xóa dòng nào nếu có nhiều dòng trùng ID
             // Tạm thời xóa dòng mới nhất
             var entity = await _context.ThamSoHeThong
                .Where(x => x.MaTS == id)
                .OrderByDescending(x => x.NgayApDung)
                .FirstOrDefaultAsync();

            if (entity == null) return false;

            _context.ThamSoHeThong.Remove(entity);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
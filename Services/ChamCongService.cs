using AutoMapper;
using BangLuong.Data;
using BangLuong.Data.Entities;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static BangLuong.ViewModels.ChamCongViewModels;

namespace BangLuong.Services
{
    public class ChamCongService : IChamCongService
    {
        private readonly BangLuongDbContext _context;
        private readonly IMapper _mapper;

        public ChamCongService(BangLuongDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        // ✅ SỬA LẠI LOGIC PHÂN TRANG ĐÚNG
        public async Task<PaginatedList<ChamCongViewModel>> GetAllFilter(
            string sortOrder,
            string currentFilter,
            string searchString,
            int? pageNumber,
            int pageSize)
        {
            // ✅ BỎ LOGIC NÀY ĐI - Controller đã xử lý rồi
            // Chỉ cần dùng searchString được truyền vào
            
            var query = _context.ChamCong
                .Include(cc => cc.NhanVien) // ✅ Include để hiển thị thông tin nhân viên
                .AsQueryable();

            // ✅ Filter theo searchString
            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(cc =>
                    cc.MaNV.Contains(searchString) ||
                    cc.MaCC.ToString().Contains(searchString)
                );
            }

            // ✅ Sorting
            query = sortOrder switch
            {
                "date_desc" => query.OrderByDescending(cc => cc.NgayChamCong),
                "date" => query.OrderBy(cc => cc.NgayChamCong),
                "overtime_desc" => query.OrderByDescending(cc => cc.SoGioTangCa),
                "overtime" => query.OrderBy(cc => cc.SoGioTangCa),
                _ => query.OrderByDescending(cc => cc.NgayChamCong) // Mặc định: mới nhất lên đầu
            };

            // Pagination: perform server-side paging on entities, then map to viewmodels in-memory
            int pageIndex = pageNumber ?? 1;
            var count = await query.CountAsync();
            var entities = await query.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToListAsync();

            var items = entities.Select(cc => new ChamCongViewModel
            {
                MaCC = cc.MaCC,
                MaNV = cc.MaNV,
                NgayChamCong = cc.NgayChamCong,
                GioVao = cc.GioVao,
                GioRa = cc.GioRa,
                SoGioTangCa = CalculateOvertime(cc.GioRa),
                HoTen = cc.NhanVien != null ? cc.NhanVien.HoTen : cc.MaNV
            }).ToList();

            return new PaginatedList<ChamCongViewModel>(items, count, pageIndex, pageSize);
        }

        public async Task<IEnumerable<ChamCongViewModel>> GetAll()
        {
            var list = await _context.ChamCong.Include(c => c.NhanVien).ToListAsync();
            var vmList = _mapper.Map<IEnumerable<ChamCongViewModel>>(list).ToList();
            var nameMap = list.ToDictionary(x => x.MaCC, x => x.NhanVien != null ? x.NhanVien.HoTen : x.MaNV);
            foreach (var vm in vmList)
            {
                if (nameMap.TryGetValue(vm.MaCC, out var name)) vm.HoTen = name;
            }
            return vmList;
        }

        public async Task<ChamCongViewModel?> GetById(int id)
        {
            var chamCong = await _context.ChamCong
                .Include(c => c.NhanVien)
                .FirstOrDefaultAsync(c => c.MaCC == id);
            var vm = _mapper.Map<ChamCongViewModel>(chamCong);
            if (vm != null && chamCong != null)
            {
                vm.HoTen = chamCong.NhanVien != null ? chamCong.NhanVien.HoTen : chamCong.MaNV;
            }
            return vm;
        }

        public async Task<int> Create(ChamCongRequest request)
        {
            // Tự động tính giờ tăng ca theo quy tắc trước khi lưu
            request.SoGioTangCa = CalculateOvertime(request.GioRa);
            var chamCong = _mapper.Map<ChamCong>(request);
            _context.ChamCong.Add(chamCong);
            return await _context.SaveChangesAsync();
        }

        public async Task<int> Update(ChamCongViewModel request)
        {
            if (!ChamCongExists(request.MaCC))
            {
                throw new KeyNotFoundException("Bản ghi chấm công không tồn tại");
            }

            // Tự động tính giờ tăng ca theo quy tắc trước khi cập nhật
            request.SoGioTangCa = CalculateOvertime(request.GioRa);
            _context.ChamCong.Update(_mapper.Map<ChamCong>(request));
            return await _context.SaveChangesAsync();
        }

        public async Task<int> Delete(int id)
        {
            var chamCong = await _context.ChamCong.FindAsync(id);
            if (chamCong != null)
            {
                _context.ChamCong.Remove(chamCong);
            }
            return await _context.SaveChangesAsync();
        }

        private bool ChamCongExists(int id)
        {
            return _context.ChamCong.Any(e => e.MaCC == id);
        }

        // Tính giờ tăng ca theo quy tắc:
        // - Mốc chuẩn: 17:00
        // - Nếu làm thêm < 60 phút (tức về <= 18:00) => không tính
        // - Làm tròn xuống theo block 30 phút (0.5 giờ)
        private decimal CalculateOvertime(TimeSpan? gioRa)
        {
            if (!gioRa.HasValue) return 0m;
            var baseline = TimeSpan.FromHours(17);
            if (gioRa.Value <= baseline) return 0m;
            var otMinutes = (gioRa.Value - baseline).TotalMinutes;
            if (otMinutes < 60) return 0m;
            var blocks = Math.Floor(otMinutes / 30.0);
            var hours = (decimal)blocks * 0.5m;
            return hours;
        }
    }
}
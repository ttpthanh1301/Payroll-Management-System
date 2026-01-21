using BangLuong.Data;
using BangLuong.ViewModels;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BangLuong.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly BangLuongDbContext _context;

        public DashboardService(BangLuongDbContext context)
        {
            _context = context;
        }

        public async Task<DashboardViewModel> GetDashboardDataAsync(string? maPB = null, int? kyLuongNam = null, int? kyLuongThang = null)
        {
            var model = new DashboardViewModel();

            // --- A. NHÓM CHỈ SỐ TỔNG QUAN ---
            // Build base query for BangTinhLuong optionally filtered by department, year or month
            var baseBangTinhLuong = _context.BangTinhLuong.AsQueryable();
            if (!string.IsNullOrEmpty(maPB))
            {
                baseBangTinhLuong = baseBangTinhLuong
                    .Join(_context.NhanVien, bl => bl.MaNV, nv => nv.MaNV, (bl, nv) => new { bl, nv })
                    .Where(t => t.nv.MaPB == maPB)
                    .Select(t => t.bl);
            }
            if (kyLuongNam.HasValue)
            {
                baseBangTinhLuong = baseBangTinhLuong.Where(x => x.KyLuongNam == kyLuongNam.Value);
            }
            if (kyLuongThang.HasValue)
            {
                baseBangTinhLuong = baseBangTinhLuong.Where(x => x.KyLuongThang == kyLuongThang.Value);
            }

            model.TongChiPhiLuong = (double)await baseBangTinhLuong
                .SumAsync(x => (x.LuongCoBan) + (x.TongPhuCap ?? 0) + (x.TongKhenThuong ?? 0) + (x.LuongTangCa ?? 0));


            // Apply same filters to "Lương Thực Lãnh" (ThucLanh is decimal in the model)
            model.TongLuongThucLanh = await baseBangTinhLuong
                .SumAsync(x => x.ThucLanh);

            // Headcount: if any filter is specified, count distinct employees in the filtered payroll
            if (!string.IsNullOrEmpty(maPB) || kyLuongNam.HasValue || kyLuongThang.HasValue)
            {
                model.TongNhanSu = await baseBangTinhLuong
                    .Select(x => x.MaNV)
                    .Distinct()
                    .CountAsync();
            }
            else
            {
                model.TongNhanSu = await _context.NhanVien
                    .CountAsync(x => x.TrangThai == "Đang làm việc");
            }

            // Overtime hours: filter by department/year/month
            var tongHopQueryForSum = _context.TongHopCong.Join(_context.NhanVien, th => th.MaNV, nv => nv.MaNV, (th, nv) => new { th, nv });
            if (!string.IsNullOrEmpty(maPB)) tongHopQueryForSum = tongHopQueryForSum.Where(t => t.nv.MaPB == maPB);
            if (kyLuongNam.HasValue) tongHopQueryForSum = tongHopQueryForSum.Where(t => t.th.KyLuongNam == kyLuongNam.Value);
            if (kyLuongThang.HasValue) tongHopQueryForSum = tongHopQueryForSum.Where(t => t.th.KyLuongThang == kyLuongThang.Value);

            model.TongGioTangCa = (double)await tongHopQueryForSum
                .SumAsync(t =>
                    (t.th.SoGioTangCaNgayThuong ?? 0) +
                    (t.th.SoGioTangCaCuoiTuan ?? 0) +
                    (t.th.SoGioTangCaNgayLe ?? 0));

            // Khen thưởng: filter by department and by khen thuong date (year/month)
            var khenQuery = _context.ChiTietKhenThuong.Join(_context.NhanVien, ct => ct.MaNV, nv => nv.MaNV, (ct, nv) => new { ct, nv });
            if (!string.IsNullOrEmpty(maPB)) khenQuery = khenQuery.Where(t => t.nv.MaPB == maPB);
            if (kyLuongNam.HasValue) khenQuery = khenQuery.Where(t => t.ct.NgayKhenThuong.Year == kyLuongNam.Value);
            if (kyLuongThang.HasValue) khenQuery = khenQuery.Where(t => t.ct.NgayKhenThuong.Month == kyLuongThang.Value);
            model.SoLuongKhenThuong = await khenQuery.CountAsync();

            // Kỷ luật: filter similarly
            var klQuery = _context.ChiTietKyLuat.Join(_context.NhanVien, ct => ct.MaNV, nv => nv.MaNV, (ct, nv) => new { ct, nv });
            if (!string.IsNullOrEmpty(maPB)) klQuery = klQuery.Where(t => t.nv.MaPB == maPB);
            if (kyLuongNam.HasValue) klQuery = klQuery.Where(t => t.ct.NgayViPham.Year == kyLuongNam.Value);
            if (kyLuongThang.HasValue) klQuery = klQuery.Where(t => t.ct.NgayViPham.Month == kyLuongThang.Value);
            model.SoLuongKyLuat = await klQuery.CountAsync();

            // --- B. NHÓM PHÂN TÍCH CHI PHÍ ---

            model.TongLuongTheoNgayCong = (double)await baseBangTinhLuong.SumAsync(x => (double?)(x.LuongCoBan) ?? 0);
            model.TongLuongTangCa = (double)await baseBangTinhLuong.SumAsync(x => (double?)(x.LuongTangCa ?? 0));
            model.TongPhuCap = (double)await baseBangTinhLuong.SumAsync(x => (double?)(x.TongPhuCap ?? 0));
            model.TongKhenThuong = (double)await baseBangTinhLuong.SumAsync(x => (double?)(x.TongKhenThuong ?? 0));


            // Biểu đồ: Chi phí lương theo phòng ban
            // If department filter applied, show only that department; otherwise group all
            var luongPBQuery = _context.BangTinhLuong
                .Join(_context.NhanVien, bl => bl.MaNV, nv => nv.MaNV, (bl, nv) => new { bl, nv })
                .Join(_context.PhongBan, temp => temp.nv.MaPB, pb => pb.MaPB, (temp, pb) => new
                {
                    temp.bl,
                    temp.nv,
                    pb
                });
            if (!string.IsNullOrEmpty(maPB)) luongPBQuery = luongPBQuery.Where(x => x.nv.MaPB == maPB);
            if (kyLuongNam.HasValue) luongPBQuery = luongPBQuery.Where(x => x.bl.KyLuongNam == kyLuongNam.Value);
            if (kyLuongThang.HasValue) luongPBQuery = luongPBQuery.Where(x => x.bl.KyLuongThang == kyLuongThang.Value);

            model.LuongTheoPhongBan = await luongPBQuery
                .GroupBy(x => x.pb.TenPB)
                .Select(g => new LuongTheoPhongBan
                {
                    TenPhongBan = g.Key,
                    TongChiPhi = (double)g.Sum(x => x.bl.ThucLanh)
                })
                .ToListAsync();

            // Biểu đồ: Xu hướng chi phí lương 12 tháng gần nhất
            var xuHuongQuery = _context.BangTinhLuong.AsQueryable();
            if (!string.IsNullOrEmpty(maPB))
            {
                xuHuongQuery = xuHuongQuery
                    .Join(_context.NhanVien, bl => bl.MaNV, nv => nv.MaNV, (bl, nv) => new { bl, nv })
                    .Where(t => t.nv.MaPB == maPB)
                    .Select(t => t.bl);
            }
            if (kyLuongNam.HasValue) xuHuongQuery = xuHuongQuery.Where(x => x.KyLuongNam == kyLuongNam.Value);
            if (kyLuongThang.HasValue) xuHuongQuery = xuHuongQuery.Where(x => x.KyLuongThang == kyLuongThang.Value);

            model.XuHuongLuongThang = await xuHuongQuery
                .GroupBy(x => x.KyLuongThang)
                .Select(g => new LuongTheoThang
                {
                    Thang = g.Key.ToString(),
                    TongChiPhi = (double)g.Sum(x => (x.LuongCoBan) + (x.TongPhuCap ?? 0) + (x.TongKhenThuong ?? 0) + (x.LuongTangCa ?? 0))
                })
                .OrderBy(g => g.Thang)
                .ToListAsync();

            // --- C. NHÓM 'TOP N' ---
            var topLuongQuery = _context.BangTinhLuong
                .Join(_context.NhanVien, bl => bl.MaNV, nv => nv.MaNV, (bl, nv) => new { bl, nv });
            if (!string.IsNullOrEmpty(maPB)) topLuongQuery = topLuongQuery.Where(t => t.nv.MaPB == maPB);
            if (kyLuongNam.HasValue) topLuongQuery = topLuongQuery.Where(t => t.bl.KyLuongNam == kyLuongNam.Value);
            if (kyLuongThang.HasValue) topLuongQuery = topLuongQuery.Where(t => t.bl.KyLuongThang == kyLuongThang.Value);

            model.TopLuongCao = await topLuongQuery
                .Select(t => new TopNhanVienLuong { HoTen = t.nv.HoTen, TongThuNhap = (double)t.bl.ThucLanh })
                .OrderByDescending(x => x.TongThuNhap)
                .Take(5)
                .ToListAsync();

            var topOTQuery = _context.TongHopCong.Join(_context.NhanVien, th => th.MaNV, nv => nv.MaNV, (th, nv) => new { th, nv });
            if (!string.IsNullOrEmpty(maPB)) topOTQuery = topOTQuery.Where(t => t.nv.MaPB == maPB);
            if (kyLuongNam.HasValue) topOTQuery = topOTQuery.Where(t => t.th.KyLuongNam == kyLuongNam.Value);
            if (kyLuongThang.HasValue) topOTQuery = topOTQuery.Where(t => t.th.KyLuongThang == kyLuongThang.Value);
            model.TopGioTangCa = await topOTQuery
                .Select(t => new TopNhanVienOT
                {
                    HoTen = t.nv.HoTen,
                    TongGioTangCa = (double)((t.th.SoGioTangCaNgayThuong ?? 0) + (t.th.SoGioTangCaCuoiTuan ?? 0) + (t.th.SoGioTangCaNgayLe ?? 0))
                })
                .OrderByDescending(x => x.TongGioTangCa)
                .Take(5)
                .ToListAsync();

            return model;
        }
    }
}

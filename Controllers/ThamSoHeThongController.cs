using System; // Thêm dòng này để dùng DateTime
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using BangLuong.Services;
using static BangLuong.ViewModels.ThamSoHeThongViewModels;
using Microsoft.AspNetCore.Authorization;

namespace BangLuong.Controllers
{
    [Authorize(Roles = "Admin,Manager")]
    public class ThamSoHeThongController : Controller
    {
        private readonly IThamSoHeThongService _service;

        public ThamSoHeThongController(IThamSoHeThongService service)
        {
            _service = service;
        }

        // ======================= INDEX =======================
        public async Task<IActionResult> Index(
            string sortOrder, string currentFilter, string searchString, int? pageNumber)
        {
            int pageSize = 10;
            var list = await _service.GetAllFilter(sortOrder, currentFilter, searchString, pageNumber, pageSize);
            ViewData["CurrentSort"] = sortOrder;
            ViewData["CurrentFilter"] = searchString;
            return View(list);
        }

        // ======================= CREATE =======================
        public IActionResult Create() => View();

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ThamSoHeThongRequest request)
        {
            if (!ModelState.IsValid) return View(request);

            try
            {
                // [QUAN TRỌNG] Logic check trùng MỚI: Check cặp (Mã + Ngày)
                bool isDuplicate = await _service.CheckExistsAsync(request.MaTS, request.NgayApDung);
                
                if (isDuplicate)
                {
                    ModelState.AddModelError("", $"Tham số '{request.MaTS}' đã có cấu hình cho ngày {request.NgayApDung:dd/MM/yyyy}. Vui lòng chọn ngày khác.");
                    return View(request);
                }

                await _service.CreateAsync(request);
                TempData["SuccessMessage"] = "Tạo tham số hệ thống thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Lỗi: " + ex.Message);
                return View(request);
            }
        }

        // ======================= DELETE (SỬA) =======================
        // Nhận thêm tham số 'date' từ View
        public async Task<IActionResult> Delete(string id, DateTime date)
        {
            if (id == null) return NotFound();

            // Gọi hàm GetByIdAsync phiên bản mới trong Service (nhận 2 tham số)
            var item = await _service.GetByIdAsync(id, date);
            
            if (item == null) return NotFound();
            return View(item);
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id, DateTime date) // <-- Quan trọng: phải nhận date
        {
            try
            {
                await _service.DeleteAsync(id, date); // Gọi hàm Delete mới trong Service
                TempData["SuccessMessage"] = "Xóa tham số thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi khi xóa: " + ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }
        
        // (Đã bỏ Action Edit theo yêu cầu của bạn)
    }
}
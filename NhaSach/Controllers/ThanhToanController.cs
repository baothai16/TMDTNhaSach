using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhaSach.Infrastructure;
using NhaSach.Services;

namespace NhaSach.Controllers;

/// <summary>
/// Cổng thanh toán online MÔ PHỎNG: hiển thị số tiền, người dùng chọn thành công hoặc hủy.
/// Trong thực tế bước này chuyển sang trang của cổng thanh toán (VNPay, MoMo...) rồi nhận kết quả trả về.
/// </summary>
[Authorize(Roles = Roles.Customer)]
public class ThanhToanController : Controller
{
    private readonly OrderService _orders;

    public ThanhToanController(OrderService orders)
    {
        _orders = orders;
    }

    public IActionResult Cong(string id)
    {
        var pay = _orders.Payment(id);
        var order = pay == null ? null : _orders.Order(pay.MaDH, User.KhId());
        if (pay == null || order == null)
        {
            return NotFound();
        }
        if (pay.TrangThai != "ChoThanhToan")
        {
            return RedirectToAction("ChiTiet", "DonHang", new { id = pay.MaDH });
        }
        ViewData["Order"] = order;
        return View(pay);
    }

    [HttpPost]
    public IActionResult KetQua(string id, string ketQua)
    {
        var pay = _orders.Payment(id);
        if (pay == null || _orders.Order(pay.MaDH, User.KhId()) == null)
        {
            return NotFound();
        }
        var ok = ketQua == "thanhcong";
        _orders.PaymentResult(id, ok);
        TempData[ok ? "ok" : "err"] = ok
            ? "Thanh toán thành công. E-book (nếu có) đã được thêm vào Thư viện của bạn."
            : "Giao dịch đã bị hủy. Bạn có thể thanh toán lại trong chi tiết đơn hàng.";
        return RedirectToAction("ChiTiet", "DonHang", new { id = pay.MaDH });
    }

    [HttpPost]
    public IActionResult ThuLai(string id)
    {
        var pay = _orders.Payment(id);
        if (pay == null || _orders.Order(pay.MaDH, User.KhId()) is not { TrangThai: "ChoXacNhan" })
        {
            return NotFound();
        }
        _orders.RetryPayment(id);
        return RedirectToAction(nameof(Cong), new { id });
    }
}

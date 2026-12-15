using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhaSach.Infrastructure;
using NhaSach.Services;

namespace NhaSach.Controllers;

/// <summary>Đơn hàng của khách: xem, hủy, yêu cầu đổi/trả, đánh giá, xem hóa đơn (XSLT).</summary>
[Authorize(Roles = Roles.Customer)]
public class DonHangController : Controller
{
    private readonly OrderService _orders;
    private readonly XmlService _xml;

    public DonHangController(OrderService orders, XmlService xml)
    {
        _orders = orders;
        _xml = xml;
    }

    public IActionResult Index(string? trangThai)
    {
        ViewData["TrangThai"] = trangThai;
        ViewData["All"] = _orders.Orders(User.KhId());
        return View(_orders.Orders(User.KhId(), trangThai));
    }

    public IActionResult ChiTiet(string id)
    {
        var o = _orders.Order(id, User.KhId());
        return o == null ? NotFound() : View(o);
    }

    [HttpPost]
    public IActionResult Huy(string id)
    {
        var err = _orders.ChangeStatus(id, "DaHuy", null, User.KhId());
        TempData[err == null ? "ok" : "err"] = err ?? "Đã hủy đơn hàng.";
        return RedirectToAction(nameof(ChiTiet), new { id });
    }

    [HttpPost]
    public IActionResult DoiTra(string id, string loai, string lyDo)
    {
        var err = _orders.RequestReturn(User.KhId()!, id, loai, lyDo);
        TempData[err == null ? "ok" : "err"] = err ?? "Đã gửi yêu cầu, nhân viên sẽ liên hệ bạn.";
        return RedirectToAction(nameof(ChiTiet), new { id });
    }

    [HttpPost]
    public IActionResult DanhGia(string id, string maSP, int soSao, string? binhLuan)
    {
        var err = _orders.AddReview(User.KhId()!, id, maSP, soSao, binhLuan);
        TempData[err == null ? "ok" : "err"] = err ?? "Cảm ơn bạn đã đánh giá.";
        return RedirectToAction(nameof(ChiTiet), new { id });
    }

    /// <summary>Hóa đơn: dựng XML từ đơn hàng rồi biến đổi bằng HoaDon.xslt.</summary>
    public IActionResult HoaDon(string id)
    {
        var o = _orders.Order(id, User.KhId());
        if (o == null)
        {
            return NotFound();
        }
        ViewData["Html"] = _xml.Transform(_orders.InvoiceXml(o), "HoaDon.xslt");
        return View(o);
    }
}

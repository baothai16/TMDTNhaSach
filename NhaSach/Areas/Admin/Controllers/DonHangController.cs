using Microsoft.AspNetCore.Mvc;
using NhaSach.Services;

namespace NhaSach.Areas.Admin.Controllers;

/// <summary>Nhân viên xử lý đơn: xác nhận giao, hoàn thành, hủy.</summary>
public class DonHangController : AdminController
{
    private readonly OrderService _orders;
    private readonly XmlService _xml;

    public DonHangController(OrderService orders, XmlService xml)
    {
        _orders = orders;
        _xml = xml;
    }

    public IActionResult Index(string? trangThai, string? q)
    {
        ViewData["TrangThai"] = trangThai;
        ViewData["Q"] = q;
        ViewData["All"] = _orders.Orders();
        return View(_orders.Orders(null, trangThai, q));
    }

    public IActionResult ChiTiet(string id)
    {
        var o = _orders.Order(id);
        if (o == null)
        {
            return NotFound();
        }
        ViewData["Invoice"] = _xml.Transform(_orders.InvoiceXml(o), "HoaDon.xslt");
        return View(o);
    }

    [HttpPost]
    public IActionResult TrangThai(string id, string moi) =>
        Done(_orders.ChangeStatus(id, moi, MaNV), $"Đã cập nhật đơn {id}.", RedirectToAction(nameof(ChiTiet), new { id }));
}

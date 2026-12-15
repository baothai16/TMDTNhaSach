using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhaSach.Infrastructure;
using NhaSach.Models;
using NhaSach.Services;

namespace NhaSach.Areas.Admin.Controllers;

[Authorize(Roles = Roles.Admin)]
public class KhuyenMaiController : AdminController
{
    private readonly OrderService _orders;

    public KhuyenMaiController(OrderService orders)
    {
        _orders = orders;
    }

    public IActionResult Index() => View(_orders.Promotions());

    public IActionResult Them() => View("Form", new Promotion());

    public IActionResult Sua(string id)
    {
        var p = _orders.Promotion(id);
        return p == null ? NotFound() : View("Form", p);
    }

    [HttpPost]
    public IActionResult Luu(Promotion p, bool moi)
    {
        var errors = _orders.ValidatePromotion(p);
        if (errors.Count > 0)
        {
            ViewData["Errors"] = errors;
            return View("Form", p);
        }
        _orders.SavePromotion(p, moi);
        return Done(null, $"Đã lưu voucher {p.MaCode.ToUpperInvariant()}.", RedirectToAction(nameof(Index)));
    }

    [HttpPost]
    public IActionResult Xoa(string id) =>
        Done(_orders.DeletePromotion(id), $"Đã xóa khuyến mãi {id}.", RedirectToAction(nameof(Index)));
}

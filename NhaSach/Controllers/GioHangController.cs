using Microsoft.AspNetCore.Mvc;
using NhaSach.Services;

namespace NhaSach.Controllers;

/// <summary>Giỏ hàng: dùng được cho cả khách vãng lai (giỏ tạm) và khách hàng đã đăng nhập.</summary>
public class GioHangController : Controller
{
    private readonly CartService _cart;

    public GioHangController(CartService cart)
    {
        _cart = cart;
    }

    public IActionResult Index() => View(_cart.Get());

    [HttpPost]
    public IActionResult Them(string maSP, int soLuong = 1, string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true && !User.IsInRole(NhaSach.Infrastructure.Roles.Customer))
        {
            TempData["err"] = "Tài khoản nhân viên không dùng giỏ hàng. Hãy đăng nhập bằng tài khoản khách hàng.";
        }
        else
        {
            var err = _cart.Add(maSP, soLuong);
            TempData[err == null ? "ok" : "err"] = err ?? "Đã thêm vào giỏ hàng.";
        }
        return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult CapNhat(string maCTGH, int soLuong)
    {
        var err = _cart.Update(maCTGH, soLuong);
        if (err != null)
        {
            TempData["err"] = err;
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult Xoa(string maCTGH)
    {
        _cart.Remove(maCTGH);
        return RedirectToAction(nameof(Index));
    }
}

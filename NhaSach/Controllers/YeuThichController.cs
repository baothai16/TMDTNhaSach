using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhaSach.Infrastructure;
using NhaSach.Services;

namespace NhaSach.Controllers;

[Authorize(Roles = Roles.Customer)]
public class YeuThichController : Controller
{
    private readonly CartService _cart;
    private readonly CatalogService _catalog;

    public YeuThichController(CartService cart, CatalogService catalog)
    {
        _cart = cart;
        _catalog = catalog;
    }

    public IActionResult Index() =>
        View(_cart.FavoriteIds(User.KhId()!).Select(_catalog.Product).Where(p => p != null).Select(p => p!).ToList());

    [HttpPost]
    public IActionResult DoiTrangThai(string maSP, string? returnUrl)
    {
        var on = _cart.ToggleFavorite(User.KhId()!, maSP);
        TempData["ok"] = on ? "Đã thêm vào danh sách yêu thích." : "Đã bỏ khỏi danh sách yêu thích.";
        return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction(nameof(Index));
    }
}

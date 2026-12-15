using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhaSach.Infrastructure;
using NhaSach.Models;
using NhaSach.Services;

namespace NhaSach.Controllers;

/// <summary>Đặt hàng: địa chỉ giao (nếu có hàng vật lý), voucher, phương thức thanh toán.</summary>
[Authorize(Roles = Roles.Customer)]
public class DatHangController : Controller
{
    private readonly CartService _cart;
    private readonly OrderService _orders;
    private readonly AccountService _accounts;

    public DatHangController(CartService cart, OrderService orders, AccountService accounts)
    {
        _cart = cart;
        _orders = orders;
        _accounts = accounts;
    }

    private CheckoutVm Build(string? diaChi, string? voucher, string? phuongThuc)
    {
        var cart = _cart.Get();
        var profile = _accounts.Profile(User.KhId()!);
        var vm = new CheckoutVm
        {
            Cart = cart, Profile = profile, DiaChi = diaChi ?? profile?.DiaChi, Voucher = voucher,
            PhuongThuc = phuongThuc ?? (cart.HasPhysical ? "TienMat" : "ViDienTu"),
            Shipping = OrderService.Shipping(cart),
        };
        if (!string.IsNullOrWhiteSpace(voucher))
        {
            var (promo, discount, err) = _orders.CheckVoucher(voucher, cart.TamTinh);
            vm.Discount = discount;
            vm.VoucherOk = promo != null;
            vm.VoucherMessage = err ?? $"Áp dụng {promo!.TenCT}: giảm {discount.Vnd()}.";
        }
        return vm;
    }

    public IActionResult Index()
    {
        var vm = Build(null, null, null);
        if (vm.Cart.Lines.Count == 0)
        {
            return RedirectToAction("Index", "GioHang");
        }
        return View(vm);
    }

    /// <summary>Nút "Áp dụng" voucher và nút "Đặt hàng" cùng gửi về đây; phân biệt bằng giá trị nút.</summary>
    [HttpPost]
    public IActionResult Index(string? diaChi, string? voucher, string? phuongThuc, string nut)
    {
        var vm = Build(diaChi, voucher, phuongThuc);
        if (nut == "voucher" || vm.Cart.Lines.Count == 0)
        {
            return View(vm);
        }
        var (maDH, maTT, errors) = _orders.Place(User.KhId()!, vm.Cart, diaChi, voucher, phuongThuc ?? "");
        if (maDH == null)
        {
            vm.Errors = errors;
            return View(vm);
        }
        if (phuongThuc == "ViDienTu")
        {
            return RedirectToAction("Cong", "ThanhToan", new { id = maTT });
        }
        TempData["ok"] = $"Đặt hàng thành công. Mã đơn {maDH}, thanh toán khi nhận hàng.";
        return RedirectToAction("ChiTiet", "DonHang", new { id = maDH });
    }
}

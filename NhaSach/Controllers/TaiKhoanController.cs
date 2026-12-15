using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhaSach.Infrastructure;
using NhaSach.Models;
using NhaSach.Services;

namespace NhaSach.Controllers;

/// <summary>Đăng nhập, đăng ký, khôi phục mật khẩu, hồ sơ, đổi mật khẩu.</summary>
public class TaiKhoanController : Controller
{
    private readonly AccountService _accounts;
    private readonly CartService _cart;

    public TaiKhoanController(AccountService accounts, CartService cart)
    {
        _accounts = accounts;
        _cart = cart;
    }

    private async Task SignIn(Account acc)
    {
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            _accounts.Principal(acc, CookieAuthenticationDefaults.AuthenticationScheme));
        if (acc.MaKH != null)
        {
            _cart.MergeGuestCart(acc.MaKH);
        }
    }

    public IActionResult DangNhap(string? returnUrl)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> DangNhap(string tenDangNhap, string matKhau, string? returnUrl)
    {
        var (acc, err) = _accounts.Login(tenDangNhap, matKhau);
        if (acc == null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            ViewData["User"] = tenDangNhap;
            ModelState.AddModelError("", err!);
            return View();
        }
        await SignIn(acc);
        if (Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        return acc.VaiTro == Roles.Customer ? Redirect("/") : Redirect("/Admin");
    }

    public IActionResult DangKy() => View();

    [HttpPost]
    public async Task<IActionResult> DangKy(string tenDangNhap, string email, string sdt, string matKhau, string nhapLai, string hoTen, string? diaChi)
    {
        var errors = _accounts.ValidateNew(tenDangNhap, email, sdt, matKhau, hoTen);
        if (matKhau != nhapLai)
        {
            errors.Add("Mật khẩu nhập lại không khớp.");
        }
        if (errors.Count > 0)
        {
            ViewData["Errors"] = errors;
            return View();
        }
        var acc = _accounts.RegisterCustomer(tenDangNhap, email, sdt, matKhau, hoTen, diaChi);
        await SignIn(acc);
        TempData["ok"] = "Đăng ký thành công. Chào mừng bạn đến với Nhà sách Trang Mới!";
        return Redirect("/");
    }

    [HttpPost]
    public async Task<IActionResult> DangXuat()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Redirect("/");
    }

    public IActionResult QuenMatKhau() => View();

    /// <summary>
    /// Khôi phục mật khẩu: xác thực bằng email hoặc số điện thoại đã đăng ký.
    /// (Bản demo không gửi mã OTP qua email/SMS.)
    /// </summary>
    [HttpPost]
    public IActionResult QuenMatKhau(string tenDangNhap, string lienHe, string matKhauMoi)
    {
        var err = _accounts.ResetPassword(tenDangNhap, lienHe, matKhauMoi);
        if (err != null)
        {
            ViewData["Errors"] = new List<string> { err };
            return View();
        }
        TempData["ok"] = "Đã đặt lại mật khẩu. Hãy đăng nhập bằng mật khẩu mới.";
        return RedirectToAction(nameof(DangNhap));
    }

    [Authorize(Roles = Roles.Customer)]
    public IActionResult HoSo() => View(_accounts.Profile(User.KhId()!));

    [Authorize(Roles = Roles.Customer)]
    [HttpPost]
    public IActionResult HoSo(Profile p)
    {
        p.MaKH = User.KhId()!;
        var errors = _accounts.SaveProfile(p);
        if (errors.Count > 0)
        {
            ViewData["Errors"] = errors;
            var cur = _accounts.Profile(p.MaKH)!;
            p.SoDuVi = cur.SoDuVi;
            p.TenDangNhap = cur.TenDangNhap;
            return View(p);
        }
        TempData["ok"] = "Đã lưu hồ sơ.";
        return RedirectToAction(nameof(HoSo));
    }

    [Authorize]
    public IActionResult DoiMatKhau() => View();

    [Authorize]
    [HttpPost]
    public IActionResult DoiMatKhau(string matKhauCu, string matKhauMoi, string nhapLai)
    {
        var acc = _accounts.ById(User.NdId()!)!;
        var errors = new List<string>();
        if (!Passwords.Verify(matKhauCu ?? "", acc.MatKhau))
        {
            errors.Add("Mật khẩu hiện tại không đúng.");
        }
        if ((matKhauMoi ?? "").Length < 6)
        {
            errors.Add("Mật khẩu mới tối thiểu 6 ký tự.");
        }
        if (matKhauMoi != nhapLai)
        {
            errors.Add("Mật khẩu nhập lại không khớp.");
        }
        if (errors.Count > 0)
        {
            ViewData["Errors"] = errors;
            return View();
        }
        _accounts.SetPassword(acc.MaND, matKhauMoi!);
        TempData["ok"] = "Đã đổi mật khẩu.";
        return User.IsStaff() ? Redirect("/Admin") : Redirect("/");
    }

    public IActionResult KhongCoQuyen() => View();
}

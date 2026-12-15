using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhaSach.Infrastructure;
using NhaSach.Services;

namespace NhaSach.Areas.Admin.Controllers;

/// <summary>Quản trị viên: xem tài khoản, khóa/mở khóa, tạo tài khoản nhân viên, đặt lại mật khẩu.</summary>
[Authorize(Roles = Roles.Admin)]
public class TaiKhoanController : AdminController
{
    private readonly AccountService _accounts;

    public TaiKhoanController(AccountService accounts)
    {
        _accounts = accounts;
    }

    public IActionResult Index(string? q, string? vaiTro)
    {
        ViewData["Q"] = q;
        ViewData["VaiTro"] = vaiTro;
        return View(_accounts.All(q, vaiTro));
    }

    [HttpPost]
    public IActionResult Khoa(string id, bool khoa)
    {
        if (id == User.NdId())
        {
            return Done("Không thể tự khóa tài khoản đang đăng nhập.", "", RedirectToAction(nameof(Index)));
        }
        _accounts.SetLocked(id, khoa);
        return Done(null, khoa ? $"Đã khóa tài khoản {id}." : $"Đã mở khóa tài khoản {id}.", RedirectToAction(nameof(Index)));
    }

    [HttpPost]
    public IActionResult DatLaiMatKhau(string id)
    {
        _accounts.SetPassword(id, "123456");
        return Done(null, $"Đã đặt lại mật khẩu {id} thành 123456. Nhắc người dùng đổi mật khẩu sau khi đăng nhập.", RedirectToAction(nameof(Index)));
    }

    public IActionResult ThemNhanVien() => View();

    [HttpPost]
    public IActionResult ThemNhanVien(string tenDangNhap, string email, string sdt, string matKhau, string hoTen, string chucVu, string vaiTro)
    {
        var errors = _accounts.ValidateNew(tenDangNhap, email, sdt, matKhau, hoTen);
        if (string.IsNullOrWhiteSpace(chucVu))
        {
            errors.Add("Nhập chức vụ.");
        }
        if (errors.Count > 0)
        {
            ViewData["Errors"] = errors;
            return View();
        }
        _accounts.CreateStaff(tenDangNhap, email, sdt, matKhau, hoTen, chucVu, vaiTro);
        return Done(null, $"Đã tạo tài khoản {tenDangNhap}.", RedirectToAction(nameof(Index)));
    }
}

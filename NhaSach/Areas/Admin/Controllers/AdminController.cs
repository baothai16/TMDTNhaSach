using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhaSach.Infrastructure;

namespace NhaSach.Areas.Admin.Controllers;

/// <summary>Lớp cha cho các trang quản lý: chỉ nhân viên và quản trị viên được vào.</summary>
[Area("Admin")]
[Authorize(Roles = Roles.StaffOrAdmin)]
public abstract class AdminController : Controller
{
    protected string MaNV => User.NvId() ?? throw new InvalidOperationException("Tài khoản chưa gắn hồ sơ nhân viên.");

    /// <summary>Ghi thông báo (lỗi nếu err khác null) rồi chuyển hướng.</summary>
    protected IActionResult Done(string? err, string ok, IActionResult next)
    {
        TempData[err == null ? "ok" : "err"] = err ?? ok;
        return next;
    }
}

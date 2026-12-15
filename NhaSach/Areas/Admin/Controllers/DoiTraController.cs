using Microsoft.AspNetCore.Mvc;
using NhaSach.Services;

namespace NhaSach.Areas.Admin.Controllers;

public class DoiTraController : AdminController
{
    private readonly SupportService _support;

    public DoiTraController(SupportService support)
    {
        _support = support;
    }

    public IActionResult Index(string? trangThai)
    {
        ViewData["TrangThai"] = trangThai;
        return View(_support.Returns(trangThai));
    }

    [HttpPost]
    public IActionResult XuLy(string id, string thaoTac) =>
        Done(_support.Process(id, thaoTac, MaNV), $"Đã cập nhật yêu cầu {id}.", RedirectToAction(nameof(Index)));
}

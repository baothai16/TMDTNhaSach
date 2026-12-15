using Microsoft.AspNetCore.Mvc;
using NhaSach.Services;

namespace NhaSach.Areas.Admin.Controllers;

/// <summary>Nhân viên trả lời các câu hỏi khách chuyển sang "gặp nhân viên"; xem toàn bộ lịch sử chat.</summary>
public class HoTroController : AdminController
{
    private readonly SupportService _support;

    public HoTroController(SupportService support)
    {
        _support = support;
    }

    public IActionResult Index(bool tatCa = false)
    {
        ViewData["TatCa"] = tatCa;
        return View(_support.Conversations(!tatCa));
    }

    [HttpPost]
    public IActionResult TraLoi(string id, string noiDung) =>
        Done(_support.Reply(id, MaNV, noiDung), "Đã gửi câu trả lời cho khách.", RedirectToAction(nameof(Index)));
}

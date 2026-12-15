using Microsoft.AspNetCore.Mvc;
using NhaSach.Infrastructure;
using NhaSach.Services;

namespace NhaSach.Controllers;

/// <summary>Chat hỗ trợ: chatbot trả lời theo quy tắc, có thể chuyển câu hỏi cho nhân viên.</summary>
public class HoTroController : Controller
{
    private const string GuestCookie = "nhasach_chat";
    private readonly SupportService _support;

    public HoTroController(SupportService support)
    {
        _support = support;
    }

    private List<string> GuestIds() =>
        (Request.Cookies[GuestCookie] ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();

    public IActionResult Index() => View(_support.History(User.KhId(), GuestIds()));

    [HttpPost]
    public IActionResult Gui(string cauHoi)
    {
        if (User.IsStaff())
        {
            TempData["err"] = "Nhân viên trả lời khách trong trang quản lý (mục Chat hỗ trợ).";
            return RedirectToAction(nameof(Index));
        }
        if (!string.IsNullOrWhiteSpace(cauHoi))
        {
            var id = _support.Ask(User.KhId(), cauHoi);
            if (User.KhId() == null)
            {
                var ids = GuestIds().Append(id).TakeLast(30);
                Response.Cookies.Append(GuestCookie, string.Join(",", ids),
                    new CookieOptions { HttpOnly = true, IsEssential = true, Expires = DateTimeOffset.Now.AddDays(7) });
            }
        }
        return RedirectToAction(nameof(Index));
    }
}

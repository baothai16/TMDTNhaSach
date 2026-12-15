using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhaSach.Infrastructure;
using NhaSach.Models;
using NhaSach.Services;

namespace NhaSach.Controllers;

/// <summary>Thư viện e-book đã mua: đọc online (lưu trang đang đọc), tải về nếu được phép.</summary>
[Authorize(Roles = Roles.Customer)]
public class ThuVienController : Controller
{
    private readonly LibraryService _library;
    private readonly CatalogService _catalog;

    public ThuVienController(LibraryService library, CatalogService catalog)
    {
        _library = library;
        _catalog = catalog;
    }

    public IActionResult Index() => View(_library.Items(User.KhId()!));

    public IActionResult Doc(string id, int? trang)
    {
        var item = _library.Item(User.KhId()!, id);
        if (item == null)
        {
            TempData["err"] = "Bạn chưa sở hữu e-book này hoặc quyền đọc đã bị thu hồi.";
            return RedirectToAction(nameof(Index));
        }
        var pages = _library.Pages(id);
        var page = Math.Clamp(trang ?? Math.Max(1, item.TrangDocCuoi), 1, Math.Max(1, pages.Count));
        if (pages.Count > 0 && page != item.TrangDocCuoi)
        {
            _library.SaveProgress(item.MaTV, page);
        }
        return View(new ReaderVm { Product = _catalog.Product(id)!, Pages = pages, Page = page, Total = pages.Count, Item = item });
    }

    [HttpPost]
    public IActionResult Tai(string id)
    {
        var item = _library.Item(User.KhId()!, id);
        if (item == null)
        {
            return NotFound();
        }
        var (html, err) = _library.Download(item, User.Name());
        if (html == null)
        {
            TempData["err"] = err;
            return RedirectToAction(nameof(Index));
        }
        return File(Encoding.UTF8.GetBytes(html), "text/html; charset=utf-8", $"{id}.html");
    }
}

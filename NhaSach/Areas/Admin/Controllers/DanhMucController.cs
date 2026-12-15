using Microsoft.AspNetCore.Mvc;
using NhaSach.Models;
using NhaSach.Services;

namespace NhaSach.Areas.Admin.Controllers;

public class DanhMucController : AdminController
{
    private readonly CatalogService _catalog;

    public DanhMucController(CatalogService catalog)
    {
        _catalog = catalog;
    }

    public IActionResult Index() => View(_catalog.Categories());

    public IActionResult Them() => View("Form", new Category());

    public IActionResult Sua(string id)
    {
        var c = _catalog.Category(id);
        return c == null ? NotFound() : View("Form", c);
    }

    [HttpPost]
    public IActionResult Luu(Category c, bool moi)
    {
        var errors = _catalog.ValidateCategory(c, moi);
        if (errors.Count > 0)
        {
            ViewData["Errors"] = errors;
            return View("Form", c);
        }
        var id = _catalog.SaveCategory(c, moi);
        return Done(null, $"Đã lưu danh mục {id}.", RedirectToAction(nameof(Index)));
    }

    [HttpPost]
    public IActionResult Xoa(string id) =>
        Done(_catalog.DeleteCategory(id), $"Đã xóa danh mục {id}.", RedirectToAction(nameof(Index)));
}

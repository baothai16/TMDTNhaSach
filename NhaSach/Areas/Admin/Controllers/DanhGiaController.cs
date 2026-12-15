using Microsoft.AspNetCore.Mvc;
using NhaSach.Services;

namespace NhaSach.Areas.Admin.Controllers;

public class DanhGiaController : AdminController
{
    private readonly CatalogService _catalog;

    public DanhGiaController(CatalogService catalog)
    {
        _catalog = catalog;
    }

    public IActionResult Index() => View(_catalog.Reviews());

    [HttpPost]
    public IActionResult Xoa(string id)
    {
        _catalog.DeleteReview(id);
        return Done(null, $"Đã xóa đánh giá {id}.", RedirectToAction(nameof(Index)));
    }
}

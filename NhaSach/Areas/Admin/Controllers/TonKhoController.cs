using Microsoft.AspNetCore.Mvc;
using NhaSach.Services;

namespace NhaSach.Areas.Admin.Controllers;

public class TonKhoController : AdminController
{
    private readonly CatalogService _catalog;

    public TonKhoController(CatalogService catalog)
    {
        _catalog = catalog;
    }

    public IActionResult Index(bool sapHet = false)
    {
        ViewData["SapHet"] = sapHet;
        var list = _catalog.Search(publicOnly: false, sort: "ton", lowStock: sapHet).Where(p => !p.IsEBook).ToList();
        return View(list);
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NhaSach.Infrastructure;
using NhaSach.Services;

namespace NhaSach.Areas.Admin.Controllers;

[Authorize(Roles = Roles.Admin)]
public class ThongKeController : AdminController
{
    private readonly ReportService _reports;
    private readonly CatalogService _catalog;

    public ThongKeController(ReportService reports, CatalogService catalog)
    {
        _reports = reports;
        _catalog = catalog;
    }

    public IActionResult Index()
    {
        ViewData["Months"] = _reports.ByMonth(6);
        ViewData["Types"] = _reports.ByType();
        ViewData["Top"] = _reports.Top(5);
        ViewData["Low"] = _catalog.Search(publicOnly: false, sort: "ton", lowStock: true);
        return View();
    }
}

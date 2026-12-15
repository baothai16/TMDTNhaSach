using Microsoft.AspNetCore.Mvc;
using NhaSach.Services;

namespace NhaSach.Areas.Admin.Controllers;

public class DashboardController : AdminController
{
    private readonly ReportService _reports;

    public DashboardController(ReportService reports)
    {
        _reports = reports;
    }

    public IActionResult Index() => View(_reports.Dashboard());
}

using Microsoft.AspNetCore.Mvc;
using NhaSach.Models;
using NhaSach.Services;

namespace NhaSach.Controllers;

public class HomeController : Controller
{
    private readonly CatalogService _catalog;
    private readonly OrderService _orders;

    public HomeController(CatalogService catalog, OrderService orders)
    {
        _catalog = catalog;
        _orders = orders;
    }

    public IActionResult Index()
    {
        var vm = new HomeVm();
        vm.Sections.Add(("Sách mới", "/SanPham?dm=DM01", _catalog.Search(dm: "DM01", top: 6)));
        vm.Sections.Add(("Truyện tranh", "/SanPham?dm=DM05", _catalog.Search(dm: "DM05", top: 6)));
        vm.Sections.Add(("E-book đọc ngay", "/SanPham?loai=EBook", _catalog.Search(loai: "EBook", top: 6)));
        vm.Sections.Add(("Vật phẩm", "/SanPham?loai=VatPham", _catalog.Search(loai: "VatPham", top: 6)));
        vm.NewBooks = vm.Sections[0].Items.Take(3).ToList();
        var now = DateTime.Now;
        vm.Promotions = _orders.Promotions()
            .Where(p => p.SoLuongCon > 0 && p.NgayKetThuc >= now)
            .OrderBy(p => p.NgayBatDau > now)          // đang chạy trước, sắp diễn ra sau
            .ThenBy(p => p.NgayKetThuc)
            .ToList();
        return View(vm);
    }

    /// <summary>Trang lỗi chung (lỗi hệ thống hoặc mã 404/403...).</summary>
    public IActionResult Loi(int? code)
    {
        ViewData["Code"] = code;
        return View();
    }
}

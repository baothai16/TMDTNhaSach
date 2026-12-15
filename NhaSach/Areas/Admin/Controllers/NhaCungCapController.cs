using Microsoft.AspNetCore.Mvc;
using NhaSach.Models;
using NhaSach.Services;

namespace NhaSach.Areas.Admin.Controllers;

public class NhaCungCapController : AdminController
{
    private readonly InventoryService _inv;

    public NhaCungCapController(InventoryService inv)
    {
        _inv = inv;
    }

    public IActionResult Index() => View(_inv.Suppliers());

    public IActionResult Them() => View("Form", new Supplier());

    public IActionResult Sua(string id)
    {
        var s = _inv.Supplier(id);
        return s == null ? NotFound() : View("Form", s);
    }

    [HttpPost]
    public IActionResult Luu(Supplier s, bool moi)
    {
        var errors = _inv.ValidateSupplier(s);
        if (errors.Count > 0)
        {
            ViewData["Errors"] = errors;
            return View("Form", s);
        }
        var id = _inv.SaveSupplier(s, moi);
        return Done(null, $"Đã lưu nhà cung cấp {id}.", RedirectToAction(nameof(Index)));
    }

    [HttpPost]
    public IActionResult Xoa(string id) =>
        Done(_inv.DeleteSupplier(id), $"Đã xóa nhà cung cấp {id}.", RedirectToAction(nameof(Index)));
}

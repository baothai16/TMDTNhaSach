using Microsoft.AspNetCore.Mvc;
using NhaSach.Models;
using NhaSach.Services;

namespace NhaSach.Areas.Admin.Controllers;

/// <summary>Quản lý sách in, truyện tranh, e-book, vật phẩm (thêm, sửa, ngừng bán, xóa, ảnh).</summary>
public class SanPhamController : AdminController
{
    private readonly CatalogService _catalog;

    public SanPhamController(CatalogService catalog)
    {
        _catalog = catalog;
    }

    public IActionResult Index(string? q, string? loai, string? dm, string? trangThai)
    {
        ViewData["Q"] = q;
        ViewData["Loai"] = loai;
        ViewData["Dm"] = dm;
        ViewData["TrangThai"] = trangThai;
        ViewData["Cats"] = _catalog.Categories();
        var list = _catalog.Search(q, loai, dm, "ma", publicOnly: false);
        if (!string.IsNullOrEmpty(trangThai))
        {
            list = list.Where(p => p.TrangThai == trangThai).ToList();
        }
        return View(list);
    }

    public IActionResult Them(string loai = "SachIn")
    {
        ViewData["Cats"] = _catalog.Categories();
        return View("Form", new Product { LoaiSP = loai, SoLuongTon = 0, LoaiBia = "BiaMem", DinhDang = "EPUB", SoTrangDocThu = 3, SoThietBiToiDa = 2, ChoPhepTai = true });
    }

    public IActionResult Sua(string id)
    {
        var p = _catalog.Product(id);
        if (p == null)
        {
            return NotFound();
        }
        ViewData["Cats"] = _catalog.Categories();
        return View("Form", p);
    }

    [HttpPost]
    public async Task<IActionResult> Luu(Product p, bool moi, IFormFile? anh)
    {
        if (!moi)
        {
            var cur = _catalog.Product(p.MaSP);
            if (cur == null)
            {
                return NotFound();
            }
            p.LoaiSP = cur.LoaiSP;        // không đổi loại sản phẩm khi sửa
            p.HinhAnh = cur.HinhAnh;
        }
        var errors = _catalog.Validate(p, moi);
        if (errors.Count > 0)
        {
            ViewData["Errors"] = errors;
            ViewData["Cats"] = _catalog.Categories();
            return View("Form", p);
        }
        var id = _catalog.Save(p, moi);
        try
        {
            await _catalog.SaveImage(id, anh);
        }
        catch (InvalidOperationException ex)
        {
            return Done(ex.Message, "", RedirectToAction(nameof(Sua), new { id }));
        }
        return Done(null, $"Đã lưu sản phẩm {id}.", RedirectToAction(nameof(Index)));
    }

    [HttpPost]
    public IActionResult TrangThai(string id, string tt)
    {
        _catalog.SetStatus(id, tt == "NgungBan" ? "NgungBan" : "DangBan");
        return Done(null, $"Đã cập nhật trạng thái {id}.", RedirectToAction(nameof(Index)));
    }

    [HttpPost]
    public IActionResult Xoa(string id) =>
        Done(_catalog.Delete(id), $"Đã xóa sản phẩm {id}.", RedirectToAction(nameof(Index)));
}

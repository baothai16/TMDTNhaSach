using System.Net;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using NhaSach.Infrastructure;
using NhaSach.Models;
using NhaSach.Services;

namespace NhaSach.Controllers;

/// <summary>Danh mục, tìm kiếm, chi tiết sản phẩm, đọc thử e-book, gợi ý tìm kiếm AJAX.</summary>
public class SanPhamController : Controller
{
    private readonly CatalogService _catalog;
    private readonly CartService _cart;
    private readonly LibraryService _library;

    public SanPhamController(CatalogService catalog, CartService cart, LibraryService library)
    {
        _catalog = catalog;
        _cart = cart;
        _library = library;
    }

    public IActionResult Index(string? q, string? loai, string? dm, string? sort)
    {
        var cats = _catalog.Categories(visibleOnly: true);
        var vm = new CatalogVm
        {
            Q = q, Loai = loai, Dm = dm, Sort = sort, Categories = cats,
            Products = _catalog.Search(q, loai, dm, sort),
        };
        var cat = cats.FirstOrDefault(c => c.MaDM == dm);
        vm.Heading = !string.IsNullOrWhiteSpace(q) ? $"Kết quả cho “{q.Trim()}”"
            : cat != null ? cat.TenDM
            : !string.IsNullOrEmpty(loai) ? Labels.Loai(loai)
            : "Tất cả sản phẩm";
        return View(vm);
    }

    [HttpGet("SanPham/ChiTiet/{id}")]
    [HttpGet("san-pham/{id}")]   // đường dẫn ngắn dùng trong kênh RSS
    public IActionResult ChiTiet(string id)
    {
        var p = _catalog.Product(id);
        if (p == null || (!p.OnSale && !User.IsStaff()))
        {
            return NotFound();
        }
        var kh = User.KhId();
        var vm = new DetailVm
        {
            Product = p,
            Reviews = _catalog.Reviews(id),
            Related = _catalog.Search(dm: p.MaDM, top: 7).Where(x => x.MaSP != id).Take(6).ToList(),
            Favorite = kh != null && _cart.IsFavorite(kh, id),
            Owned = kh != null && p.IsEBook && _library.Item(kh, id) != null,
        };
        return View(vm);
    }

    /// <summary>Đọc thử e-book: chỉ các trang đầu theo SoTrangDocThu.</summary>
    public IActionResult DocThu(string id, int trang = 1)
    {
        var p = _catalog.Product(id);
        if (p == null || !p.IsEBook || !p.OnSale)
        {
            return NotFound();
        }
        var pages = _library.Pages(id).Take(p.SoTrangDocThu ?? 0).ToList();
        var vm = new ReaderVm { Product = p, Pages = pages, Total = pages.Count, Page = Math.Clamp(trang, 1, Math.Max(1, pages.Count)), Trial = true };
        return View("~/Views/ThuVien/Doc.cshtml", vm);
    }

    /// <summary>Gợi ý tìm kiếm trực tiếp (AJAX): trả về đoạn HTML danh sách gợi ý.</summary>
    public IActionResult GoiY(string? q)
    {
        if (string.IsNullOrWhiteSpace(q))
        {
            return Content("", "text/html");
        }
        var items = _catalog.Search(q, top: 8);
        var sb = new StringBuilder();
        if (items.Count == 0)
        {
            sb.Append("<div class=\"ls-state\" role=\"status\">Không tìm thấy sản phẩm phù hợp.</div>");
        }
        foreach (var p in items)
        {
            sb.Append($"<a class=\"ls-item\" href=\"/SanPham/ChiTiet/{p.MaSP}\">")
              .Append($"<span class=\"swatch pal-{Text.Palette(p.TenDM)}\"></span><span>")
              .Append($"<span class=\"ls-title\">{Mark(p.TenSP, q)}</span>")
              .Append($"<span class=\"ls-sub\">{WebUtility.HtmlEncode(Labels.Loai(p.LoaiSP))} · {WebUtility.HtmlEncode(p.Sub)} · {p.GiaBan.Vnd()}</span>")
              .Append("</span></a>");
        }
        return Content(sb.ToString(), "text/html; charset=utf-8");
    }

    /// <summary>Tô đậm phần khớp từ khóa (không phân biệt dấu).</summary>
    private static string Mark(string text, string q)
    {
        var i = Text.Plain(text).IndexOf(Text.Plain(q), StringComparison.Ordinal);
        var len = Text.Plain(q).Length;
        if (i < 0 || i + len > text.Length)
        {
            return WebUtility.HtmlEncode(text);
        }
        return WebUtility.HtmlEncode(text[..i]) + "<mark>" + WebUtility.HtmlEncode(text.Substring(i, len)) + "</mark>"
               + WebUtility.HtmlEncode(text[(i + len)..]);
    }
}

using System.Text;
using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc;
using NhaSach.Services;

namespace NhaSach.Areas.Admin.Controllers;

/// <summary>
/// Các chức năng XML: CSDL → XML (thủ tục FOR XML), hiển thị bằng XSLT, truy vấn XPath, kiểm tra XSD,
/// sửa/xóa trên file XML (LINQ to XML) rồi cập nhật ngược vào CSDL, xuất đơn hàng ra XML.
/// </summary>
public class XmlController : AdminController
{
    private readonly XmlService _xml;
    private readonly OrderService _orders;

    public XmlController(XmlService xml, OrderService orders)
    {
        _xml = xml;
        _orders = orders;
    }

    // ---------------- CSDL → XML ----------------
    public IActionResult Index()
    {
        if (System.IO.File.Exists(_xml.ExportPath))
        {
            var text = System.IO.File.ReadAllText(_xml.ExportPath);
            ViewData["Xml"] = text;
            ViewData["Errors"] = _xml.Validate(text, "NhaSach.xsd");
            ViewData["At"] = _xml.ExportedAt;
        }
        return View();
    }

    [HttpPost]
    public IActionResult Xuat()
    {
        var doc = _xml.ExportCatalog();
        var n = doc.Descendants("SanPham").Count();
        return Done(null, $"Đã xuất {n} sản phẩm đang bán ra Data/Export/NhaSach.xml.", RedirectToAction(nameof(Index)));
    }

    public IActionResult TaiVe()
    {
        if (!System.IO.File.Exists(_xml.ExportPath))
        {
            _xml.ExportCatalog();
        }
        return PhysicalFile(_xml.ExportPath, "application/xml", "NhaSach.xml");
    }

    // ---------------- XSLT ----------------
    public IActionResult Html() => View();

    /// <summary>Trang HTML đầy đủ do SanPham_HTML.xslt sinh ra (mở trong khung xem hoặc tab mới).</summary>
    public IActionResult HtmlRaw() => Content(_xml.Transform(_xml.Catalog(), "SanPham_HTML.xslt"), "text/html; charset=utf-8");

    // ---------------- XPath ----------------
    public static readonly (string Expr, string Desc)[] XPathSamples =
    {
        ("//SanPham[@LoaiSP='EBook']/TenSP", "Tên các e-book"),
        ("//SanPham[SoLuongTon < 10]/TenSP", "Sản phẩm sắp hết hàng (tồn < 10)"),
        ("//SanPham[Sach/NhaXuatBan='NXB Kim Đồng']/TenSP", "Sách của NXB Kim Đồng"),
        ("//SanPham[EBook/ChoPhepTai='false']/TenSP", "E-book chỉ cho đọc online"),
        ("//DanhMuc[@MaDMCha='DM01']/TenDM", "Danh mục con của “Sách”"),
        ("count(//SanPham[@LoaiSP='VatPham'])", "Số vật phẩm"),
        ("sum(//SanPham[@LoaiSP!='EBook']/SoLuongTon)", "Tổng tồn kho hàng vật lý"),
    };

    public IActionResult XPath(string? bieuThuc)
    {
        ViewData["Expr"] = bieuThuc;
        if (!string.IsNullOrWhiteSpace(bieuThuc))
        {
            var (items, err) = _xml.XPath(_xml.Catalog(), bieuThuc);
            ViewData["Items"] = items;
            ViewData["Err"] = err;
        }
        return View();
    }

    // ---------------- Kiểm tra XSD ----------------
    public IActionResult KiemTra() => View();

    [HttpPost]
    public async Task<IActionResult> KiemTra(IFormFile? file, string luocDo, string? mau)
    {
        if (!XmlService.Schemas.Contains(luocDo))
        {
            return BadRequest();
        }
        string xml, name;
        if (!string.IsNullOrEmpty(mau))
        {
            name = Path.GetFileName(mau);
            var path = mau == "export" ? _xml.ExportPath : _xml.SamplePath(name);
            if (mau == "export")
            {
                name = "NhaSach.xml (bản xuất gần nhất)";
                _xml.Catalog();
            }
            xml = await System.IO.File.ReadAllTextAsync(path);
        }
        else if (file != null && file.Length > 0 && file.Length <= 1024 * 1024)
        {
            name = file.FileName;
            using var r = new StreamReader(file.OpenReadStream());
            xml = await r.ReadToEndAsync();
        }
        else
        {
            return Done("Chọn file XML (tối đa 1 MB).", "", RedirectToAction(nameof(KiemTra)));
        }
        ViewData["File"] = name;
        ViewData["Schema"] = luocDo;
        ViewData["Errors"] = _xml.Validate(xml, luocDo);
        ViewData["Xml"] = xml;
        return View();
    }

    // ---------------- LINQ to XML: sửa / xóa trên file, cập nhật CSDL ----------------
    public IActionResult BienTap(string? q)
    {
        ViewData["Q"] = q;
        ViewData["At"] = _xml.ExportedAt;
        return View(_xml.XmlProducts(q));
    }

    [HttpPost]
    public IActionResult SuaXml(string maSP, decimal giaBan, string trangThai) =>
        Done(_xml.XmlUpdate(maSP, giaBan, trangThai), $"Đã sửa {maSP} trong file XML (chưa ghi vào CSDL).", RedirectToAction(nameof(BienTap)));

    [HttpPost]
    public IActionResult XoaXml(string maSP) =>
        Done(_xml.XmlDelete(maSP), $"Đã xóa {maSP} khỏi file XML (CSDL không bị xóa).", RedirectToAction(nameof(BienTap)));

    [HttpPost]
    public IActionResult DongBo()
    {
        var (n, notes) = _xml.SyncToDatabase();
        TempData["ok"] = $"Đã cập nhật {n} sản phẩm trong CSDL theo file XML." + (notes.Count > 0 ? " " + string.Join(" ", notes) : "");
        return RedirectToAction(nameof(BienTap));
    }

    // ---------------- Đơn hàng → XML ----------------
    public IActionResult DonHang()
    {
        var doc = _orders.OrdersXml();
        var text = doc.Declaration + Environment.NewLine + doc;
        ViewData["Xml"] = text;
        ViewData["Errors"] = _xml.Validate(text, "DonHang.xsd");
        ViewData["Count"] = doc.Root!.Elements().Count();
        return View();
    }

    public IActionResult DonHangTaiVe()
    {
        var doc = _orders.OrdersXml();
        var bytes = Encoding.UTF8.GetBytes(doc.Declaration + Environment.NewLine + doc);
        return File(bytes, "application/xml", "DonHang.xml");
    }
}

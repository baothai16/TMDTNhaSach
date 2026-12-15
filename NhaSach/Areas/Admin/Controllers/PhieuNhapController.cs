using Microsoft.AspNetCore.Mvc;
using NhaSach.Models;
using NhaSach.Services;

namespace NhaSach.Areas.Admin.Controllers;

/// <summary>Phiếu nhập: lập tay hoặc nhập từ file XML của nhà cung cấp (kiểm tra XSD rồi gọi thủ tục SQL).</summary>
public class PhieuNhapController : AdminController
{
    private readonly InventoryService _inv;
    private readonly CatalogService _catalog;
    private readonly XmlService _xml;

    public PhieuNhapController(InventoryService inv, CatalogService catalog, XmlService xml)
    {
        _inv = inv;
        _catalog = catalog;
        _xml = xml;
    }

    public IActionResult Index() => View(_inv.Receipts());

    public IActionResult ChiTiet(string id)
    {
        var r = _inv.Receipt(id);
        return r == null ? NotFound() : View(r);
    }

    private void Lists()
    {
        ViewData["Suppliers"] = _inv.Suppliers();
        ViewData["Products"] = _catalog.Search(publicOnly: false, sort: "ma").Where(p => !p.IsEBook).ToList();
    }

    public IActionResult Them()
    {
        Lists();
        return View(new Receipt());
    }

    [HttpPost]
    public IActionResult Them(string maNCC, List<ReceiptLine> dong)
    {
        var (id, errors) = _inv.CreateReceipt(maNCC, MaNV, dong);
        if (id == null)
        {
            Lists();
            ViewData["Errors"] = errors;
            return View(new Receipt { MaNCC = maNCC, Lines = dong });
        }
        return Done(null, $"Đã lập phiếu {id} và cộng tồn kho.", RedirectToAction(nameof(ChiTiet), new { id }));
    }

    public IActionResult NhapXml() => View();

    [HttpPost]
    public async Task<IActionResult> NhapXml(IFormFile? file, string? mau)
    {
        string xml;
        string name;
        if (!string.IsNullOrEmpty(mau))
        {
            // Dùng file mẫu có sẵn trong Data/Samples để thử nhanh
            name = Path.GetFileName(mau);
            var path = _xml.SamplePath(name);
            if (!System.IO.File.Exists(path))
            {
                return NotFound();
            }
            xml = await System.IO.File.ReadAllTextAsync(path);
        }
        else if (file != null && file.Length > 0)
        {
            if (file.Length > 1024 * 1024)
            {
                return Done("File tối đa 1 MB.", "", RedirectToAction(nameof(NhapXml)));
            }
            name = file.FileName;
            using var reader = new StreamReader(file.OpenReadStream());
            xml = await reader.ReadToEndAsync();
        }
        else
        {
            return Done("Chọn file XML phiếu nhập.", "", RedirectToAction(nameof(NhapXml)));
        }
        var (id, errors) = _inv.ImportXml(xml, MaNV);
        if (id == null)
        {
            ViewData["Errors"] = errors;
            ViewData["File"] = name;
            ViewData["Xml"] = xml;
            return View();
        }
        return Done(null, $"Đã nhập phiếu {id} từ file {name} (hợp lệ theo PhieuNhap.xsd).", RedirectToAction(nameof(ChiTiet), new { id }));
    }
}

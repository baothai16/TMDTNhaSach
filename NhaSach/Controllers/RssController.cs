using Microsoft.AspNetCore.Mvc;
using NhaSach.Services;

namespace NhaSach.Controllers;

/// <summary>Kênh RSS 2.0 "Sách mới": CSDL → XML (sp_XuatNhaSachXML) → XSLT SachMoi_RSS.xslt.</summary>
public class RssController : Controller
{
    private readonly XmlService _xml;

    public RssController(XmlService xml)
    {
        _xml = xml;
    }

    public IActionResult SachMoi()
    {
        var site = $"{Request.Scheme}://{Request.Host}";
        var rss = _xml.Transform(_xml.QueryCatalog(), "SachMoi_RSS.xslt", ("site", site));
        return Content(rss, "application/rss+xml; charset=utf-8");
    }
}

using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using System.Xml.XPath;
using System.Xml.Xsl;
using Microsoft.AspNetCore.Html;
using NhaSach.Infrastructure;

namespace NhaSach.Services;

/// <summary>
/// Xử lý XML dùng chung: kiểm tra XSD, biến đổi XSLT, truy vấn XPath,
/// xuất CSDL → XML (thủ tục sp_XuatNhaSachXML), thêm/sửa/xóa trên file XML bằng LINQ to XML và cập nhật ngược vào CSDL.
/// </summary>
public partial class XmlService
{
    private readonly Db _db;
    private readonly string _data;

    public XmlService(Db db, IWebHostEnvironment env)
    {
        _db = db;
        _data = Path.Combine(env.ContentRootPath, "Data");
    }

    public string ExportPath => Path.Combine(_data, "Export", "NhaSach.xml");
    public string SchemaPath(string xsd) => Path.Combine(_data, "Schemas", xsd);
    public string SamplePath(string name) => Path.Combine(_data, "Samples", name);
    public static readonly string[] Schemas = { "NhaSach.xsd", "DonHang.xsd", "PhieuNhap.xsd" };

    // =================================================================
    // KIỂM TRA HỢP LỆ (XSD)
    // =================================================================
    /// <summary>Kiểm tra chuỗi XML theo lược đồ; trả về danh sách lỗi kèm số dòng (rỗng = hợp lệ).</summary>
    public List<string> Validate(string xml, string xsdName)
    {
        var errors = new List<string>();
        var settings = new XmlReaderSettings { ValidationType = ValidationType.Schema, DtdProcessing = DtdProcessing.Prohibit };
        settings.Schemas.Add(null, SchemaPath(xsdName));
        settings.ValidationEventHandler += (_, e) =>
            errors.Add($"Dòng {e.Exception.LineNumber}: {e.Message}");
        try
        {
            using var reader = XmlReader.Create(new StringReader(xml), settings);
            while (reader.Read())
            {
            }
        }
        catch (XmlException ex)
        {
            errors.Add($"Dòng {ex.LineNumber}: XML sai cú pháp – {ex.Message}");
        }
        return errors;
    }

    // =================================================================
    // XSLT
    // =================================================================
    public string Transform(XDocument doc, string xsltName, params (string Name, string Value)[] args)
    {
        var xslt = new XslCompiledTransform();
        xslt.Load(Path.Combine(_data, "Xslt", xsltName));
        var list = new XsltArgumentList();
        foreach (var (n, v) in args)
        {
            list.AddParam(n, "", v);
        }
        // Ghi ra luồng byte theo cài đặt <xsl:output> (UTF-8) để khai báo encoding trong kết quả đúng với nội dung
        using var ms = new MemoryStream();
        using (var w = XmlWriter.Create(ms, xslt.OutputSettings))
        {
            xslt.Transform(doc.CreateReader(), list, w);
        }
        return new UTF8Encoding(false).GetString(ms.ToArray()).TrimStart('\uFEFF');
    }

    // =================================================================
    // CSDL → XML
    // =================================================================
    /// <summary>Gọi thủ tục sp_XuatNhaSachXML (FOR XML PATH) và trả về tài liệu XML (không ghi file).</summary>
    public XDocument QueryCatalog()
    {
        var xml = _db.Scalar("EXEC sp_XuatNhaSachXML") as string
                  ?? throw new InvalidOperationException("Thủ tục sp_XuatNhaSachXML không trả về dữ liệu.");
        return new XDocument(new XDeclaration("1.0", "utf-8", null), XElement.Parse(xml));
    }

    /// <summary>Xuất CSDL → XML và lưu ra Data/Export/NhaSach.xml.</summary>
    public XDocument ExportCatalog()
    {
        var doc = QueryCatalog();
        Directory.CreateDirectory(Path.GetDirectoryName(ExportPath)!);
        doc.Save(ExportPath);
        return doc;
    }

    /// <summary>File đã xuất gần nhất; chưa có thì xuất mới.</summary>
    public XDocument Catalog() => File.Exists(ExportPath) ? XDocument.Load(ExportPath) : ExportCatalog();

    public DateTime? ExportedAt => File.Exists(ExportPath) ? File.GetLastWriteTime(ExportPath) : null;

    // =================================================================
    // XPATH
    // =================================================================
    /// <summary>Chạy biểu thức XPath 1.0, trả về danh sách kết quả dạng chuỗi.</summary>
    public (List<string> Items, string? Error) XPath(XDocument doc, string expr)
    {
        try
        {
            var result = doc.XPathEvaluate(expr);
            var items = result switch
            {
                IEnumerable<object> nodes => nodes.Select(n => n switch
                {
                    XElement e when !e.HasElements => $"<{e.Name}> {e.Value}",
                    XElement e => e.ToString(),
                    XAttribute a => $"@{a.Name} = \"{a.Value}\"",
                    XText t => t.Value,
                    _ => n.ToString() ?? "",
                }).ToList(),
                double d => new List<string> { d.ToString(System.Globalization.CultureInfo.InvariantCulture) },
                _ => new List<string> { Convert.ToString(result, System.Globalization.CultureInfo.InvariantCulture) ?? "" },
            };
            return (items, null);
        }
        catch (XPathException ex)
        {
            return (new(), "Biểu thức XPath không hợp lệ: " + ex.Message);
        }
    }

    // =================================================================
    // LINQ TO XML: sửa, xóa trên file đã xuất, rồi cập nhật ngược vào CSDL
    // =================================================================
    public List<XElement> XmlProducts(string? q)
    {
        var doc = Catalog();
        var kw = Text.Plain(q);
        return doc.Descendants("SanPham")
            .Where(sp => kw == "" || Text.Plain((string?)sp.Element("TenSP")).Contains(kw) || ((string?)sp.Attribute("MaSP") ?? "").Equals(q, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    public string? XmlUpdate(string maSP, decimal price, string status)
    {
        if (price < 0 || status is not ("DangBan" or "NgungBan"))
        {
            return "Giá hoặc trạng thái không hợp lệ.";
        }
        var doc = Catalog();
        var sp = doc.Descendants("SanPham").FirstOrDefault(x => (string?)x.Attribute("MaSP") == maSP);
        if (sp == null)
        {
            return "Không có sản phẩm trong file XML.";
        }
        sp.SetElementValue("GiaBan", price.ToString("0"));
        sp.SetAttributeValue("TrangThai", status);
        return SaveChecked(doc);
    }

    public string? XmlDelete(string maSP)
    {
        var doc = Catalog();
        var sp = doc.Descendants("SanPham").FirstOrDefault(x => (string?)x.Attribute("MaSP") == maSP);
        if (sp == null)
        {
            return "Không có sản phẩm trong file XML.";
        }
        sp.Remove();
        return SaveChecked(doc);
    }

    /// <summary>Chỉ ghi file khi vẫn hợp lệ theo NhaSach.xsd.</summary>
    private string? SaveChecked(XDocument doc)
    {
        var errors = Validate(doc.ToString(), "NhaSach.xsd");
        if (errors.Count > 0)
        {
            return "Thay đổi làm file không còn hợp lệ: " + errors[0];
        }
        doc.Save(ExportPath);
        return null;
    }

    /// <summary>
    /// Cập nhật CSDL từ file XML: với mỗi SanPham trong file, ghi GiaBan và TrangThai vào bảng SanPham.
    /// Sản phẩm bị xóa khỏi file không bị xóa trong CSDL (chỉ báo lại).
    /// </summary>
    public (int Updated, List<string> Notes) SyncToDatabase()
    {
        var doc = Catalog();
        var errors = Validate(doc.ToString(), "NhaSach.xsd");
        if (errors.Count > 0)
        {
            return (0, errors);
        }
        var notes = new List<string>();
        var inFile = doc.Descendants("SanPham").ToList();
        var updated = _db.Tx(s =>
        {
            int n = 0;
            foreach (var sp in inFile)
            {
                n += s.Exec("UPDATE SanPham SET GiaBan = @gia, TrangThai = @tt WHERE MaSP = @id AND (GiaBan <> @gia OR TrangThai <> @tt)",
                    ("gia", decimal.Parse(sp.Element("GiaBan")!.Value, System.Globalization.CultureInfo.InvariantCulture)),
                    ("tt", (string?)sp.Attribute("TrangThai") ?? "DangBan"), ("id", (string)sp.Attribute("MaSP")!));
            }
            return n;
        });
        var ids = inFile.Select(x => (string)x.Attribute("MaSP")!).ToHashSet();
        var missing = _db.Query("SELECT MaSP, TenSP FROM SanPham WHERE TrangThai = N'DangBan'")
            .Where(r => !ids.Contains(r.S("MaSP"))).Select(r => $"{r.S("MaSP")} – {r.S("TenSP")}").ToList();
        if (missing.Count > 0)
        {
            notes.Add("Không có trong file (giữ nguyên trong CSDL): " + string.Join("; ", missing));
        }
        return (updated, notes);
    }

    // =================================================================
    // HIỂN THỊ: tô màu cú pháp XML
    // =================================================================
    public static IHtmlContent Highlight(string xml, int maxChars = 80000)
    {
        if (xml.Length > maxChars)
        {
            xml = xml[..maxChars] + "\n<!-- ... (đã cắt bớt để hiển thị) ... -->";
        }
        var s = WebUtility.HtmlEncode(xml);
        s = CommentRx().Replace(s, m => $"<span class=\"c\">{m.Value}</span>");
        s = TagRx().Replace(s, m =>
        {
            var inner = AttrRx().Replace(m.Groups[2].Value,
                a => $" <span class=\"a\">{a.Groups[1].Value}</span>=<span class=\"v\">{a.Groups[2].Value}</span>");
            return $"<span class=\"t\">{m.Groups[1].Value}</span>{inner}<span class=\"t\">{m.Groups[3].Value}</span>";
        });
        return new HtmlString(s);
    }

    [GeneratedRegex(@"&lt;!--.*?--&gt;", RegexOptions.Singleline)]
    private static partial Regex CommentRx();

    [GeneratedRegex(@"(&lt;[/?]?[\w:.-]+)((?:\s+[\w:.-]+=&quot;.*?&quot;)*)\s*(/?\??&gt;)")]
    private static partial Regex TagRx();

    [GeneratedRegex(@"\s+([\w:.-]+)=(&quot;.*?&quot;)")]
    private static partial Regex AttrRx();
}

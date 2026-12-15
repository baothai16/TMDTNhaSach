using System.Xml.Linq;
using NhaSach.Infrastructure;
using NhaSach.Models;

namespace NhaSach.Services;

/// <summary>Module 6: thư viện e-book – đọc thử, đọc online, lưu tiến độ, tải về có giới hạn.</summary>
public class LibraryService
{
    private readonly Db _db;
    private readonly IWebHostEnvironment _env;
    private readonly XmlService _xml;

    public LibraryService(Db db, IWebHostEnvironment env, XmlService xml)
    {
        _db = db;
        _env = env;
        _xml = xml;
    }

    private const string ItemSql = @"
        SELECT tv.MaTV, tv.MaSP, tv.MaDH, tv.NgayCap, tv.SoLanTai, tv.TrangDocCuoi, tv.TrangThai,
               sp.TenSP, sp.MaDM, sp.HinhAnh, s.TacGia, e.DinhDang, e.ChoPhepTai, e.SoThietBiToiDa
        FROM ThuVienSo tv
        JOIN SanPham sp ON sp.MaSP = tv.MaSP
        JOIN ThongTinEBook e ON e.MaSP = tv.MaSP
        LEFT JOIN ThongTinSach s ON s.MaSP = tv.MaSP";

    private static LibraryItem Map(Row r) => new()
    {
        MaTV = r.S("MaTV"), MaSP = r.S("MaSP"), MaDH = r.S("MaDH"), NgayCap = r.T("NgayCap"), SoLanTai = r.I("SoLanTai"),
        TrangDocCuoi = r.I("TrangDocCuoi"), TrangThai = r.S("TrangThai"), TenSP = r.S("TenSP"), MaDM = r.S("MaDM"),
        HinhAnh = r.Sn("HinhAnh"), TacGia = r.Sn("TacGia"), DinhDang = r.S("DinhDang"), ChoPhepTai = r.B("ChoPhepTai"),
        SoThietBiToiDa = r.I("SoThietBiToiDa"),
    };

    public List<LibraryItem> Items(string maKH) =>
        _db.Query(ItemSql + " WHERE tv.MaKH = @kh ORDER BY tv.NgayCap DESC", ("kh", maKH)).Select(Map).ToList();

    /// <summary>Bản ghi còn hiệu lực của khách với e-book (null nếu chưa sở hữu).</summary>
    public LibraryItem? Item(string maKH, string maSP) =>
        _db.Query(ItemSql + " WHERE tv.MaKH = @kh AND tv.MaSP = @sp AND tv.TrangThai = N'ConHieuLuc'", ("kh", maKH), ("sp", maSP))
           .Select(Map).FirstOrDefault();

    /// <summary>Đọc nội dung e-book (file XML trong thư mục Data): danh sách trang, mỗi trang nhiều đoạn văn.</summary>
    public List<List<string>> Pages(string maSP)
    {
        var file = _db.Scalar("SELECT DuongDanFile FROM ThongTinEBook WHERE MaSP = @sp", ("sp", maSP)) as string;
        var path = file == null ? null : Path.Combine(_env.ContentRootPath, "Data", file);
        if (path == null || !File.Exists(path))
        {
            return new();
        }
        return XDocument.Load(path).Root!.Elements("Trang")
            .OrderBy(t => (int?)t.Attribute("So") ?? 0)
            .Select(t => t.Elements("DoanVan").Select(d => d.Value).ToList())
            .ToList();
    }

    public void SaveProgress(string maTV, int page) =>
        _db.Exec("UPDATE ThuVienSo SET TrangDocCuoi = @p WHERE MaTV = @id", ("p", page), ("id", maTV));

    /// <summary>Tải về: chuyển XML nội dung sang HTML bằng EBook_HTML.xslt, tăng số lần tải.</summary>
    public (string? Html, string? Error) Download(LibraryItem item, string buyer)
    {
        if (!item.ChoPhepTai)
        {
            return (null, "E-book này chỉ cho đọc online.");
        }
        if (item.SoLanTai >= item.SoThietBiToiDa)
        {
            return (null, $"Bạn đã tải {item.SoLanTai}/{item.SoThietBiToiDa} lần, hết lượt tải cho e-book này.");
        }
        var path = Path.Combine(_env.ContentRootPath, "Data", "EBooks", item.MaSP + ".xml");
        if (!File.Exists(path))
        {
            return (null, "Chưa có tệp nội dung cho e-book này.");
        }
        var html = _xml.Transform(XDocument.Load(path), "EBook_HTML.xslt", ("nguoiMua", buyer));
        _db.Exec("UPDATE ThuVienSo SET SoLanTai = SoLanTai + 1 WHERE MaTV = @id", ("id", item.MaTV));
        return (html, null);
    }
}

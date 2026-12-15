using System.Text.RegularExpressions;
using System.Xml.Linq;
using NhaSach.Infrastructure;
using NhaSach.Models;

namespace NhaSach.Services;

/// <summary>Module 3: nhà cung cấp, phiếu nhập (lập tay hoặc từ file XML), tồn kho.</summary>
public class InventoryService
{
    private readonly Db _db;
    private readonly XmlService _xml;

    public InventoryService(Db db, XmlService xml)
    {
        _db = db;
        _xml = xml;
    }

    // ---------------------------------------------------------------
    // Nhà cung cấp
    // ---------------------------------------------------------------
    public List<Supplier> Suppliers() =>
        _db.Query(@"SELECT n.MaNCC, n.TenNCC, n.DiaChi, n.SDT, n.Email,
                           (SELECT COUNT(*) FROM PhieuNhap p WHERE p.MaNCC = n.MaNCC) AS SoPhieu
                    FROM NhaCungCap n ORDER BY n.MaNCC")
           .Select(r => new Supplier
           {
               MaNCC = r.S("MaNCC"), TenNCC = r.S("TenNCC"), DiaChi = r.Sn("DiaChi"), SDT = r.S("SDT"),
               Email = r.Sn("Email"), SoPhieu = r.I("SoPhieu"),
           }).ToList();

    public Supplier? Supplier(string id) => Suppliers().FirstOrDefault(s => s.MaNCC == id);

    public List<string> ValidateSupplier(Supplier s)
    {
        var e = new List<string>();
        if (string.IsNullOrWhiteSpace(s.TenNCC))
        {
            e.Add("Nhập tên nhà cung cấp.");
        }
        if (!Regex.IsMatch(s.SDT ?? "", @"^0\d{9}$"))
        {
            e.Add("Số điện thoại gồm 10 chữ số, bắt đầu bằng 0.");
        }
        return e;
    }

    public string SaveSupplier(Supplier n, bool isNew)
    {
        if (isNew)
        {
            return _db.Tx(s =>
            {
                var id = s.NextId("NhaCungCap", "MaNCC", "NCC", 2);
                s.Exec("INSERT INTO NhaCungCap (MaNCC, TenNCC, DiaChi, SDT, Email) VALUES (@id, @ten, @dc, @sdt, @mail)",
                    ("id", id), ("ten", n.TenNCC.Trim()), ("dc", n.DiaChi), ("sdt", n.SDT.Trim()), ("mail", n.Email));
                return id;
            });
        }
        _db.Exec("UPDATE NhaCungCap SET TenNCC = @ten, DiaChi = @dc, SDT = @sdt, Email = @mail WHERE MaNCC = @id",
            ("id", n.MaNCC), ("ten", n.TenNCC.Trim()), ("dc", n.DiaChi), ("sdt", n.SDT.Trim()), ("mail", n.Email));
        return n.MaNCC;
    }

    public string? DeleteSupplier(string id)
    {
        if (_db.Count("SELECT COUNT(*) FROM PhieuNhap WHERE MaNCC = @id", ("id", id)) > 0)
        {
            return "Nhà cung cấp đã có phiếu nhập nên không xóa được.";
        }
        _db.Exec("DELETE FROM NhaCungCap WHERE MaNCC = @id", ("id", id));
        return null;
    }

    // ---------------------------------------------------------------
    // Phiếu nhập
    // ---------------------------------------------------------------
    public List<Receipt> Receipts() =>
        _db.Query(@"SELECT p.MaPN, p.MaNCC, n.TenNCC, p.MaNV, nv.HoTen AS TenNV, p.NgayNhap, p.NguonNhap, p.TongTien
                    FROM PhieuNhap p JOIN NhaCungCap n ON n.MaNCC = p.MaNCC JOIN NhanVien nv ON nv.MaNV = p.MaNV
                    ORDER BY p.NgayNhap DESC, p.MaPN DESC")
           .Select(MapReceipt).ToList();

    private static Receipt MapReceipt(Row r) => new()
    {
        MaPN = r.S("MaPN"), MaNCC = r.S("MaNCC"), TenNCC = r.S("TenNCC"), MaNV = r.S("MaNV"), TenNV = r.S("TenNV"),
        NgayNhap = r.T("NgayNhap"), NguonNhap = r.S("NguonNhap"), TongTien = r.M("TongTien"),
    };

    public Receipt? Receipt(string id)
    {
        var rc = Receipts().FirstOrDefault(x => x.MaPN == id);
        if (rc == null)
        {
            return null;
        }
        rc.Lines = _db.Query(@"SELECT ct.MaSP, sp.TenSP, ct.SoLuong, ct.DonGiaNhap
                               FROM ChiTietPhieuNhap ct JOIN SanPham sp ON sp.MaSP = ct.MaSP
                               WHERE ct.MaPN = @id ORDER BY ct.MaCTPN", ("id", id))
            .Select(r => new ReceiptLine { MaSP = r.S("MaSP"), TenSP = r.S("TenSP"), SoLuong = r.I("SoLuong"), DonGiaNhap = r.M("DonGiaNhap") })
            .ToList();
        return rc;
    }

    /// <summary>Lập phiếu nhập thủ công: ghi phiếu, chi tiết và cộng tồn kho trong một giao dịch.</summary>
    public (string? Id, List<string> Errors) CreateReceipt(string maNCC, string maNV, List<ReceiptLine> lines)
    {
        var e = new List<string>();
        lines = lines.Where(l => !string.IsNullOrWhiteSpace(l.MaSP)).ToList();
        if (Supplier(maNCC) == null)
        {
            e.Add("Chọn nhà cung cấp.");
        }
        if (lines.Count == 0)
        {
            e.Add("Phiếu nhập cần ít nhất một dòng hàng.");
        }
        if (lines.GroupBy(l => l.MaSP).Any(g => g.Count() > 1))
        {
            e.Add("Mỗi sản phẩm chỉ nhập một dòng trong phiếu.");
        }
        foreach (var l in lines)
        {
            var loai = _db.Scalar("SELECT LoaiSP FROM SanPham WHERE MaSP = @id", ("id", l.MaSP)) as string;
            if (loai == null)
            {
                e.Add($"Không có sản phẩm {l.MaSP}.");
            }
            else if (loai == "EBook")
            {
                e.Add($"{l.MaSP} là e-book, không nhập kho.");
            }
            if (l.SoLuong <= 0 || l.DonGiaNhap <= 0)
            {
                e.Add($"{l.MaSP}: số lượng và đơn giá nhập phải lớn hơn 0.");
            }
        }
        if (e.Count > 0)
        {
            return (null, e);
        }
        var id = _db.Tx(s =>
        {
            var pn = s.NextId("PhieuNhap", "MaPN", "PN", 3);
            s.Exec(@"INSERT INTO PhieuNhap (MaPN, MaNCC, MaNV, NgayNhap, NguonNhap, TongTien)
                     VALUES (@pn, @ncc, @nv, @ngay, N'ThuCong', @tong)",
                ("pn", pn), ("ncc", maNCC), ("nv", maNV), ("ngay", DateTime.Now), ("tong", lines.Sum(l => l.ThanhTien)));
            foreach (var l in lines)
            {
                s.Exec(@"INSERT INTO ChiTietPhieuNhap (MaCTPN, MaPN, MaSP, SoLuong, DonGiaNhap) VALUES (@ct, @pn, @sp, @sl, @gia)",
                    ("ct", s.NextId("ChiTietPhieuNhap", "MaCTPN", "CTPN", 6)), ("pn", pn), ("sp", l.MaSP), ("sl", l.SoLuong),
                    ("gia", l.DonGiaNhap));
                s.Exec("UPDATE SanPham SET SoLuongTon = COALESCE(SoLuongTon, 0) + @sl WHERE MaSP = @sp", ("sl", l.SoLuong), ("sp", l.MaSP));
            }
            return pn;
        });
        return (id, e);
    }

    /// <summary>
    /// Nhập phiếu từ file XML của nhà cung cấp:
    /// 1) kiểm tra theo PhieuNhap.xsd, 2) kiểm tra dữ liệu với CSDL, 3) gọi thủ tục sp_NhapPhieuTuXML.
    /// </summary>
    public (string? Id, List<string> Errors) ImportXml(string xmlText, string maNV)
    {
        var errors = _xml.Validate(xmlText, "PhieuNhap.xsd");
        if (errors.Count > 0)
        {
            return (null, errors);
        }
        var doc = XDocument.Parse(xmlText);
        var root = doc.Root!;
        var maPN = (string?)root.Attribute("MaPN") ?? "";
        var maNCC = (string?)root.Element("NhaCungCap")?.Attribute("MaNCC") ?? "";
        if (_db.Count("SELECT COUNT(*) FROM PhieuNhap WHERE MaPN = @id", ("id", maPN)) > 0)
        {
            errors.Add($"Mã phiếu {maPN} đã tồn tại trong CSDL (file đã được nhập trước đó?).");
        }
        if (maPN.Length > 10)
        {
            errors.Add("Mã phiếu dài quá 10 ký tự.");
        }
        if (Supplier(maNCC) == null)
        {
            errors.Add($"Nhà cung cấp {maNCC} chưa có trong CSDL.");
        }
        foreach (var ma in root.Elements("DongNhap").Select(d => (string?)d.Element("MaSP") ?? ""))
        {
            var loai = _db.Scalar("SELECT LoaiSP FROM SanPham WHERE MaSP = @id", ("id", ma)) as string;
            if (loai == null)
            {
                errors.Add($"Sản phẩm {ma} chưa có trong CSDL.");
            }
            else if (loai == "EBook")
            {
                errors.Add($"{ma} là e-book, không nhập kho.");
            }
        }
        if (errors.Count > 0)
        {
            return (null, errors);
        }
        _db.Exec("EXEC sp_NhapPhieuTuXML @xml, @nv", ("xml", doc.ToString(SaveOptions.DisableFormatting)), ("nv", maNV));
        return (maPN, errors);
    }

    /// <summary>Số sản phẩm vật lý có tồn dưới 10.</summary>
    public int LowStockCount() =>
        _db.Count("SELECT COUNT(*) FROM SanPham WHERE LoaiSP <> N'EBook' AND TrangThai = N'DangBan' AND SoLuongTon < 10");
}

using NhaSach.Infrastructure;
using NhaSach.Models;

namespace NhaSach.Services;

/// <summary>Module 2: danh mục nhiều cấp, sản phẩm (sách in, truyện tranh, e-book, vật phẩm), đánh giá.</summary>
public class CatalogService
{
    private readonly Db _db;
    private readonly IWebHostEnvironment _env;

    public CatalogService(Db db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    // =================================================================
    // DANH MỤC
    // =================================================================
    public List<Category> Categories(bool visibleOnly = false) =>
        _db.Query(@"SELECT dm.MaDM, dm.MaDMCha, dm.TenDM, dm.MoTa, dm.TrangThai, cha.TenDM AS TenDMCha,
                           (SELECT COUNT(*) FROM SanPham sp WHERE sp.MaDM = dm.MaDM) AS SoSP
                    FROM DanhMuc dm
                    LEFT JOIN DanhMuc cha ON cha.MaDM = dm.MaDMCha
                    WHERE (@all = 1 OR dm.TrangThai = N'HienThi')
                    ORDER BY dm.MaDM", ("all", visibleOnly ? 0 : 1))
           .Select(r => new Category
           {
               MaDM = r.S("MaDM"), MaDMCha = r.Sn("MaDMCha"), TenDM = r.S("TenDM"), MoTa = r.Sn("MoTa"),
               TrangThai = r.S("TrangThai"), TenDMCha = r.Sn("TenDMCha"), SoSP = r.I("SoSP"),
           }).ToList();

    public Category? Category(string id) => Categories().FirstOrDefault(c => c.MaDM == id);

    public List<string> ValidateCategory(Category c, bool isNew)
    {
        var err = new List<string>();
        if (string.IsNullOrWhiteSpace(c.TenDM))
        {
            err.Add("Nhập tên danh mục.");
        }
        if (!string.IsNullOrEmpty(c.MaDMCha))
        {
            var parent = Category(c.MaDMCha);
            if (parent == null)
            {
                err.Add("Danh mục cha không tồn tại.");
            }
            else if (parent.MaDMCha != null)
            {
                err.Add("Chỉ hỗ trợ 2 cấp: danh mục cha phải là danh mục cấp 1.");
            }
            else if (!isNew && c.MaDMCha == c.MaDM)
            {
                err.Add("Danh mục không thể là cha của chính nó.");
            }
            if (!isNew && _db.Count("SELECT COUNT(*) FROM DanhMuc WHERE MaDMCha = @id", ("id", c.MaDM)) > 0)
            {
                err.Add("Danh mục này đang có danh mục con nên phải là cấp 1.");
            }
        }
        return err;
    }

    public string SaveCategory(Category c, bool isNew)
    {
        var parent = string.IsNullOrEmpty(c.MaDMCha) ? null : c.MaDMCha;
        if (isNew)
        {
            return _db.Tx(s =>
            {
                var id = s.NextId("DanhMuc", "MaDM", "DM", 2);
                s.Exec("INSERT INTO DanhMuc (MaDM, MaDMCha, TenDM, MoTa, TrangThai) VALUES (@id, @cha, @ten, @mota, @tt)",
                    ("id", id), ("cha", parent), ("ten", c.TenDM.Trim()), ("mota", c.MoTa), ("tt", c.TrangThai));
                return id;
            });
        }
        _db.Exec("UPDATE DanhMuc SET MaDMCha = @cha, TenDM = @ten, MoTa = @mota, TrangThai = @tt WHERE MaDM = @id",
            ("id", c.MaDM), ("cha", parent), ("ten", c.TenDM.Trim()), ("mota", c.MoTa), ("tt", c.TrangThai));
        return c.MaDM;
    }

    /// <summary>Trả về thông báo lỗi nếu không xóa được, null nếu đã xóa.</summary>
    public string? DeleteCategory(string id)
    {
        if (_db.Count("SELECT COUNT(*) FROM DanhMuc WHERE MaDMCha = @id", ("id", id)) > 0)
        {
            return "Danh mục còn danh mục con, hãy xóa hoặc chuyển danh mục con trước.";
        }
        if (_db.Count("SELECT COUNT(*) FROM SanPham WHERE MaDM = @id", ("id", id)) > 0)
        {
            return "Danh mục còn sản phẩm. Có thể chuyển sang trạng thái Ẩn thay vì xóa.";
        }
        _db.Exec("DELETE FROM DanhMuc WHERE MaDM = @id", ("id", id));
        return null;
    }

    // =================================================================
    // SẢN PHẨM
    // =================================================================
    private const string ProductSql = @"
        SELECT sp.MaSP, sp.MaDM, dm.TenDM, sp.TenSP, sp.LoaiSP, sp.GiaBan, sp.SoLuongTon, sp.HinhAnh, sp.MoTa,
               sp.TrangThai, sp.NgayTao,
               s.ISBN, s.TacGia, s.DichGia, s.NhaXuatBan, s.NamXuatBan, s.SoTrang, s.NgonNgu, s.LoaiBia,
               e.DinhDang, e.DungLuongMB, e.DuongDanFile, e.SoTrangDocThu, e.SoThietBiToiDa, e.ChoPhepTai,
               v.ThuongHieu, v.ChatLieu, v.KichThuoc, v.XuatXu,
               (SELECT AVG(CAST(g.SoSao AS DECIMAL(4,2))) FROM DanhGia g WHERE g.MaSP = sp.MaSP) AS SaoTB,
               (SELECT COUNT(*) FROM DanhGia g WHERE g.MaSP = sp.MaSP) AS SoDG
        FROM SanPham sp
        JOIN DanhMuc dm ON dm.MaDM = sp.MaDM
        LEFT JOIN ThongTinSach s ON s.MaSP = sp.MaSP
        LEFT JOIN ThongTinEBook e ON e.MaSP = sp.MaSP
        LEFT JOIN ThongTinVatPham v ON v.MaSP = sp.MaSP";

    private static Product Map(Row r) => new()
    {
        MaSP = r.S("MaSP"), MaDM = r.S("MaDM"), TenDM = r.S("TenDM"), TenSP = r.S("TenSP"), LoaiSP = r.S("LoaiSP"),
        GiaBan = r.M("GiaBan"), SoLuongTon = r.In("SoLuongTon"), HinhAnh = r.Sn("HinhAnh"), MoTa = r.Sn("MoTa"),
        TrangThai = r.S("TrangThai"), NgayTao = r.T("NgayTao"),
        ISBN = r.Sn("ISBN"), TacGia = r.Sn("TacGia"), DichGia = r.Sn("DichGia"), NhaXuatBan = r.Sn("NhaXuatBan"),
        NamXuatBan = r.In("NamXuatBan"), SoTrang = r.In("SoTrang"), NgonNgu = r.Sn("NgonNgu"), LoaiBia = r.Sn("LoaiBia"),
        DinhDang = r.Sn("DinhDang"), DungLuongMB = r.Mn("DungLuongMB"), DuongDanFile = r.Sn("DuongDanFile"),
        SoTrangDocThu = r.In("SoTrangDocThu"), SoThietBiToiDa = r.In("SoThietBiToiDa"), ChoPhepTai = r.B("ChoPhepTai"),
        ThuongHieu = r.Sn("ThuongHieu"), ChatLieu = r.Sn("ChatLieu"), KichThuoc = r.Sn("KichThuoc"), XuatXu = r.Sn("XuatXu"),
        SaoTB = r.M("SaoTB"), SoDG = r.I("SoDG"),
    };

    public Product? Product(string id) =>
        _db.Query(ProductSql + " WHERE sp.MaSP = @id", ("id", id)).Select(Map).FirstOrDefault();

    /// <summary>
    /// Tìm sản phẩm theo bộ lọc. publicOnly = true: chỉ sản phẩm đang bán, thuộc danh mục đang hiển thị.
    /// dm: lọc theo danh mục, bao gồm cả danh mục con.
    /// </summary>
    public List<Product> Search(string? q = null, string? loai = null, string? dm = null, string? sort = null,
        bool publicOnly = true, int? top = null, bool lowStock = false)
    {
        var where = new List<string>();
        var ps = new List<(string, object?)>();
        if (publicOnly)
        {
            where.Add("sp.TrangThai = N'DangBan' AND dm.TrangThai = N'HienThi'");
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            where.Add("(sp.TenSP LIKE @q OR s.TacGia LIKE @q OR s.NhaXuatBan LIKE @q OR v.ThuongHieu LIKE @q OR sp.MaSP = @code)");
            ps.Add(("q", "%" + q.Trim() + "%"));
            ps.Add(("code", q.Trim().ToUpperInvariant()));
        }
        if (!string.IsNullOrEmpty(loai))
        {
            where.Add("sp.LoaiSP = @loai");
            ps.Add(("loai", loai));
        }
        if (!string.IsNullOrEmpty(dm))
        {
            where.Add("(sp.MaDM = @dm OR dm.MaDMCha = @dm)");
            ps.Add(("dm", dm));
        }
        if (lowStock)
        {
            where.Add("sp.LoaiSP <> N'EBook' AND sp.SoLuongTon < 10");
        }
        var order = sort switch
        {
            "gia-tang" => "sp.GiaBan, sp.MaSP",
            "gia-giam" => "sp.GiaBan DESC, sp.MaSP",
            "ten" => "sp.TenSP",
            "ma" => "sp.MaSP",
            "ton" => "sp.SoLuongTon, sp.MaSP",
            _ => "sp.NgayTao DESC, sp.MaSP DESC",
        };
        var sql = (top.HasValue ? ProductSql.Replace("SELECT sp.MaSP", $"SELECT TOP ({top.Value}) sp.MaSP") : ProductSql)
                  + (where.Count > 0 ? " WHERE " + string.Join(" AND ", where) : "")
                  + " ORDER BY " + order;
        return _db.Query(sql, ps.ToArray()).Select(Map).ToList();
    }

    public List<string> Validate(Product p, bool isNew)
    {
        var e = new List<string>();
        void Need(string? v, string label)
        {
            if (string.IsNullOrWhiteSpace(v))
            {
                e.Add("Nhập " + label + ".");
            }
        }
        Need(p.TenSP, "tên sản phẩm");
        if (p.GiaBan < 0)
        {
            e.Add("Giá bán không được âm.");
        }
        if (Category(p.MaDM) == null)
        {
            e.Add("Chọn danh mục.");
        }
        if (p.LoaiSP is not ("SachIn" or "EBook" or "VatPham"))
        {
            e.Add("Loại sản phẩm không hợp lệ.");
        }
        if (p.LoaiSP != "VatPham")
        {
            Need(p.ISBN, "ISBN");
            Need(p.TacGia, "tác giả");
            Need(p.NhaXuatBan, "nhà xuất bản");
            Need(p.NgonNgu, "ngôn ngữ");
            if (p.NamXuatBan is null or < 1900 or > 2100)
            {
                e.Add("Năm xuất bản không hợp lệ.");
            }
            if (p.SoTrang is null or < 1)
            {
                e.Add("Số trang phải lớn hơn 0.");
            }
            var dup = _db.Count("SELECT COUNT(*) FROM ThongTinSach WHERE ISBN = @isbn AND MaSP <> @id",
                ("isbn", p.ISBN?.Trim()), ("id", p.MaSP));
            if (dup > 0)
            {
                e.Add("ISBN đã được dùng cho sản phẩm khác.");
            }
        }
        if (p.LoaiSP == "SachIn" && p.LoaiBia is not ("BiaMem" or "BiaCung"))
        {
            e.Add("Chọn loại bìa.");
        }
        if (p.LoaiSP == "EBook")
        {
            if (p.DinhDang is not ("PDF" or "EPUB"))
            {
                e.Add("Chọn định dạng e-book.");
            }
            if (p.DungLuongMB is null or <= 0)
            {
                e.Add("Dung lượng tệp phải lớn hơn 0.");
            }
            if (p.SoTrangDocThu is null or < 0)
            {
                e.Add("Số trang đọc thử không hợp lệ.");
            }
            if (p.SoThietBiToiDa is null or < 1)
            {
                e.Add("Số thiết bị tối đa phải từ 1 trở lên.");
            }
        }
        if (p.LoaiSP == "VatPham")
        {
            Need(p.ThuongHieu, "thương hiệu");
            Need(p.ChatLieu, "chất liệu");
            Need(p.KichThuoc, "kích thước");
            Need(p.XuatXu, "xuất xứ");
        }
        if (isNew && p.LoaiSP != "EBook" && p.SoLuongTon is < 0)
        {
            e.Add("Tồn kho ban đầu không được âm.");
        }
        return e;
    }

    /// <summary>Thêm hoặc sửa sản phẩm cùng bảng thông tin riêng trong một giao dịch. Loại sản phẩm không đổi khi sửa.</summary>
    public string Save(Product p, bool isNew)
    {
        return _db.Tx(s =>
        {
            if (isNew)
            {
                p.MaSP = s.NextId("SanPham", "MaSP", "SP", 3);
                s.Exec(@"INSERT INTO SanPham (MaSP, MaDM, TenSP, LoaiSP, GiaBan, SoLuongTon, HinhAnh, MoTa, TrangThai, NgayTao)
                         VALUES (@id, @dm, @ten, @loai, @gia, @ton, @anh, @mota, @tt, @ngay)",
                    ("id", p.MaSP), ("dm", p.MaDM), ("ten", p.TenSP.Trim()), ("loai", p.LoaiSP), ("gia", p.GiaBan),
                    ("ton", p.LoaiSP == "EBook" ? null : p.SoLuongTon ?? 0), ("anh", p.HinhAnh), ("mota", p.MoTa),
                    ("tt", p.TrangThai), ("ngay", DateTime.Now));
            }
            else
            {
                s.Exec(@"UPDATE SanPham SET MaDM = @dm, TenSP = @ten, GiaBan = @gia, HinhAnh = @anh, MoTa = @mota,
                         TrangThai = @tt WHERE MaSP = @id",
                    ("id", p.MaSP), ("dm", p.MaDM), ("ten", p.TenSP.Trim()), ("gia", p.GiaBan), ("anh", p.HinhAnh),
                    ("mota", p.MoTa), ("tt", p.TrangThai));
                s.Exec("DELETE FROM ThongTinSach WHERE MaSP = @id", ("id", p.MaSP));
                s.Exec("DELETE FROM ThongTinEBook WHERE MaSP = @id", ("id", p.MaSP));
                s.Exec("DELETE FROM ThongTinVatPham WHERE MaSP = @id", ("id", p.MaSP));
            }

            if (p.LoaiSP != "VatPham")
            {
                s.Exec(@"INSERT INTO ThongTinSach (MaSP, ISBN, TacGia, DichGia, NhaXuatBan, NamXuatBan, SoTrang, NgonNgu, LoaiBia)
                         VALUES (@id, @isbn, @tg, @dg, @nxb, @nam, @trang, @nn, @bia)",
                    ("id", p.MaSP), ("isbn", p.ISBN?.Trim()), ("tg", p.TacGia?.Trim()), ("dg", Blank(p.DichGia)),
                    ("nxb", p.NhaXuatBan?.Trim()), ("nam", p.NamXuatBan), ("trang", p.SoTrang), ("nn", p.NgonNgu),
                    ("bia", p.LoaiSP == "SachIn" ? p.LoaiBia : null));
            }
            if (p.LoaiSP == "EBook")
            {
                s.Exec(@"INSERT INTO ThongTinEBook (MaSP, DinhDang, DungLuongMB, DuongDanFile, SoTrangDocThu, SoThietBiToiDa, ChoPhepTai)
                         VALUES (@id, @dd, @mb, @file, @docthu, @tb, @tai)",
                    ("id", p.MaSP), ("dd", p.DinhDang), ("mb", p.DungLuongMB), ("file", $"EBooks/{p.MaSP}.xml"),
                    ("docthu", p.SoTrangDocThu), ("tb", p.SoThietBiToiDa), ("tai", p.ChoPhepTai));
            }
            if (p.LoaiSP == "VatPham")
            {
                s.Exec(@"INSERT INTO ThongTinVatPham (MaSP, ThuongHieu, ChatLieu, KichThuoc, XuatXu)
                         VALUES (@id, @th, @cl, @kt, @xx)",
                    ("id", p.MaSP), ("th", p.ThuongHieu?.Trim()), ("cl", p.ChatLieu?.Trim()), ("kt", p.KichThuoc?.Trim()),
                    ("xx", p.XuatXu?.Trim()));
            }
            return p.MaSP;
        });
    }

    private static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    public void SetStatus(string id, string status) =>
        _db.Exec("UPDATE SanPham SET TrangThai = @tt WHERE MaSP = @id", ("id", id), ("tt", status));

    /// <summary>Chỉ xóa được sản phẩm chưa phát sinh giao dịch; trả về lý do nếu không xóa được.</summary>
    public string? Delete(string id)
    {
        var used = _db.Count(@"SELECT (SELECT COUNT(*) FROM ChiTietDonHang WHERE MaSP = @id)
                                    + (SELECT COUNT(*) FROM ChiTietPhieuNhap WHERE MaSP = @id)
                                    + (SELECT COUNT(*) FROM ThuVienSo WHERE MaSP = @id)", ("id", id));
        if (used > 0)
        {
            return "Sản phẩm đã có trong đơn hàng, phiếu nhập hoặc thư viện số nên không xóa được. Hãy chuyển sang Ngừng bán.";
        }
        _db.Tx(s =>
        {
            foreach (var t in new[] { "ChiTietGioHang", "YeuThich", "DanhGia", "ThongTinSach", "ThongTinEBook", "ThongTinVatPham", "SanPham" })
            {
                s.Exec($"DELETE FROM {t} WHERE MaSP = @id", ("id", id));
            }
        });
        return null;
    }

    /// <summary>Lưu ảnh sản phẩm vào wwwroot/uploads, trả về đường dẫn web.</summary>
    public async Task<string?> SaveImage(string maSP, IFormFile? file)
    {
        if (file == null || file.Length == 0)
        {
            return null;
        }
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext is not (".jpg" or ".jpeg" or ".png" or ".webp"))
        {
            throw new InvalidOperationException("Ảnh phải là .jpg, .png hoặc .webp.");
        }
        if (file.Length > 2 * 1024 * 1024)
        {
            throw new InvalidOperationException("Ảnh tối đa 2 MB.");
        }
        var dir = Path.Combine(_env.WebRootPath, "uploads");
        Directory.CreateDirectory(dir);
        foreach (var old in Directory.GetFiles(dir, maSP + ".*"))
        {
            File.Delete(old);
        }
        var name = maSP + ext;
        await using var fs = File.Create(Path.Combine(dir, name));
        await file.CopyToAsync(fs);
        var url = "/uploads/" + name;
        _db.Exec("UPDATE SanPham SET HinhAnh = @a WHERE MaSP = @id", ("a", url), ("id", maSP));
        return url;
    }

    // =================================================================
    // ĐÁNH GIÁ
    // =================================================================
    public List<Review> Reviews(string? maSP = null) =>
        _db.Query(@"SELECT g.MaDG, g.MaSP, sp.TenSP, kh.HoTen, g.SoSao, g.BinhLuan, g.NgayDanhGia
                    FROM DanhGia g JOIN KhachHang kh ON kh.MaKH = g.MaKH JOIN SanPham sp ON sp.MaSP = g.MaSP
                    WHERE (@sp IS NULL OR g.MaSP = @sp)
                    ORDER BY g.NgayDanhGia DESC", ("sp", maSP))
           .Select(r => new Review
           {
               MaDG = r.S("MaDG"), MaSP = r.S("MaSP"), TenSP = r.S("TenSP"), HoTen = r.S("HoTen"), SoSao = r.I("SoSao"),
               BinhLuan = r.Sn("BinhLuan"), NgayDanhGia = r.T("NgayDanhGia"),
           }).ToList();

    public void DeleteReview(string maDG) => _db.Exec("DELETE FROM DanhGia WHERE MaDG = @id", ("id", maDG));
}

using NhaSach.Infrastructure;
using NhaSach.Models;

namespace NhaSach.Services;

/// <summary>
/// Module 4: giỏ hàng tạm (khách vãng lai, theo mã phiên lưu trong cookie), giỏ hàng khách hàng và danh sách yêu thích.
/// </summary>
public class CartService
{
    private const string SessionCookie = "nhasach_phien";
    private readonly Db _db;
    private readonly IHttpContextAccessor _http;

    public CartService(Db db, IHttpContextAccessor http)
    {
        _db = db;
        _http = http;
    }

    private HttpContext Ctx => _http.HttpContext!;
    private string? MaKH => Ctx.User.KhId();

    /// <summary>Mã phiên của khách vãng lai; tạo mới khi cần ghi giỏ.</summary>
    private string? SessionId(bool create)
    {
        if (Ctx.Items[SessionCookie] is string created)
        {
            return created; // đã tạo trong request này, cookie chưa kịp gửi về trình duyệt
        }
        if (Ctx.Request.Cookies.TryGetValue(SessionCookie, out var id) && !string.IsNullOrEmpty(id))
        {
            return id;
        }
        if (!create)
        {
            return null;
        }
        id = Guid.NewGuid().ToString("N");
        Ctx.Items[SessionCookie] = id;
        Ctx.Response.Cookies.Append(SessionCookie, id, new CookieOptions
        {
            HttpOnly = true, IsEssential = true, Expires = DateTimeOffset.Now.AddDays(30), SameSite = SameSiteMode.Lax,
        });
        return id;
    }

    private string? FindCartId(DbSession s, bool create)
    {
        string? id;
        string? phien = null;
        if (MaKH != null)
        {
            id = s.Scalar("SELECT MaGH FROM GioHang WHERE MaKH = @kh", ("kh", MaKH)) as string;
        }
        else
        {
            phien = SessionId(create);
            id = phien == null ? null : s.Scalar("SELECT MaGH FROM GioHang WHERE MaPhien = @p AND MaKH IS NULL", ("p", phien)) as string;
        }
        if (id != null || !create)
        {
            return id;
        }
        id = s.NextId("GioHang", "MaGH", "GH", 6);
        s.Exec("INSERT INTO GioHang (MaGH, MaKH, MaPhien, NgayCapNhat) VALUES (@id, @kh, @p, @now)",
            ("id", id), ("kh", MaKH), ("p", phien), ("now", DateTime.Now));
        return id;
    }

    public Cart Get()
    {
        using var s = _db.Open();
        var cart = new Cart { MaGH = FindCartId(s, false) };
        if (cart.MaGH == null)
        {
            return cart;
        }
        cart.Lines = s.Query(@"SELECT ct.MaCTGH, ct.MaSP, ct.SoLuong, ct.DonGia, sp.TenSP, sp.LoaiSP, sp.MaDM, sp.HinhAnh,
                                      sp.GiaBan, sp.SoLuongTon, sp.TrangThai
                               FROM ChiTietGioHang ct JOIN SanPham sp ON sp.MaSP = ct.MaSP
                               WHERE ct.MaGH = @gh ORDER BY ct.MaCTGH", ("gh", cart.MaGH))
            .Select(r => new CartLine
            {
                MaCTGH = r.S("MaCTGH"), MaSP = r.S("MaSP"), SoLuong = r.I("SoLuong"), DonGia = r.M("DonGia"),
                TenSP = r.S("TenSP"), LoaiSP = r.S("LoaiSP"), MaDM = r.S("MaDM"), HinhAnh = r.Sn("HinhAnh"),
                GiaHienTai = r.M("GiaBan"), SoLuongTon = r.In("SoLuongTon"), TrangThai = r.S("TrangThai"),
            }).ToList();

        var owned = MaKH == null ? new HashSet<string>() :
            s.Query("SELECT MaSP FROM ThuVienSo WHERE MaKH = @kh AND TrangThai = N'ConHieuLuc'", ("kh", MaKH))
             .Select(r => r.S("MaSP")).ToHashSet();
        foreach (var l in cart.Lines)
        {
            l.Problem = l.TrangThai != "DangBan" ? "Sản phẩm đã ngừng bán"
                : l.IsEBook && owned.Contains(l.MaSP) ? "Bạn đã có e-book này trong thư viện"
                : !l.IsEBook && (l.SoLuongTon ?? 0) == 0 ? "Hết hàng"
                : !l.IsEBook && l.SoLuong > l.SoLuongTon ? $"Chỉ còn {l.SoLuongTon} sản phẩm"
                : null;
        }
        return cart;
    }

    public int Count()
    {
        using var s = _db.Open();
        var id = FindCartId(s, false);
        return id == null ? 0 : s.Count("SELECT COALESCE(SUM(SoLuong), 0) FROM ChiTietGioHang WHERE MaGH = @gh", ("gh", id));
    }

    /// <summary>Thêm vào giỏ. Trả về thông báo lỗi hoặc null.</summary>
    public string? Add(string maSP, int qty)
    {
        if (qty < 1)
        {
            qty = 1;
        }
        return _db.Tx(s =>
        {
            var sp = s.One("SELECT LoaiSP, GiaBan, SoLuongTon, TrangThai FROM SanPham WHERE MaSP = @id", ("id", maSP));
            if (sp == null || sp.S("TrangThai") != "DangBan")
            {
                return "Sản phẩm không còn bán.";
            }
            var ebook = sp.S("LoaiSP") == "EBook";
            if (ebook && MaKH != null && s.Count(@"SELECT COUNT(*) FROM ThuVienSo WHERE MaKH = @kh AND MaSP = @sp
                                                   AND TrangThai = N'ConHieuLuc'", ("kh", MaKH), ("sp", maSP)) > 0)
            {
                return "Bạn đã sở hữu e-book này, mở trong Thư viện để đọc.";
            }
            var gh = FindCartId(s, true)!;
            var line = s.One("SELECT MaCTGH, SoLuong FROM ChiTietGioHang WHERE MaGH = @gh AND MaSP = @sp", ("gh", gh), ("sp", maSP));
            var newQty = ebook ? 1 : (line?.I("SoLuong") ?? 0) + qty;
            if (!ebook && newQty > (sp.In("SoLuongTon") ?? 0))
            {
                return sp.I("SoLuongTon") == 0 ? "Sản phẩm đang hết hàng." : $"Chỉ còn {sp.I("SoLuongTon")} sản phẩm trong kho.";
            }
            if (line == null)
            {
                s.Exec("INSERT INTO ChiTietGioHang (MaCTGH, MaGH, MaSP, SoLuong, DonGia) VALUES (@id, @gh, @sp, @sl, @gia)",
                    ("id", s.NextId("ChiTietGioHang", "MaCTGH", "CTGH", 6)), ("gh", gh), ("sp", maSP), ("sl", newQty), ("gia", sp.M("GiaBan")));
            }
            else
            {
                s.Exec("UPDATE ChiTietGioHang SET SoLuong = @sl, DonGia = @gia WHERE MaCTGH = @id",
                    ("sl", newQty), ("gia", sp.M("GiaBan")), ("id", line.S("MaCTGH")));
            }
            s.Exec("UPDATE GioHang SET NgayCapNhat = @now WHERE MaGH = @gh", ("now", DateTime.Now), ("gh", gh));
            return (string?)null;
        });
    }

    public string? Update(string maCTGH, int qty)
    {
        var cart = Get();
        var line = cart.Lines.FirstOrDefault(l => l.MaCTGH == maCTGH);
        if (line == null)
        {
            return null;
        }
        if (qty <= 0)
        {
            Remove(maCTGH);
            return null;
        }
        if (line.IsEBook)
        {
            qty = 1;
        }
        else if (qty > (line.SoLuongTon ?? 0))
        {
            return $"{line.TenSP}: chỉ còn {line.SoLuongTon} sản phẩm.";
        }
        _db.Exec("UPDATE ChiTietGioHang SET SoLuong = @sl WHERE MaCTGH = @id AND MaGH = @gh", ("sl", qty), ("id", maCTGH), ("gh", cart.MaGH));
        return null;
    }

    public void Remove(string maCTGH)
    {
        var gh = Get().MaGH;
        if (gh != null)
        {
            _db.Exec("DELETE FROM ChiTietGioHang WHERE MaCTGH = @id AND MaGH = @gh", ("id", maCTGH), ("gh", gh));
        }
    }

    /// <summary>Sau khi khách vãng lai đăng nhập: chuyển các dòng của giỏ tạm sang giỏ của khách hàng.</summary>
    public void MergeGuestCart(string maKH)
    {
        var phien = SessionId(false);
        if (phien == null)
        {
            return;
        }
        _db.Tx(s =>
        {
            var guest = s.Scalar("SELECT MaGH FROM GioHang WHERE MaPhien = @p AND MaKH IS NULL", ("p", phien)) as string;
            if (guest == null)
            {
                return;
            }
            var mine = s.Scalar("SELECT MaGH FROM GioHang WHERE MaKH = @kh", ("kh", maKH)) as string;
            if (mine == null)
            {
                s.Exec("UPDATE GioHang SET MaKH = @kh, MaPhien = NULL, NgayCapNhat = @now WHERE MaGH = @gh",
                    ("kh", maKH), ("now", DateTime.Now), ("gh", guest));
                return;
            }
            foreach (var l in s.Query("SELECT MaCTGH, MaSP, SoLuong FROM ChiTietGioHang WHERE MaGH = @gh", ("gh", guest)))
            {
                var exist = s.Scalar("SELECT MaCTGH FROM ChiTietGioHang WHERE MaGH = @gh AND MaSP = @sp", ("gh", mine), ("sp", l.S("MaSP"))) as string;
                if (exist == null)
                {
                    s.Exec("UPDATE ChiTietGioHang SET MaGH = @mine WHERE MaCTGH = @id", ("mine", mine), ("id", l.S("MaCTGH")));
                }
                else
                {
                    s.Exec("DELETE FROM ChiTietGioHang WHERE MaCTGH = @id", ("id", l.S("MaCTGH")));
                }
            }
            s.Exec("DELETE FROM GioHang WHERE MaGH = @gh", ("gh", guest));
        });
        Ctx.Response.Cookies.Delete(SessionCookie);
    }

    // ---------------------------------------------------------------
    // Yêu thích
    // ---------------------------------------------------------------
    public bool IsFavorite(string maKH, string maSP) =>
        _db.Count("SELECT COUNT(*) FROM YeuThich WHERE MaKH = @kh AND MaSP = @sp", ("kh", maKH), ("sp", maSP)) > 0;

    /// <summary>Bật/tắt yêu thích, trả về trạng thái mới.</summary>
    public bool ToggleFavorite(string maKH, string maSP) => _db.Tx(s =>
    {
        if (s.Exec("DELETE FROM YeuThich WHERE MaKH = @kh AND MaSP = @sp", ("kh", maKH), ("sp", maSP)) > 0)
        {
            return false;
        }
        s.Exec("INSERT INTO YeuThich (MaYT, MaKH, MaSP, NgayThem) VALUES (@id, @kh, @sp, @now)",
            ("id", s.NextId("YeuThich", "MaYT", "YT", 6)), ("kh", maKH), ("sp", maSP), ("now", DateTime.Now));
        return true;
    });

    public List<string> FavoriteIds(string maKH) =>
        _db.Query("SELECT MaSP FROM YeuThich WHERE MaKH = @kh ORDER BY NgayThem DESC", ("kh", maKH)).Select(r => r.S("MaSP")).ToList();
}

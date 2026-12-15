using System.Net.Mail;
using System.Security.Claims;
using System.Text.RegularExpressions;
using NhaSach.Infrastructure;
using NhaSach.Models;

namespace NhaSach.Services;

/// <summary>Module 1: đăng ký, đăng nhập, khôi phục mật khẩu, hồ sơ, quản lý tài khoản.</summary>
public class AccountService
{
    private readonly Db _db;

    public AccountService(Db db)
    {
        _db = db;
    }

    private const string AccountSql = @"
        SELECT nd.MaND, nd.TenDangNhap, nd.MatKhau, nd.Email, nd.SDT, nd.VaiTro, nd.TrangThai, nd.NgayTao,
               kh.MaKH, nv.MaNV, nv.ChucVu, COALESCE(kh.HoTen, nv.HoTen, nd.TenDangNhap) AS HoTen
        FROM NguoiDung nd
        LEFT JOIN KhachHang kh ON kh.MaND = nd.MaND
        LEFT JOIN NhanVien nv ON nv.MaND = nd.MaND";

    private static Account Map(Row r) => new()
    {
        MaND = r.S("MaND"), TenDangNhap = r.S("TenDangNhap"), MatKhau = r.S("MatKhau"), Email = r.S("Email"),
        SDT = r.S("SDT"), VaiTro = r.S("VaiTro"), TrangThai = r.S("TrangThai"), NgayTao = r.T("NgayTao"),
        MaKH = r.Sn("MaKH"), MaNV = r.Sn("MaNV"), ChucVu = r.Sn("ChucVu"), HoTen = r.S("HoTen"),
    };

    public List<Account> All(string? q = null, string? role = null) =>
        _db.Query(AccountSql + @" WHERE (@q IS NULL OR nd.TenDangNhap LIKE @q OR nd.Email LIKE @q OR kh.HoTen LIKE @q OR nv.HoTen LIKE @q)
                                    AND (@role IS NULL OR nd.VaiTro = @role)
                                  ORDER BY nd.MaND",
                ("q", string.IsNullOrWhiteSpace(q) ? null : "%" + q.Trim() + "%"), ("role", string.IsNullOrEmpty(role) ? null : role))
           .Select(Map).ToList();

    public Account? ByUserName(string userName) =>
        _db.Query(AccountSql + " WHERE nd.TenDangNhap = @u", ("u", userName.Trim())).Select(Map).FirstOrDefault();

    public Account? ById(string maND) =>
        _db.Query(AccountSql + " WHERE nd.MaND = @id", ("id", maND)).Select(Map).FirstOrDefault();

    /// <summary>Kiểm tra đăng nhập. Trả về tài khoản hoặc thông báo lỗi.</summary>
    public (Account? Acc, string? Error) Login(string userName, string password)
    {
        var acc = ByUserName(userName ?? "");
        if (acc == null || !Passwords.Verify(password ?? "", acc.MatKhau))
        {
            return (null, "Sai tên đăng nhập hoặc mật khẩu.");
        }
        if (acc.TrangThai == "BiKhoa")
        {
            return (null, "Tài khoản đã bị khóa. Liên hệ quản trị viên.");
        }
        return (acc, null);
    }

    public ClaimsPrincipal Principal(Account a, string scheme)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, a.TenDangNhap),
            new(ClaimTypes.Role, a.VaiTro),
            new(UserExt.MaND, a.MaND),
            new(UserExt.HoTen, a.HoTen),
        };
        if (a.MaKH != null)
        {
            claims.Add(new Claim(UserExt.MaKH, a.MaKH));
        }
        if (a.MaNV != null)
        {
            claims.Add(new Claim(UserExt.MaNV, a.MaNV));
        }
        return new ClaimsPrincipal(new ClaimsIdentity(claims, scheme));
    }

    // ---------------------------------------------------------------
    // Đăng ký khách hàng / tạo tài khoản nhân viên
    // ---------------------------------------------------------------
    public List<string> ValidateNew(string userName, string email, string phone, string password, string fullName)
    {
        var e = new List<string>();
        if (!Regex.IsMatch(userName ?? "", @"^[a-zA-Z0-9_.]{4,30}$"))
        {
            e.Add("Tên đăng nhập 4–30 ký tự, chỉ gồm chữ không dấu, số, dấu chấm, gạch dưới.");
        }
        if (!MailAddress.TryCreate(email ?? "", out _))
        {
            e.Add("Email không hợp lệ.");
        }
        if (!Regex.IsMatch(phone ?? "", @"^0\d{9}$"))
        {
            e.Add("Số điện thoại gồm 10 chữ số, bắt đầu bằng 0.");
        }
        if ((password ?? "").Length < 6)
        {
            e.Add("Mật khẩu tối thiểu 6 ký tự.");
        }
        if (string.IsNullOrWhiteSpace(fullName))
        {
            e.Add("Nhập họ tên.");
        }
        if (e.Count == 0)
        {
            if (_db.Count("SELECT COUNT(*) FROM NguoiDung WHERE TenDangNhap = @u", ("u", userName!.Trim())) > 0)
            {
                e.Add("Tên đăng nhập đã có người dùng.");
            }
            if (_db.Count("SELECT COUNT(*) FROM NguoiDung WHERE Email = @e", ("e", email!.Trim())) > 0)
            {
                e.Add("Email đã được đăng ký.");
            }
        }
        return e;
    }

    public Account RegisterCustomer(string userName, string email, string phone, string password, string fullName, string? address)
    {
        var maND = _db.Tx(s =>
        {
            var nd = s.NextId("NguoiDung", "MaND", "ND", 3);
            s.Exec(@"INSERT INTO NguoiDung (MaND, TenDangNhap, MatKhau, Email, SDT, VaiTro, TrangThai, NgayTao)
                     VALUES (@nd, @u, @pw, @e, @p, N'KhachHang', N'HoatDong', @now)",
                ("nd", nd), ("u", userName.Trim()), ("pw", Passwords.Hash(password)), ("e", email.Trim()), ("p", phone.Trim()),
                ("now", DateTime.Now));
            s.Exec(@"INSERT INTO KhachHang (MaKH, MaND, HoTen, DiaChi, SoDuVi) VALUES (@kh, @nd, @ten, @dc, 0)",
                ("kh", s.NextId("KhachHang", "MaKH", "KH", 3)), ("nd", nd), ("ten", fullName.Trim()),
                ("dc", string.IsNullOrWhiteSpace(address) ? null : address.Trim()));
            return nd;
        });
        return ById(maND)!;
    }

    public void CreateStaff(string userName, string email, string phone, string password, string fullName, string position, string role)
    {
        _db.Tx(s =>
        {
            var nd = s.NextId("NguoiDung", "MaND", "ND", 3);
            s.Exec(@"INSERT INTO NguoiDung (MaND, TenDangNhap, MatKhau, Email, SDT, VaiTro, TrangThai, NgayTao)
                     VALUES (@nd, @u, @pw, @e, @p, @role, N'HoatDong', @now)",
                ("nd", nd), ("u", userName.Trim()), ("pw", Passwords.Hash(password)), ("e", email.Trim()), ("p", phone.Trim()),
                ("role", role == Roles.Admin ? Roles.Admin : Roles.Staff), ("now", DateTime.Now));
            s.Exec(@"INSERT INTO NhanVien (MaNV, MaND, HoTen, ChucVu, NgayVaoLam) VALUES (@nv, @nd, @ten, @cv, @ngay)",
                ("nv", s.NextId("NhanVien", "MaNV", "NV", 3)), ("nd", nd), ("ten", fullName.Trim()), ("cv", position.Trim()),
                ("ngay", DateTime.Today));
        });
    }

    public void SetLocked(string maND, bool locked) =>
        _db.Exec("UPDATE NguoiDung SET TrangThai = @tt WHERE MaND = @id", ("tt", locked ? "BiKhoa" : "HoatDong"), ("id", maND));

    public void SetPassword(string maND, string newPassword) =>
        _db.Exec("UPDATE NguoiDung SET MatKhau = @pw WHERE MaND = @id", ("pw", Passwords.Hash(newPassword)), ("id", maND));

    /// <summary>Khôi phục mật khẩu: tên đăng nhập phải khớp email hoặc SĐT đã đăng ký.</summary>
    public string? ResetPassword(string userName, string contact, string newPassword)
    {
        var acc = ByUserName(userName ?? "");
        var c = (contact ?? "").Trim();
        if (acc == null || (!acc.Email.Equals(c, StringComparison.OrdinalIgnoreCase) && acc.SDT != c))
        {
            return "Thông tin xác thực không khớp với tài khoản nào.";
        }
        if ((newPassword ?? "").Length < 6)
        {
            return "Mật khẩu mới tối thiểu 6 ký tự.";
        }
        SetPassword(acc.MaND, newPassword!);
        return null;
    }

    // ---------------------------------------------------------------
    // Hồ sơ khách hàng
    // ---------------------------------------------------------------
    public Profile? Profile(string maKH)
    {
        var r = _db.One(@"SELECT kh.MaKH, kh.HoTen, kh.GioiTinh, kh.NgaySinh, kh.DiaChi, kh.SoDuVi, nd.Email, nd.SDT, nd.TenDangNhap
                          FROM KhachHang kh JOIN NguoiDung nd ON nd.MaND = kh.MaND WHERE kh.MaKH = @id", ("id", maKH));
        return r == null ? null : new Profile
        {
            MaKH = r.S("MaKH"), HoTen = r.S("HoTen"), GioiTinh = r.Sn("GioiTinh"), NgaySinh = r.Tn("NgaySinh"),
            DiaChi = r.Sn("DiaChi"), SoDuVi = r.M("SoDuVi"), Email = r.S("Email"), SDT = r.S("SDT"), TenDangNhap = r.S("TenDangNhap"),
        };
    }

    public List<string> SaveProfile(Profile p)
    {
        var e = new List<string>();
        if (string.IsNullOrWhiteSpace(p.HoTen))
        {
            e.Add("Nhập họ tên.");
        }
        if (!Regex.IsMatch(p.SDT ?? "", @"^0\d{9}$"))
        {
            e.Add("Số điện thoại gồm 10 chữ số, bắt đầu bằng 0.");
        }
        if (!MailAddress.TryCreate(p.Email ?? "", out _))
        {
            e.Add("Email không hợp lệ.");
        }
        else if (_db.Count(@"SELECT COUNT(*) FROM NguoiDung nd JOIN KhachHang kh ON kh.MaND <> nd.MaND
                             WHERE kh.MaKH = @kh AND nd.Email = @e", ("kh", p.MaKH), ("e", p.Email!.Trim())) > 0)
        {
            e.Add("Email đã được tài khoản khác sử dụng.");
        }
        if (e.Count > 0)
        {
            return e;
        }
        _db.Tx(s =>
        {
            s.Exec("UPDATE KhachHang SET HoTen = @ten, GioiTinh = @gt, NgaySinh = @ns, DiaChi = @dc WHERE MaKH = @kh",
                ("ten", p.HoTen.Trim()), ("gt", p.GioiTinh), ("ns", p.NgaySinh), ("dc", p.DiaChi), ("kh", p.MaKH));
            s.Exec("UPDATE NguoiDung SET Email = @e, SDT = @p WHERE MaND = (SELECT MaND FROM KhachHang WHERE MaKH = @kh)",
                ("e", (p.Email ?? "").Trim()), ("p", (p.SDT ?? "").Trim()), ("kh", p.MaKH));
        });
        return e;
    }
}

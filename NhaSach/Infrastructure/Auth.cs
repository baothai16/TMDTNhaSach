using System.Security.Claims;
using System.Security.Cryptography;

namespace NhaSach.Infrastructure;

/// <summary>Vai trò lưu trong cột NguoiDung.VaiTro.</summary>
public static class Roles
{
    public const string Customer = "KhachHang";
    public const string Staff = "NhanVien";
    public const string Admin = "QuanTriVien";

    /// <summary>Dùng cho [Authorize(Roles = Roles.StaffOrAdmin)]</summary>
    public const string StaffOrAdmin = Staff + "," + Admin;

    public static string Label(string role) => role switch
    {
        Customer => "Khách hàng",
        Staff => "Nhân viên",
        Admin => "Quản trị viên",
        _ => role,
    };
}

/// <summary>Băm mật khẩu bằng PBKDF2-SHA256 (thư viện có sẵn của .NET).</summary>
public static class Passwords
{
    private const int Iterations = 100_000;

    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return $"PBKDF2${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(key)}";
    }

    public static bool Verify(string password, string stored)
    {
        var parts = stored.Split('$');
        if (parts.Length != 4 || parts[0] != "PBKDF2" || !int.TryParse(parts[1], out var iter))
        {
            return false;
        }
        var salt = Convert.FromBase64String(parts[2]);
        var expected = Convert.FromBase64String(parts[3]);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, iter, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(key, expected);
    }
}

/// <summary>Đọc thông tin người đăng nhập từ cookie.</summary>
public static class UserExt
{
    public const string MaND = "MaND";
    public const string MaKH = "MaKH";
    public const string MaNV = "MaNV";
    public const string HoTen = "HoTen";

    public static bool IsCustomer(this ClaimsPrincipal u) => u.IsInRole(Roles.Customer);
    public static bool IsStaff(this ClaimsPrincipal u) => u.IsInRole(Roles.Staff) || u.IsInRole(Roles.Admin);
    public static string? KhId(this ClaimsPrincipal u) => u.FindFirst(MaKH)?.Value;
    public static string? NvId(this ClaimsPrincipal u) => u.FindFirst(MaNV)?.Value;
    public static string? NdId(this ClaimsPrincipal u) => u.FindFirst(MaND)?.Value;
    public static string Name(this ClaimsPrincipal u) => u.FindFirst(HoTen)?.Value ?? u.Identity?.Name ?? "";
}

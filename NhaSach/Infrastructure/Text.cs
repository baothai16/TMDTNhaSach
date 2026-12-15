using System.Globalization;
using System.Text;

namespace NhaSach.Infrastructure;

public static class Text
{
    private static readonly CultureInfo Vi = new("vi-VN");

    /// <summary>79000 → "79.000 ₫"</summary>
    public static string Vnd(this decimal v) => v.ToString("#,##0", Vi) + " ₫";

    public static string D(this DateTime d) => d.ToString("dd/MM/yyyy");
    public static string Dt(this DateTime d) => d.ToString("dd/MM/yyyy HH:mm");

    /// <summary>Bỏ dấu tiếng Việt: "Nhà Giả Kim" → "nha gia kim"</summary>
    public static string Plain(string? s)
    {
        if (string.IsNullOrWhiteSpace(s))
        {
            return "";
        }
        var f = s.Trim().ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(f.Length);
        foreach (var ch in f)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(ch);
            }
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>Chọn bảng màu bìa (0–7) theo mã danh mục, cố định cho mỗi danh mục.</summary>
    public static int Palette(string? s) => (s ?? "").Sum(c => c) % 8;
}

/// <summary>Nhãn tiếng Việt và lớp CSS cho các giá trị mã hóa trong CSDL.</summary>
public static class Labels
{
    public static string Loai(string loai) => loai switch
    {
        "SachIn" => "Sách in",
        "EBook" => "E-book",
        "VatPham" => "Vật phẩm",
        _ => loai,
    };

    public static string Bia(string? b) => b switch
    {
        "BiaMem" => "Bìa mềm",
        "BiaCung" => "Bìa cứng",
        _ => b ?? "",
    };

    public static string Order(string s) => s switch
    {
        "ChoXacNhan" => "Chờ xác nhận",
        "DangGiao" => "Đang giao",
        "HoanThanh" => "Hoàn thành",
        "DaHuy" => "Đã hủy",
        _ => s,
    };

    public static string Pay(string s) => s switch
    {
        "ChoThanhToan" => "Chờ thanh toán",
        "ThanhCong" => "Đã thanh toán",
        "ThatBai" => "Thất bại",
        _ => s,
    };

    public static string Method(string s) => s switch
    {
        "TienMat" => "Tiền mặt khi nhận hàng",
        "ViDienTu" => "Ví điện tử (cổng thanh toán)",
        _ => s,
    };

    public static string Return(string s) => s switch
    {
        "ChoXuLy" => "Chờ xử lý",
        "DaDuyet" => "Đã duyệt",
        "TuChoi" => "Từ chối",
        "HoanTat" => "Hoàn tất",
        "TraHangHoanTien" => "Trả hàng, hoàn tiền",
        "DoiHang" => "Đổi hàng",
        _ => s,
    };

    public static string Support(string s) => s switch
    {
        "ChatbotAI" => "Chatbot",
        "TraCuuDonHang" => "Tra cứu đơn",
        "NhanVienHoTro" => "Nhân viên hỗ trợ",
        _ => s,
    };

    /// <summary>Lớp CSS cho nhãn trạng thái: xong (xanh), hủy/lỗi (đỏ), đang xử lý (vàng).</summary>
    public static string Css(string s) => s switch
    {
        "HoanThanh" or "ThanhCong" or "HoanTat" or "DaDuyet" or "DangBan" or "HoatDong" or "ConHieuLuc" or "HienThi" => "status-done",
        "DaHuy" or "ThatBai" or "TuChoi" or "NgungBan" or "BiKhoa" or "BiThuHoi" or "An" => "status-cancel",
        _ => "status-proc",
    };
}

namespace NhaSach.Models;

// ---------------------------------------------------------------------
// Danh mục & sản phẩm
// ---------------------------------------------------------------------
public class Category
{
    public string MaDM { get; set; } = "";
    public string? MaDMCha { get; set; }
    public string TenDM { get; set; } = "";
    public string? MoTa { get; set; }
    public string TrangThai { get; set; } = "HienThi";
    public string? TenDMCha { get; set; }
    public int SoSP { get; set; }
}

/// <summary>Sản phẩm kèm thông tin riêng theo loại (sách / e-book / vật phẩm). Dùng cả cho form.</summary>
public class Product
{
    public string MaSP { get; set; } = "";
    public string MaDM { get; set; } = "";
    public string TenDM { get; set; } = "";
    public string TenSP { get; set; } = "";
    public string LoaiSP { get; set; } = "SachIn";
    public decimal GiaBan { get; set; }
    public int? SoLuongTon { get; set; }
    public string? HinhAnh { get; set; }
    public string? MoTa { get; set; }
    public string TrangThai { get; set; } = "DangBan";
    public DateTime NgayTao { get; set; }

    // Thông tin xuất bản (sách in, truyện tranh, e-book)
    public string? ISBN { get; set; }
    public string? TacGia { get; set; }
    public string? DichGia { get; set; }
    public string? NhaXuatBan { get; set; }
    public int? NamXuatBan { get; set; }
    public int? SoTrang { get; set; }
    public string? NgonNgu { get; set; } = "Tiếng Việt";
    public string? LoaiBia { get; set; }

    // E-book
    public string? DinhDang { get; set; }
    public decimal? DungLuongMB { get; set; }
    public string? DuongDanFile { get; set; }
    public int? SoTrangDocThu { get; set; }
    public int? SoThietBiToiDa { get; set; }
    public bool ChoPhepTai { get; set; }

    // Vật phẩm
    public string? ThuongHieu { get; set; }
    public string? ChatLieu { get; set; }
    public string? KichThuoc { get; set; }
    public string? XuatXu { get; set; }

    // Đánh giá
    public decimal SaoTB { get; set; }
    public int SoDG { get; set; }

    public bool IsEBook => LoaiSP == "EBook";
    public bool IsMerch => LoaiSP == "VatPham";
    public bool OnSale => TrangThai == "DangBan";
    public bool InStock => IsEBook || (SoLuongTon ?? 0) > 0;
    /// <summary>Dòng phụ dưới tên: tác giả (sách) hoặc thương hiệu (vật phẩm)</summary>
    public string Sub => IsMerch ? ThuongHieu ?? "" : TacGia ?? "";
}

public class Review
{
    public string MaDG { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string MaSP { get; set; } = "";
    public string TenSP { get; set; } = "";
    public int SoSao { get; set; }
    public string? BinhLuan { get; set; }
    public DateTime NgayDanhGia { get; set; }
}

// ---------------------------------------------------------------------
// Kho & nhập hàng
// ---------------------------------------------------------------------
public class Supplier
{
    public string MaNCC { get; set; } = "";
    public string TenNCC { get; set; } = "";
    public string? DiaChi { get; set; }
    public string SDT { get; set; } = "";
    public string? Email { get; set; }
    public int SoPhieu { get; set; }
}

public class Receipt
{
    public string MaPN { get; set; } = "";
    public string MaNCC { get; set; } = "";
    public string TenNCC { get; set; } = "";
    public string MaNV { get; set; } = "";
    public string TenNV { get; set; } = "";
    public DateTime NgayNhap { get; set; }
    public string NguonNhap { get; set; } = "";
    public decimal TongTien { get; set; }
    public List<ReceiptLine> Lines { get; set; } = new();
}

public class ReceiptLine
{
    public string MaSP { get; set; } = "";
    public string TenSP { get; set; } = "";
    public int SoLuong { get; set; }
    public decimal DonGiaNhap { get; set; }
    public decimal ThanhTien => SoLuong * DonGiaNhap;
}

// ---------------------------------------------------------------------
// Giỏ hàng
// ---------------------------------------------------------------------
public class CartLine
{
    public string MaCTGH { get; set; } = "";
    public string MaSP { get; set; } = "";
    public string TenSP { get; set; } = "";
    public string LoaiSP { get; set; } = "";
    public string MaDM { get; set; } = "";
    public string? HinhAnh { get; set; }
    public int SoLuong { get; set; }
    public decimal DonGia { get; set; }
    public decimal GiaHienTai { get; set; }
    public int? SoLuongTon { get; set; }
    public string TrangThai { get; set; } = "";
    public decimal ThanhTien => SoLuong * GiaHienTai;
    public bool IsEBook => LoaiSP == "EBook";

    /// <summary>Lý do dòng này không đặt được (hết hàng, ngừng bán, đã sở hữu e-book) – rỗng nếu đặt được.</summary>
    public string? Problem { get; set; }
}

public class Cart
{
    public string? MaGH { get; set; }
    public List<CartLine> Lines { get; set; } = new();
    public decimal TamTinh => Lines.Sum(l => l.ThanhTien);
    public int Count => Lines.Sum(l => l.SoLuong);
    public bool HasPhysical => Lines.Any(l => !l.IsEBook);
    public bool CanCheckout => Lines.Count > 0 && Lines.All(l => l.Problem == null);
}

// ---------------------------------------------------------------------
// Đơn hàng, thanh toán, khuyến mãi
// ---------------------------------------------------------------------
public class Promotion
{
    public string MaKM { get; set; } = "";
    public string MaCode { get; set; } = "";
    public string TenCT { get; set; } = "";
    public decimal PhanTramGiam { get; set; }
    public decimal? GiamToiDa { get; set; }
    public DateTime NgayBatDau { get; set; } = DateTime.Today;
    public DateTime NgayKetThuc { get; set; } = DateTime.Today.AddDays(30);
    public int SoLuongCon { get; set; } = 100;
    public int SoLanDung { get; set; }

    public bool Active(DateTime now) => NgayBatDau <= now && now <= NgayKetThuc && SoLuongCon > 0;
}

public class Order
{
    public string MaDH { get; set; } = "";
    public string MaKH { get; set; } = "";
    public string HoTenKH { get; set; } = "";
    public string SDT { get; set; } = "";
    public string? MaNV { get; set; }
    public string? TenNV { get; set; }
    public string? MaKM { get; set; }
    public string? MaCode { get; set; }
    public DateTime NgayDat { get; set; }
    public string? DiaChiGiao { get; set; }
    public decimal PhiVanChuyen { get; set; }
    public decimal TongTien { get; set; }
    public string TrangThai { get; set; } = "";
    public List<OrderLine> Lines { get; set; } = new();
    public Payment? Payment { get; set; }
    public ReturnRequest? Request { get; set; }
    public int SoMatHang { get; set; }

    public decimal TamTinh => Lines.Sum(l => l.ThanhTien);
    public decimal GiamGia => Math.Max(0, TamTinh + PhiVanChuyen - TongTien);
    public bool HasPhysical => Lines.Any(l => l.LoaiSP != "EBook");
    public bool HasEBook => Lines.Any(l => l.LoaiSP == "EBook");
}

public class OrderLine
{
    public string MaSP { get; set; } = "";
    public string TenSP { get; set; } = "";
    public string LoaiSP { get; set; } = "";
    public string MaDM { get; set; } = "";
    public string? HinhAnh { get; set; }
    public int SoLuong { get; set; }
    public decimal DonGia { get; set; }
    public decimal ThanhTien { get; set; }
    public bool DaDanhGia { get; set; }
}

public class Payment
{
    public string MaTT { get; set; } = "";
    public string MaDH { get; set; } = "";
    public string PhuongThuc { get; set; } = "";
    public decimal SoTien { get; set; }
    public string? MaGiaoDich { get; set; }
    public string TrangThai { get; set; } = "";
    public DateTime? NgayThanhToan { get; set; }
}

// ---------------------------------------------------------------------
// Thư viện e-book, hậu mãi, hỗ trợ
// ---------------------------------------------------------------------
public class LibraryItem
{
    public string MaTV { get; set; } = "";
    public string MaSP { get; set; } = "";
    public string MaDH { get; set; } = "";
    public string TenSP { get; set; } = "";
    public string? TacGia { get; set; }
    public string MaDM { get; set; } = "";
    public string? HinhAnh { get; set; }
    public string DinhDang { get; set; } = "";
    public bool ChoPhepTai { get; set; }
    public int SoThietBiToiDa { get; set; }
    public DateTime NgayCap { get; set; }
    public int SoLanTai { get; set; }
    public int TrangDocCuoi { get; set; }
    public string TrangThai { get; set; } = "";
    public bool CanDownload => ChoPhepTai && SoLanTai < SoThietBiToiDa && TrangThai == "ConHieuLuc";
}

public class ReturnRequest
{
    public string MaYC { get; set; } = "";
    public string MaDH { get; set; } = "";
    public string MaKH { get; set; } = "";
    public string HoTenKH { get; set; } = "";
    public string? MaNV { get; set; }
    public string? TenNV { get; set; }
    public string LoaiYeuCau { get; set; } = "";
    public string LyDo { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public DateTime NgayTao { get; set; }
    public decimal TongTienDon { get; set; }
}

public class ChatMessage
{
    public string MaChat { get; set; } = "";
    public string? MaKH { get; set; }
    public string? HoTenKH { get; set; }
    public string? MaNV { get; set; }
    public string? TenNV { get; set; }
    public string NoiDungHoi { get; set; } = "";
    public string NoiDungTraLoi { get; set; } = "";
    public string LoaiHoTro { get; set; } = "";
    public DateTime ThoiGian { get; set; }
    public bool ChoNhanVien => LoaiHoTro == "NhanVienHoTro" && NoiDungTraLoi == "";
}

// ---------------------------------------------------------------------
// Tài khoản
// ---------------------------------------------------------------------
public class Account
{
    public string MaND { get; set; } = "";
    public string TenDangNhap { get; set; } = "";
    public string MatKhau { get; set; } = "";
    public string Email { get; set; } = "";
    public string SDT { get; set; } = "";
    public string VaiTro { get; set; } = "";
    public string TrangThai { get; set; } = "";
    public DateTime NgayTao { get; set; }
    public string HoTen { get; set; } = "";
    public string? MaKH { get; set; }
    public string? MaNV { get; set; }
    public string? ChucVu { get; set; }
}

public class Profile
{
    public string MaKH { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string? GioiTinh { get; set; }
    public DateTime? NgaySinh { get; set; }
    public string? DiaChi { get; set; }
    public decimal SoDuVi { get; set; }
    public string Email { get; set; } = "";
    public string SDT { get; set; } = "";
    public string TenDangNhap { get; set; } = "";
}

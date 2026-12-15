using NhaSach.Infrastructure;
using NhaSach.Models;

namespace NhaSach.Services;

public record MonthRevenue(string Label, decimal Revenue, int Orders);
public record TypeRevenue(string LoaiSP, decimal Revenue, int Quantity);
public record TopProduct(string MaSP, string TenSP, string LoaiSP, int Quantity, decimal Revenue);

public class Dashboard
{
    public int ChoXacNhan { get; set; }
    public int DangGiao { get; set; }
    public decimal DoanhThuThang { get; set; }
    public int DonThang { get; set; }
    public int SapHet { get; set; }
    public int DoiTraCho { get; set; }
    public int ChatCho { get; set; }
    public List<Order> Recent { get; set; } = new();
    public List<MonthRevenue> Months { get; set; } = new();
}

/// <summary>Module 7 (phần thống kê): doanh thu theo tháng, theo loại hàng, sản phẩm bán chạy, tồn kho.</summary>
public class ReportService
{
    private readonly Db _db;
    private readonly OrderService _orders;

    public ReportService(Db db, OrderService orders)
    {
        _db = db;
        _orders = orders;
    }

    /// <summary>Doanh thu = tổng tiền các đơn đã hoàn thành, tính theo tháng đặt hàng.</summary>
    public List<MonthRevenue> ByMonth(int months = 6)
    {
        var from = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-(months - 1));
        var rows = _db.Query("SELECT NgayDat, TongTien FROM DonHang WHERE TrangThai = N'HoanThanh' AND NgayDat >= @from", ("from", from))
                      .Select(r => (Ngay: r.T("NgayDat"), Tien: r.M("TongTien"))).ToList();
        return Enumerable.Range(0, months).Select(i =>
        {
            var m = from.AddMonths(i);
            var inMonth = rows.Where(x => x.Ngay.Year == m.Year && x.Ngay.Month == m.Month).ToList();
            return new MonthRevenue(m.ToString("MM/yyyy"), inMonth.Sum(x => x.Tien), inMonth.Count);
        }).ToList();
    }

    public List<TypeRevenue> ByType() =>
        _db.Query(@"SELECT sp.LoaiSP, SUM(ct.ThanhTien) AS DoanhThu, SUM(ct.SoLuong) AS SoLuong
                    FROM ChiTietDonHang ct
                    JOIN DonHang d ON d.MaDH = ct.MaDH
                    JOIN SanPham sp ON sp.MaSP = ct.MaSP
                    WHERE d.TrangThai = N'HoanThanh'
                    GROUP BY sp.LoaiSP")
           .Select(r => new TypeRevenue(r.S("LoaiSP"), r.M("DoanhThu"), r.I("SoLuong"))).ToList();

    public List<TopProduct> Top(int n = 5) =>
        _db.Query($@"SELECT TOP ({n}) sp.MaSP, sp.TenSP, sp.LoaiSP, SUM(ct.SoLuong) AS SoLuong, SUM(ct.ThanhTien) AS DoanhThu
                     FROM ChiTietDonHang ct
                     JOIN DonHang d ON d.MaDH = ct.MaDH
                     JOIN SanPham sp ON sp.MaSP = ct.MaSP
                     WHERE d.TrangThai <> N'DaHuy'
                     GROUP BY sp.MaSP, sp.TenSP, sp.LoaiSP
                     ORDER BY SUM(ct.SoLuong) DESC, SUM(ct.ThanhTien) DESC")
           .Select(r => new TopProduct(r.S("MaSP"), r.S("TenSP"), r.S("LoaiSP"), r.I("SoLuong"), r.M("DoanhThu"))).ToList();

    public Dashboard Dashboard()
    {
        var first = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var month = _db.One(@"SELECT COUNT(*) AS SoDon, COALESCE(SUM(TongTien), 0) AS DoanhThu
                              FROM DonHang WHERE TrangThai = N'HoanThanh' AND NgayDat >= @from", ("from", first))!;
        return new Dashboard
        {
            ChoXacNhan = _db.Count("SELECT COUNT(*) FROM DonHang WHERE TrangThai = N'ChoXacNhan'"),
            DangGiao = _db.Count("SELECT COUNT(*) FROM DonHang WHERE TrangThai = N'DangGiao'"),
            DoanhThuThang = month.M("DoanhThu"),
            DonThang = month.I("SoDon"),
            SapHet = _db.Count("SELECT COUNT(*) FROM SanPham WHERE LoaiSP <> N'EBook' AND TrangThai = N'DangBan' AND SoLuongTon < 10"),
            DoiTraCho = _db.Count("SELECT COUNT(*) FROM YeuCauDoiTra WHERE TrangThai = N'ChoXuLy'"),
            ChatCho = _db.Count("SELECT COUNT(*) FROM LichSuChatAI WHERE LoaiHoTro = N'NhanVienHoTro' AND NoiDungTraLoi = N''"),
            Recent = _orders.Orders().Take(6).ToList(),
            Months = ByMonth(6),
        };
    }
}

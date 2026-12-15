using System.Xml.Linq;
using NhaSach.Infrastructure;
using NhaSach.Models;

namespace NhaSach.Services;

/// <summary>Module 5: đặt hàng, voucher, thanh toán, xử lý đơn; cấp quyền đọc e-book khi đã thanh toán.</summary>
public class OrderService
{
    public const decimal ShippingFee = 20000;
    public const decimal FreeShipFrom = 300000;

    private readonly Db _db;

    public OrderService(Db db)
    {
        _db = db;
    }

    // =================================================================
    // KHUYẾN MÃI
    // =================================================================
    private static Promotion MapPromo(Row r) => new()
    {
        MaKM = r.S("MaKM"), MaCode = r.S("MaCode"), TenCT = r.S("TenCT"), PhanTramGiam = r.M("PhanTramGiam"),
        GiamToiDa = r.Mn("GiamToiDa"), NgayBatDau = r.T("NgayBatDau"), NgayKetThuc = r.T("NgayKetThuc"),
        SoLuongCon = r.I("SoLuongCon"), SoLanDung = r.Has("SoLanDung") ? r.I("SoLanDung") : 0,
    };

    public List<Promotion> Promotions() =>
        _db.Query(@"SELECT km.*, (SELECT COUNT(*) FROM DonHang d WHERE d.MaKM = km.MaKM) AS SoLanDung
                    FROM KhuyenMai km ORDER BY km.NgayBatDau DESC").Select(MapPromo).ToList();

    public Promotion? Promotion(string id) => Promotions().FirstOrDefault(p => p.MaKM == id);

    public List<string> ValidatePromotion(Promotion p)
    {
        var e = new List<string>();
        if (string.IsNullOrWhiteSpace(p.MaCode) || p.MaCode.Trim().Length > 30)
        {
            e.Add("Nhập mã voucher (tối đa 30 ký tự).");
        }
        else if (_db.Count("SELECT COUNT(*) FROM KhuyenMai WHERE MaCode = @c AND MaKM <> @id",
                     ("c", p.MaCode.Trim().ToUpperInvariant()), ("id", p.MaKM)) > 0)
        {
            e.Add("Mã voucher đã tồn tại.");
        }
        if (string.IsNullOrWhiteSpace(p.TenCT))
        {
            e.Add("Nhập tên chương trình.");
        }
        if (p.PhanTramGiam <= 0 || p.PhanTramGiam > 100)
        {
            e.Add("Phần trăm giảm phải trong khoảng 1–100.");
        }
        if (p.GiamToiDa is < 0)
        {
            e.Add("Mức giảm tối đa không được âm.");
        }
        if (p.NgayKetThuc < p.NgayBatDau)
        {
            e.Add("Ngày kết thúc phải sau ngày bắt đầu.");
        }
        if (p.SoLuongCon < 0)
        {
            e.Add("Số lượt dùng không được âm.");
        }
        return e;
    }

    public void SavePromotion(Promotion p, bool isNew)
    {
        var end = p.NgayKetThuc.Date.AddDays(1).AddSeconds(-1); // hết ngày kết thúc
        if (isNew)
        {
            _db.Tx(s => s.Exec(@"INSERT INTO KhuyenMai (MaKM, MaCode, TenCT, PhanTramGiam, GiamToiDa, NgayBatDau, NgayKetThuc, SoLuongCon)
                                 VALUES (@id, @code, @ten, @pt, @max, @bd, @kt, @sl)",
                ("id", s.NextId("KhuyenMai", "MaKM", "KM", 3)), ("code", p.MaCode.Trim().ToUpperInvariant()), ("ten", p.TenCT.Trim()),
                ("pt", p.PhanTramGiam), ("max", p.GiamToiDa), ("bd", p.NgayBatDau.Date), ("kt", end), ("sl", p.SoLuongCon)));
            return;
        }
        _db.Exec(@"UPDATE KhuyenMai SET MaCode = @code, TenCT = @ten, PhanTramGiam = @pt, GiamToiDa = @max,
                   NgayBatDau = @bd, NgayKetThuc = @kt, SoLuongCon = @sl WHERE MaKM = @id",
            ("id", p.MaKM), ("code", p.MaCode.Trim().ToUpperInvariant()), ("ten", p.TenCT.Trim()), ("pt", p.PhanTramGiam),
            ("max", p.GiamToiDa), ("bd", p.NgayBatDau.Date), ("kt", end), ("sl", p.SoLuongCon));
    }

    public string? DeletePromotion(string id)
    {
        if (_db.Count("SELECT COUNT(*) FROM DonHang WHERE MaKM = @id", ("id", id)) > 0)
        {
            return "Voucher đã được dùng trong đơn hàng nên không xóa được. Có thể đặt số lượt còn lại về 0.";
        }
        _db.Exec("DELETE FROM KhuyenMai WHERE MaKM = @id", ("id", id));
        return null;
    }

    /// <summary>Kiểm tra voucher và tính số tiền giảm trên tiền hàng.</summary>
    public (Promotion? Promo, decimal Discount, string? Error) CheckVoucher(string? code, decimal subtotal)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return (null, 0, null);
        }
        var r = _db.One("SELECT * FROM KhuyenMai WHERE MaCode = @c", ("c", code.Trim().ToUpperInvariant()));
        if (r == null)
        {
            return (null, 0, "Mã giảm giá không tồn tại.");
        }
        var p = MapPromo(r);
        var now = DateTime.Now;
        if (now < p.NgayBatDau)
        {
            return (null, 0, $"Mã giảm giá có hiệu lực từ {p.NgayBatDau.D()}.");
        }
        if (now > p.NgayKetThuc)
        {
            return (null, 0, "Mã giảm giá đã hết hạn.");
        }
        if (p.SoLuongCon <= 0)
        {
            return (null, 0, "Mã giảm giá đã hết lượt sử dụng.");
        }
        var discount = Math.Round(subtotal * p.PhanTramGiam / 100, 0);
        if (p.GiamToiDa.HasValue && discount > p.GiamToiDa.Value)
        {
            discount = p.GiamToiDa.Value;
        }
        return (p, discount, null);
    }

    public static decimal Shipping(Cart cart) =>
        !cart.HasPhysical ? 0 : cart.TamTinh >= FreeShipFrom ? 0 : ShippingFee;

    // =================================================================
    // ĐẶT HÀNG
    // =================================================================
    /// <summary>Tạo đơn từ giỏ hàng. Trả về (mã đơn, mã thanh toán) hoặc danh sách lỗi.</summary>
    public (string? MaDH, string? MaTT, List<string> Errors) Place(string maKH, Cart cart, string? address, string? voucher, string method)
    {
        var e = new List<string>();
        if (!cart.CanCheckout)
        {
            e.Add("Giỏ hàng có sản phẩm không đặt được, hãy kiểm tra lại giỏ.");
        }
        if (cart.HasPhysical && string.IsNullOrWhiteSpace(address))
        {
            e.Add("Nhập địa chỉ giao hàng.");
        }
        if (method is not ("TienMat" or "ViDienTu"))
        {
            e.Add("Chọn phương thức thanh toán.");
        }
        if (!cart.HasPhysical && method == "TienMat")
        {
            e.Add("Đơn chỉ có e-book không giao hàng nên cần thanh toán bằng ví điện tử.");
        }
        var (promo, discount, verr) = CheckVoucher(voucher, cart.TamTinh);
        if (verr != null)
        {
            e.Add(verr);
        }
        if (e.Count > 0)
        {
            return (null, null, e);
        }

        var ship = Shipping(cart);
        var total = cart.TamTinh - discount + ship;
        try
        {
            var ids = _db.Tx(s =>
            {
                var maDH = s.NextId("DonHang", "MaDH", "DH", 5);
                s.Exec(@"INSERT INTO DonHang (MaDH, MaKH, MaNV, MaKM, NgayDat, DiaChiGiao, PhiVanChuyen, TongTien, TrangThai)
                         VALUES (@dh, @kh, NULL, @km, @now, @dc, @ship, @tong, N'ChoXacNhan')",
                    ("dh", maDH), ("kh", maKH), ("km", promo?.MaKM), ("now", DateTime.Now),
                    ("dc", cart.HasPhysical ? address!.Trim() : null), ("ship", ship), ("tong", total));
                foreach (var l in cart.Lines)
                {
                    s.Exec(@"INSERT INTO ChiTietDonHang (MaCTDH, MaDH, MaSP, SoLuong, DonGia, ThanhTien)
                             VALUES (@id, @dh, @sp, @sl, @gia, @tt)",
                        ("id", s.NextId("ChiTietDonHang", "MaCTDH", "CTDH", 6)), ("dh", maDH), ("sp", l.MaSP), ("sl", l.SoLuong),
                        ("gia", l.GiaHienTai), ("tt", l.ThanhTien));
                    if (!l.IsEBook)
                    {
                        // Trừ kho có điều kiện: nếu ai đó vừa mua hết thì không trừ được -> hủy cả giao dịch
                        var ok = s.Exec("UPDATE SanPham SET SoLuongTon = SoLuongTon - @sl WHERE MaSP = @sp AND SoLuongTon >= @sl",
                            ("sl", l.SoLuong), ("sp", l.MaSP));
                        if (ok == 0)
                        {
                            throw new InvalidOperationException($"{l.TenSP} không còn đủ hàng.");
                        }
                    }
                }
                if (promo != null && s.Exec("UPDATE KhuyenMai SET SoLuongCon = SoLuongCon - 1 WHERE MaKM = @km AND SoLuongCon > 0",
                        ("km", promo.MaKM)) == 0)
                {
                    throw new InvalidOperationException("Mã giảm giá vừa hết lượt sử dụng.");
                }
                var maTT = s.NextId("ThanhToan", "MaTT", "TT", 6);
                s.Exec(@"INSERT INTO ThanhToan (MaTT, MaDH, PhuongThuc, SoTien, MaGiaoDich, TrangThai, NgayThanhToan)
                         VALUES (@tt, @dh, @pt, @tien, NULL, N'ChoThanhToan', NULL)",
                    ("tt", maTT), ("dh", maDH), ("pt", method), ("tien", total));
                s.Exec("DELETE FROM ChiTietGioHang WHERE MaGH = @gh", ("gh", cart.MaGH));
                return (maDH, maTT);
            });
            return (ids.maDH, ids.maTT, e);
        }
        catch (InvalidOperationException ex)
        {
            e.Add(ex.Message);
            return (null, null, e);
        }
    }

    // =================================================================
    // THANH TOÁN (cổng thanh toán mô phỏng)
    // =================================================================
    public Payment? Payment(string maTT) =>
        _db.Query("SELECT * FROM ThanhToan WHERE MaTT = @id", ("id", maTT)).Select(MapPay).FirstOrDefault();

    private static Payment MapPay(Row r) => new()
    {
        MaTT = r.S("MaTT"), MaDH = r.S("MaDH"), PhuongThuc = r.S("PhuongThuc"), SoTien = r.M("SoTien"),
        MaGiaoDich = r.Sn("MaGiaoDich"), TrangThai = r.S("TrangThai"), NgayThanhToan = r.Tn("NgayThanhToan"),
    };

    /// <summary>Kết quả cổng thanh toán trả về. Thành công: cấp quyền e-book; đơn chỉ có e-book thì hoàn thành luôn.</summary>
    public void PaymentResult(string maTT, bool success)
    {
        _db.Tx(s =>
        {
            var pay = s.One("SELECT MaDH, TrangThai FROM ThanhToan WHERE MaTT = @id", ("id", maTT));
            if (pay == null || pay.S("TrangThai") == "ThanhCong")
            {
                return;
            }
            var maDH = pay.S("MaDH");
            if (!success)
            {
                s.Exec("UPDATE ThanhToan SET TrangThai = N'ThatBai' WHERE MaTT = @id", ("id", maTT));
                return;
            }
            s.Exec(@"UPDATE ThanhToan SET TrangThai = N'ThanhCong', MaGiaoDich = @gd, NgayThanhToan = @now WHERE MaTT = @id",
                ("gd", "GD" + DateTime.Now.ToString("yyyyMMddHHmmss")), ("now", DateTime.Now), ("id", maTT));
            GrantEBooks(s, maDH);
            var physical = s.Count(@"SELECT COUNT(*) FROM ChiTietDonHang ct JOIN SanPham sp ON sp.MaSP = ct.MaSP
                                     WHERE ct.MaDH = @dh AND sp.LoaiSP <> N'EBook'", ("dh", maDH));
            if (physical == 0)
            {
                s.Exec("UPDATE DonHang SET TrangThai = N'HoanThanh' WHERE MaDH = @dh AND TrangThai = N'ChoXacNhan'", ("dh", maDH));
            }
        });
    }

    /// <summary>Cho thanh toán lại đơn ví điện tử bị thất bại.</summary>
    public void RetryPayment(string maTT) =>
        _db.Exec("UPDATE ThanhToan SET TrangThai = N'ChoThanhToan' WHERE MaTT = @id AND TrangThai = N'ThatBai'", ("id", maTT));

    /// <summary>Thêm e-book của đơn vào thư viện số của khách (bỏ qua e-book đã có).</summary>
    private static void GrantEBooks(DbSession s, string maDH)
    {
        var kh = s.Scalar("SELECT MaKH FROM DonHang WHERE MaDH = @dh", ("dh", maDH)) as string;
        var books = s.Query(@"SELECT ct.MaSP FROM ChiTietDonHang ct JOIN SanPham sp ON sp.MaSP = ct.MaSP
                              WHERE ct.MaDH = @dh AND sp.LoaiSP = N'EBook'", ("dh", maDH));
        foreach (var b in books)
        {
            var sp = b.S("MaSP");
            if (s.Count("SELECT COUNT(*) FROM ThuVienSo WHERE MaKH = @kh AND MaSP = @sp AND TrangThai = N'ConHieuLuc'",
                    ("kh", kh), ("sp", sp)) > 0)
            {
                continue;
            }
            s.Exec(@"INSERT INTO ThuVienSo (MaTV, MaKH, MaSP, MaDH, NgayCap, SoLanTai, TrangDocCuoi, TrangThai)
                     VALUES (@id, @kh, @sp, @dh, @now, 0, 0, N'ConHieuLuc')",
                ("id", s.NextId("ThuVienSo", "MaTV", "TV", 6)), ("kh", kh), ("sp", sp), ("dh", maDH), ("now", DateTime.Now));
        }
    }

    // =================================================================
    // TRA CỨU ĐƠN
    // =================================================================
    private const string OrderSql = @"
        SELECT d.MaDH, d.MaKH, kh.HoTen AS HoTenKH, nd.SDT, d.MaNV, nv.HoTen AS TenNV, d.MaKM, km.MaCode, d.NgayDat,
               d.DiaChiGiao, d.PhiVanChuyen, d.TongTien, d.TrangThai,
               (SELECT COALESCE(SUM(ct.SoLuong), 0) FROM ChiTietDonHang ct WHERE ct.MaDH = d.MaDH) AS SoMatHang
        FROM DonHang d
        JOIN KhachHang kh ON kh.MaKH = d.MaKH
        JOIN NguoiDung nd ON nd.MaND = kh.MaND
        LEFT JOIN NhanVien nv ON nv.MaNV = d.MaNV
        LEFT JOIN KhuyenMai km ON km.MaKM = d.MaKM";

    private static Order MapOrder(Row r) => new()
    {
        MaDH = r.S("MaDH"), MaKH = r.S("MaKH"), HoTenKH = r.S("HoTenKH"), SDT = r.S("SDT"), MaNV = r.Sn("MaNV"),
        TenNV = r.Sn("TenNV"), MaKM = r.Sn("MaKM"), MaCode = r.Sn("MaCode"), NgayDat = r.T("NgayDat"),
        DiaChiGiao = r.Sn("DiaChiGiao"), PhiVanChuyen = r.M("PhiVanChuyen"), TongTien = r.M("TongTien"),
        TrangThai = r.S("TrangThai"), SoMatHang = r.I("SoMatHang"),
    };

    public List<Order> Orders(string? maKH = null, string? status = null, string? q = null)
    {
        var list = _db.Query(OrderSql + @"
            WHERE (@kh IS NULL OR d.MaKH = @kh) AND (@st IS NULL OR d.TrangThai = @st)
              AND (@q IS NULL OR d.MaDH LIKE @q OR kh.HoTen LIKE @q OR nd.SDT LIKE @q)
            ORDER BY d.NgayDat DESC",
            ("kh", maKH), ("st", string.IsNullOrEmpty(status) ? null : status),
            ("q", string.IsNullOrWhiteSpace(q) ? null : "%" + q.Trim() + "%")).Select(MapOrder).ToList();
        var pays = _db.Query("SELECT * FROM ThanhToan ORDER BY MaTT").Select(MapPay).ToList();
        foreach (var o in list)
        {
            o.Payment = pays.LastOrDefault(p => p.MaDH == o.MaDH);
        }
        return list;
    }

    public Order? Order(string maDH, string? maKH = null)
    {
        var o = _db.Query(OrderSql + " WHERE d.MaDH = @dh AND (@kh IS NULL OR d.MaKH = @kh)", ("dh", maDH), ("kh", maKH))
                   .Select(MapOrder).FirstOrDefault();
        if (o == null)
        {
            return null;
        }
        o.Lines = _db.Query(@"SELECT ct.MaSP, sp.TenSP, sp.LoaiSP, sp.MaDM, sp.HinhAnh, ct.SoLuong, ct.DonGia, ct.ThanhTien,
                                     (SELECT COUNT(*) FROM DanhGia g WHERE g.MaDH = ct.MaDH AND g.MaSP = ct.MaSP) AS DaDG
                              FROM ChiTietDonHang ct JOIN SanPham sp ON sp.MaSP = ct.MaSP
                              WHERE ct.MaDH = @dh ORDER BY ct.MaCTDH", ("dh", maDH))
            .Select(r => new OrderLine
            {
                MaSP = r.S("MaSP"), TenSP = r.S("TenSP"), LoaiSP = r.S("LoaiSP"), MaDM = r.S("MaDM"), HinhAnh = r.Sn("HinhAnh"),
                SoLuong = r.I("SoLuong"), DonGia = r.M("DonGia"), ThanhTien = r.M("ThanhTien"), DaDanhGia = r.I("DaDG") > 0,
            }).ToList();
        o.Payment = _db.Query("SELECT * FROM ThanhToan WHERE MaDH = @dh ORDER BY MaTT DESC", ("dh", maDH)).Select(MapPay).FirstOrDefault();
        var rq = _db.One("SELECT * FROM YeuCauDoiTra WHERE MaDH = @dh ORDER BY NgayTao DESC", ("dh", maDH));
        if (rq != null)
        {
            o.Request = new ReturnRequest
            {
                MaYC = rq.S("MaYC"), MaDH = maDH, LoaiYeuCau = rq.S("LoaiYeuCau"), LyDo = rq.S("LyDo"),
                TrangThai = rq.S("TrangThai"), NgayTao = rq.T("NgayTao"),
            };
        }
        return o;
    }

    // =================================================================
    // XỬ LÝ ĐƠN (nhân viên) VÀ HỦY ĐƠN
    // =================================================================
    /// <summary>
    /// Chuyển trạng thái đơn. Quy tắc:
    /// ChoXacNhan → DangGiao (đơn ví điện tử phải thanh toán xong), DangGiao → HoanThanh (đơn tiền mặt: ghi nhận đã thu tiền),
    /// ChoXacNhan / DangGiao → DaHuy.
    /// </summary>
    public string? ChangeStatus(string maDH, string newStatus, string? maNV, string? byCustomer = null)
    {
        var o = Order(maDH, byCustomer);
        if (o == null)
        {
            return "Không tìm thấy đơn hàng.";
        }
        var pay = o.Payment;
        switch (o.TrangThai, newStatus)
        {
            case ("ChoXacNhan", "DangGiao"):
                if (!o.HasPhysical)
                {
                    return "Đơn chỉ có e-book không cần giao hàng.";
                }
                if (pay?.PhuongThuc == "ViDienTu" && pay.TrangThai != "ThanhCong")
                {
                    return "Đơn thanh toán ví điện tử chưa được thanh toán.";
                }
                _db.Exec("UPDATE DonHang SET TrangThai = N'DangGiao', MaNV = @nv WHERE MaDH = @dh", ("nv", maNV), ("dh", maDH));
                return null;

            case ("DangGiao", "HoanThanh"):
                _db.Tx(s =>
                {
                    s.Exec("UPDATE DonHang SET TrangThai = N'HoanThanh', MaNV = COALESCE(MaNV, @nv) WHERE MaDH = @dh", ("nv", maNV), ("dh", maDH));
                    if (pay != null && pay.TrangThai != "ThanhCong")
                    {
                        s.Exec("UPDATE ThanhToan SET TrangThai = N'ThanhCong', NgayThanhToan = @now WHERE MaTT = @tt",
                            ("now", DateTime.Now), ("tt", pay.MaTT));
                    }
                    GrantEBooks(s, maDH);
                });
                return null;

            case ("ChoXacNhan" or "DangGiao", "DaHuy"):
                if (byCustomer != null && o.TrangThai != "ChoXacNhan")
                {
                    return "Đơn đã được giao cho đơn vị vận chuyển, không thể tự hủy. Liên hệ nhân viên để được hỗ trợ.";
                }
                Cancel(o, maNV);
                return null;

            default:
                return $"Không thể chuyển đơn từ \"{Labels.Order(o.TrangThai)}\" sang \"{Labels.Order(newStatus)}\".";
        }
    }

    /// <summary>Hủy đơn: hoàn kho, hoàn lượt voucher, thu hồi e-book; đã thanh toán ví thì hoàn tiền vào ví khách.</summary>
    private void Cancel(Order o, string? maNV)
    {
        _db.Tx(s =>
        {
            s.Exec("UPDATE DonHang SET TrangThai = N'DaHuy', MaNV = COALESCE(MaNV, @nv) WHERE MaDH = @dh", ("nv", maNV), ("dh", o.MaDH));
            foreach (var l in o.Lines.Where(l => l.LoaiSP != "EBook"))
            {
                s.Exec("UPDATE SanPham SET SoLuongTon = SoLuongTon + @sl WHERE MaSP = @sp", ("sl", l.SoLuong), ("sp", l.MaSP));
            }
            if (o.MaKM != null)
            {
                s.Exec("UPDATE KhuyenMai SET SoLuongCon = SoLuongCon + 1 WHERE MaKM = @km", ("km", o.MaKM));
            }
            s.Exec("UPDATE ThuVienSo SET TrangThai = N'BiThuHoi' WHERE MaDH = @dh", ("dh", o.MaDH));
            if (o.Payment?.TrangThai == "ThanhCong")
            {
                s.Exec("UPDATE KhachHang SET SoDuVi = SoDuVi + @tien WHERE MaKH = @kh", ("tien", o.TongTien), ("kh", o.MaKH));
            }
            else if (o.Payment != null)
            {
                s.Exec("UPDATE ThanhToan SET TrangThai = N'ThatBai' WHERE MaTT = @tt", ("tt", o.Payment.MaTT));
            }
        });
    }

    // =================================================================
    // ĐÁNH GIÁ, YÊU CẦU ĐỔI/TRẢ (phía khách hàng)
    // =================================================================
    public string? AddReview(string maKH, string maDH, string maSP, int stars, string? comment)
    {
        var o = Order(maDH, maKH);
        if (o == null || o.TrangThai != "HoanThanh")
        {
            return "Chỉ đánh giá được sản phẩm trong đơn đã hoàn thành.";
        }
        var line = o.Lines.FirstOrDefault(l => l.MaSP == maSP);
        if (line == null)
        {
            return "Sản phẩm không có trong đơn hàng.";
        }
        if (line.DaDanhGia)
        {
            return "Bạn đã đánh giá sản phẩm này cho đơn hàng này.";
        }
        if (stars is < 1 or > 5)
        {
            return "Chọn số sao từ 1 đến 5.";
        }
        _db.Tx(s => s.Exec(@"INSERT INTO DanhGia (MaDG, MaKH, MaSP, MaDH, SoSao, BinhLuan, NgayDanhGia)
                             VALUES (@id, @kh, @sp, @dh, @sao, @bl, @now)",
            ("id", s.NextId("DanhGia", "MaDG", "DG", 6)), ("kh", maKH), ("sp", maSP), ("dh", maDH), ("sao", stars),
            ("bl", string.IsNullOrWhiteSpace(comment) ? null : comment.Trim()), ("now", DateTime.Now)));
        return null;
    }

    public string? RequestReturn(string maKH, string maDH, string type, string reason)
    {
        var o = Order(maDH, maKH);
        if (o == null || o.TrangThai != "HoanThanh")
        {
            return "Chỉ gửi yêu cầu đổi/trả cho đơn đã hoàn thành.";
        }
        if (!o.HasPhysical)
        {
            return "E-book không áp dụng đổi/trả.";
        }
        if (o.Request is { TrangThai: "ChoXuLy" or "DaDuyet" })
        {
            return "Đơn này đang có yêu cầu đổi/trả chưa xử lý xong.";
        }
        if (type is not ("TraHangHoanTien" or "DoiHang"))
        {
            return "Chọn loại yêu cầu.";
        }
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 10)
        {
            return "Mô tả lý do tối thiểu 10 ký tự.";
        }
        _db.Tx(s => s.Exec(@"INSERT INTO YeuCauDoiTra (MaYC, MaDH, MaKH, MaNV, LoaiYeuCau, LyDo, TrangThai, NgayTao)
                             VALUES (@id, @dh, @kh, NULL, @loai, @lydo, N'ChoXuLy', @now)",
            ("id", s.NextId("YeuCauDoiTra", "MaYC", "YC", 6)), ("dh", maDH), ("kh", maKH), ("loai", type),
            ("lydo", reason.Trim()), ("now", DateTime.Now)));
        return null;
    }

    // =================================================================
    // XML: hóa đơn (cho XSLT) và danh sách đơn theo DonHang.xsd
    // =================================================================
    public XDocument InvoiceXml(Order o) => new(
        new XElement("HoaDon",
            new XAttribute("MaDH", o.MaDH), new XAttribute("NgayDat", o.NgayDat.Dt()), new XAttribute("TrangThai", o.TrangThai),
            new XElement("KhachHang",
                new XElement("HoTen", o.HoTenKH), new XElement("SDT", o.SDT), new XElement("DiaChi", o.DiaChiGiao ?? "")),
            o.Lines.Select(l => new XElement("Dong",
                new XAttribute("MaSP", l.MaSP), new XAttribute("TenSP", l.TenSP), new XAttribute("LoaiSP", l.LoaiSP),
                new XAttribute("SoLuong", l.SoLuong), new XAttribute("DonGia", l.DonGia.ToString("0")),
                new XAttribute("ThanhTien", l.ThanhTien.ToString("0")))),
            new XElement("TamTinh", o.TamTinh.ToString("0")),
            new XElement("GiamGia", new XAttribute("MaCode", o.MaCode ?? ""), o.GiamGia.ToString("0")),
            new XElement("PhiVanChuyen", o.PhiVanChuyen.ToString("0")),
            new XElement("TongTien", o.TongTien.ToString("0")),
            new XElement("ThanhToan",
                new XAttribute("PhuongThuc", Labels.Method(o.Payment?.PhuongThuc ?? "")),
                new XAttribute("TrangThai", Labels.Pay(o.Payment?.TrangThai ?? "")))));

    /// <summary>Xuất các đơn hàng ra XML theo cấu trúc DonHang.xsd (LINQ to XML).</summary>
    public XDocument OrdersXml()
    {
        var orders = Orders().Select(o => Order(o.MaDH)!).ToList();
        return new XDocument(new XDeclaration("1.0", "utf-8", null),
            new XElement("DanhSachDonHang",
                orders.Select(o => new XElement("DonHang",
                    new XAttribute("MaDH", o.MaDH), new XAttribute("MaKH", o.MaKH),
                    new XAttribute("NgayDat", o.NgayDat.ToString("yyyy-MM-dd")), new XAttribute("TrangThai", o.TrangThai),
                    o.DiaChiGiao == null ? null : new XElement("DiaChiGiao", o.DiaChiGiao),
                    new XElement("ChiTiet", o.Lines.Select(l => new XElement("Dong",
                        new XAttribute("MaSP", l.MaSP), new XAttribute("SoLuong", l.SoLuong),
                        new XAttribute("DonGia", l.DonGia.ToString("0"))))),
                    new XElement("PhiVanChuyen", o.PhiVanChuyen.ToString("0")),
                    new XElement("ThanhToan",
                        new XAttribute("PhuongThuc", o.Payment?.PhuongThuc ?? "TienMat"),
                        new XAttribute("TrangThai", o.Payment?.TrangThai ?? "ChoThanhToan"))))));
    }
}

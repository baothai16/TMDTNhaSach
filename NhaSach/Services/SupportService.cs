using System.Text.RegularExpressions;
using NhaSach.Infrastructure;
using NhaSach.Models;

namespace NhaSach.Services;

/// <summary>Module 7 (phần hậu mãi, hỗ trợ): xử lý đổi/trả, chatbot trả lời theo quy tắc, nhân viên trả lời khách.</summary>
public partial class SupportService
{
    private readonly Db _db;
    private readonly CatalogService _catalog;
    private readonly OrderService _orders;

    public SupportService(Db db, CatalogService catalog, OrderService orders)
    {
        _db = db;
        _catalog = catalog;
        _orders = orders;
    }

    // =================================================================
    // ĐỔI / TRẢ HÀNG (nhân viên)
    // =================================================================
    public List<ReturnRequest> Returns(string? status = null) =>
        _db.Query(@"SELECT yc.*, kh.HoTen AS HoTenKH, nv.HoTen AS TenNV, d.TongTien AS TongTienDon
                    FROM YeuCauDoiTra yc
                    JOIN KhachHang kh ON kh.MaKH = yc.MaKH
                    JOIN DonHang d ON d.MaDH = yc.MaDH
                    LEFT JOIN NhanVien nv ON nv.MaNV = yc.MaNV
                    WHERE (@st IS NULL OR yc.TrangThai = @st)
                    ORDER BY yc.NgayTao DESC", ("st", string.IsNullOrEmpty(status) ? null : status))
           .Select(r => new ReturnRequest
           {
               MaYC = r.S("MaYC"), MaDH = r.S("MaDH"), MaKH = r.S("MaKH"), HoTenKH = r.S("HoTenKH"), MaNV = r.Sn("MaNV"),
               TenNV = r.Sn("TenNV"), LoaiYeuCau = r.S("LoaiYeuCau"), LyDo = r.S("LyDo"), TrangThai = r.S("TrangThai"),
               NgayTao = r.T("NgayTao"), TongTienDon = r.M("TongTienDon"),
           }).ToList();

    public ReturnRequest? Return(string id) => Returns().FirstOrDefault(r => r.MaYC == id);

    /// <summary>
    /// ChoXuLy → DaDuyet / TuChoi; DaDuyet → HoanTat.
    /// Hoàn tất yêu cầu trả hàng: nhập lại kho hàng vật lý và hoàn tiền hàng vật lý vào ví của khách.
    /// </summary>
    public string? Process(string maYC, string action, string maNV)
    {
        var rq = Return(maYC);
        if (rq == null)
        {
            return "Không tìm thấy yêu cầu.";
        }
        var next = (rq.TrangThai, action) switch
        {
            ("ChoXuLy", "duyet") => "DaDuyet",
            ("ChoXuLy", "tuchoi") => "TuChoi",
            ("DaDuyet", "hoantat") => "HoanTat",
            _ => null,
        };
        if (next == null)
        {
            return "Thao tác không hợp lệ với trạng thái hiện tại.";
        }
        var order = _orders.Order(rq.MaDH)!;
        _db.Tx(s =>
        {
            s.Exec("UPDATE YeuCauDoiTra SET TrangThai = @tt, MaNV = @nv WHERE MaYC = @id", ("tt", next), ("nv", maNV), ("id", maYC));
            if (next == "HoanTat" && rq.LoaiYeuCau == "TraHangHoanTien")
            {
                var physical = order.Lines.Where(l => l.LoaiSP != "EBook").ToList();
                foreach (var l in physical)
                {
                    s.Exec("UPDATE SanPham SET SoLuongTon = SoLuongTon + @sl WHERE MaSP = @sp", ("sl", l.SoLuong), ("sp", l.MaSP));
                }
                s.Exec("UPDATE KhachHang SET SoDuVi = SoDuVi + @tien WHERE MaKH = @kh",
                    ("tien", physical.Sum(l => l.ThanhTien)), ("kh", rq.MaKH));
            }
        });
        return null;
    }

    // =================================================================
    // CHAT HỖ TRỢ
    // =================================================================
    private static ChatMessage Map(Row r) => new()
    {
        MaChat = r.S("MaChat"), MaKH = r.Sn("MaKH"), HoTenKH = r.Sn("HoTenKH"), MaNV = r.Sn("MaNV"), TenNV = r.Sn("TenNV"),
        NoiDungHoi = r.S("NoiDungHoi"), NoiDungTraLoi = r.S("NoiDungTraLoi"), LoaiHoTro = r.S("LoaiHoTro"), ThoiGian = r.T("ThoiGian"),
    };

    private const string ChatSql = @"
        SELECT c.*, kh.HoTen AS HoTenKH, nv.HoTen AS TenNV
        FROM LichSuChatAI c LEFT JOIN KhachHang kh ON kh.MaKH = c.MaKH LEFT JOIN NhanVien nv ON nv.MaNV = c.MaNV";

    /// <summary>Lịch sử chat của khách hàng, hoặc của khách vãng lai theo danh sách mã tin nhắn lưu ở cookie.</summary>
    public List<ChatMessage> History(string? maKH, IEnumerable<string> guestIds)
    {
        if (maKH != null)
        {
            return _db.Query(ChatSql + " WHERE c.MaKH = @kh ORDER BY c.ThoiGian, c.MaChat", ("kh", maKH)).Select(Map).ToList();
        }
        var ids = guestIds.Where(i => Regex.IsMatch(i, @"^CH\d{6}$")).ToHashSet();
        if (ids.Count == 0)
        {
            return new();
        }
        return _db.Query(ChatSql + " WHERE c.MaKH IS NULL ORDER BY c.ThoiGian, c.MaChat").Select(Map)
                  .Where(m => ids.Contains(m.MaChat)).ToList();
    }

    public List<ChatMessage> Conversations(bool pendingOnly) =>
        _db.Query(ChatSql + " WHERE (@p = 0 OR (c.LoaiHoTro = N'NhanVienHoTro' AND c.NoiDungTraLoi = N'')) ORDER BY c.ThoiGian DESC",
            ("p", pendingOnly ? 1 : 0)).Select(Map).ToList();

    public string? Reply(string maChat, string maNV, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "Nhập nội dung trả lời.";
        }
        var n = _db.Exec(@"UPDATE LichSuChatAI SET NoiDungTraLoi = @tl, MaNV = @nv
                           WHERE MaChat = @id AND LoaiHoTro = N'NhanVienHoTro' AND NoiDungTraLoi = N''",
            ("tl", text.Trim()), ("nv", maNV), ("id", maChat));
        return n == 0 ? "Câu hỏi không tồn tại hoặc đã được trả lời." : null;
    }

    /// <summary>Khách gửi câu hỏi: chatbot trả lời theo quy tắc, lưu vào LichSuChatAI. Trả về mã tin nhắn.</summary>
    public string Ask(string? maKH, string question)
    {
        question = question.Trim();
        if (question.Length > 1000)
        {
            question = question[..1000];
        }
        var (answer, type) = Answer(maKH, question);
        return _db.Tx(s =>
        {
            var id = s.NextId("LichSuChatAI", "MaChat", "CH", 6);
            s.Exec(@"INSERT INTO LichSuChatAI (MaChat, MaKH, MaNV, NoiDungHoi, NoiDungTraLoi, LoaiHoTro, ThoiGian)
                     VALUES (@id, @kh, NULL, @hoi, @tl, @loai, @now)",
                ("id", id), ("kh", maKH), ("hoi", question), ("tl", answer), ("loai", type), ("now", DateTime.Now));
            return id;
        });
    }

    private static readonly string[] StopWords =
    {
        "co", "khong", "sach", "cuon", "quyen", "cho", "toi", "minh", "ban", "muon", "tim", "mua", "can", "hoi", "ve",
        "nao", "gi", "la", "cua", "nha", "shop", "oi", "a", "ah", "voi", "duoc", "con", "hang", "khong?", "truyen", "tap",
    };

    /// <summary>Chatbot trả lời theo quy tắc từ khóa (không dùng dịch vụ AI bên ngoài).</summary>
    private (string Answer, string Type) Answer(string? maKH, string question)
    {
        var t = Text.Plain(question);

        if (t.Contains("nhan vien") || t.Contains("gap nguoi") || t.Contains("tu van vien"))
        {
            return ("", "NhanVienHoTro"); // để trống: chờ nhân viên trả lời
        }

        var code = DhRx().Match(question.ToUpperInvariant());
        if (code.Success || t.Contains("don hang") || t.Contains("don cua toi") || t.Contains("tra cuu don"))
        {
            if (maKH == null)
            {
                return ("Bạn cần đăng nhập để tra cứu đơn hàng của mình.", "TraCuuDonHang");
            }
            var orders = _orders.Orders(maKH);
            if (code.Success)
            {
                orders = orders.Where(o => o.MaDH == code.Value).ToList();
                if (orders.Count == 0)
                {
                    return ($"Không tìm thấy đơn {code.Value} trong tài khoản của bạn.", "TraCuuDonHang");
                }
            }
            if (orders.Count == 0)
            {
                return ("Bạn chưa có đơn hàng nào.", "TraCuuDonHang");
            }
            var lines = orders.Take(3).Select(o =>
                $"Đơn {o.MaDH} ({o.NgayDat.D()}, {o.TongTien.Vnd()}): {Labels.Order(o.TrangThai)}, thanh toán: {Labels.Pay(o.Payment?.TrangThai ?? "")}.");
            return (string.Join(" ", lines), "TraCuuDonHang");
        }

        if (t.Contains("voucher") || t.Contains("khuyen mai") || t.Contains("ma giam") || t.Contains("giam gia"))
        {
            var now = DateTime.Now;
            var active = _orders.Promotions().Where(p => p.Active(now)).ToList();
            return (active.Count == 0
                ? "Hiện chưa có chương trình khuyến mãi nào."
                : "Mã đang áp dụng: " + string.Join("; ", active.Select(p =>
                    $"{p.MaCode} – giảm {p.PhanTramGiam:0.#}%{(p.GiamToiDa.HasValue ? " tối đa " + p.GiamToiDa.Value.Vnd() : "")}, đến {p.NgayKetThuc.D()}")) + ".",
                "ChatbotAI");
        }

        if (t.Contains("ship") || t.Contains("van chuyen") || t.Contains("giao hang") || t.Contains("phi giao"))
        {
            return ($"Phí giao hàng {OrderService.ShippingFee.Vnd()}, miễn phí cho đơn từ {OrderService.FreeShipFrom.Vnd()}. Đơn chỉ có e-book không tính phí giao hàng.",
                "ChatbotAI");
        }

        if (t.Contains("doi tra") || t.Contains("tra hang") || t.Contains("doi hang") || t.Contains("hoan tien"))
        {
            return ("Sau khi đơn hoàn thành, bạn mở chi tiết đơn và chọn \"Yêu cầu đổi/trả\". Hàng trả được hoàn tiền vào ví tài khoản. E-book không áp dụng đổi/trả.",
                "ChatbotAI");
        }

        if (t.Contains("e-book") || t.Contains("ebook") || t.Contains("doc thu") || t.Contains("sach dien tu"))
        {
            return ("Mỗi e-book cho đọc thử vài trang đầu. Sau khi thanh toán, e-book nằm trong mục Thư viện của bạn để đọc online; e-book cho phép tải thì tải được theo số thiết bị tối đa.",
                "ChatbotAI");
        }

        // Tìm sản phẩm theo từ khóa (không phân biệt dấu)
        var words = t.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                     .Select(w => w.Trim('?', '.', ',', '!'))
                     .Where(w => w.Length >= 2 && !StopWords.Contains(w)).ToList();
        if (words.Count > 0)
        {
            var hits = _catalog.Search()
                .Select(p => (p, score: words.Count(w => Text.Plain($"{p.TenSP} {p.TacGia} {p.ThuongHieu} {p.TenDM}").Contains(w))))
                .Where(x => x.score > 0)
                .OrderByDescending(x => x.score).ThenBy(x => x.p.TenSP)
                .Take(4).ToList();
            var best = hits.Count > 0 ? hits[0].score : 0;
            hits = hits.Where(x => x.score == best).ToList();
            if (hits.Count > 0)
            {
                return ("Mình tìm thấy: " + string.Join("; ", hits.Select(x =>
                    $"{x.p.TenSP} – {x.p.GiaBan.Vnd()}{(x.p.IsEBook ? " (e-book)" : x.p.InStock ? $" (còn {x.p.SoLuongTon})" : " (tạm hết hàng)")}")) + ".",
                    "ChatbotAI");
            }
        }

        return ("Mình chưa hiểu câu hỏi. Bạn có thể hỏi: tên sách hoặc tác giả, \"tra cứu đơn DH00001\", \"mã giảm giá\", \"phí giao hàng\", \"đổi trả\", hoặc gõ \"gặp nhân viên\".",
            "ChatbotAI");
    }

    [GeneratedRegex(@"DH\d{5}")]
    private static partial Regex DhRx();
}

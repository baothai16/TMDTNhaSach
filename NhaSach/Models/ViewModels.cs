namespace NhaSach.Models;

/// <summary>Bìa sản phẩm: ảnh thật nếu có, không có thì nền màu theo danh mục kèm icon theo loại.</summary>
public record CoverVm(string Title, string Group, string? Image, string Loai, string Size = "")
{
    public static CoverVm Of(Product p, string size = "plain") => new(p.TenSP, p.TenDM, p.HinhAnh, p.LoaiSP, size);

    public string Icon => Loai switch
    {
        "EBook" => "tablet-smartphone",
        "VatPham" => "package",
        _ => "book-open",
    };
}

public record EmptyVm(string Icon, string Message, string? ActionUrl = null, string? ActionText = null);

public class HomeVm
{
    public List<(string Title, string Url, List<Product> Items)> Sections { get; set; } = new();

    /// <summary>Khuyến mãi đang chạy hoặc sắp bắt đầu (còn lượt) – dùng cho banner và khối mã giảm giá.</summary>
    public List<Promotion> Promotions { get; set; } = new();

    /// <summary>Vài đầu sách mới nhất để giới thiệu trên banner.</summary>
    public List<Product> NewBooks { get; set; } = new();
}

public class CatalogVm
{
    public string? Q { get; set; }
    public string? Loai { get; set; }
    public string? Dm { get; set; }
    public string? Sort { get; set; }
    public string Heading { get; set; } = "Tất cả sản phẩm";
    public List<Category> Categories { get; set; } = new();
    public List<Product> Products { get; set; } = new();

    /// <summary>Tạo URL lọc, giữ các tham số đang chọn và ghi đè tham số truyền vào.</summary>
    public string Url(string? loai = "\0", string? dm = "\0", string? sort = "\0")
    {
        var ps = new List<string>();
        void Add(string k, string? v)
        {
            if (!string.IsNullOrEmpty(v))
            {
                ps.Add(k + "=" + Uri.EscapeDataString(v));
            }
        }
        Add("q", Q);
        Add("loai", loai == "\0" ? Loai : loai);
        Add("dm", dm == "\0" ? Dm : dm);
        Add("sort", sort == "\0" ? Sort : sort);
        return "/SanPham" + (ps.Count > 0 ? "?" + string.Join("&", ps) : "");
    }
}

public class DetailVm
{
    public Product Product { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
    public List<Product> Related { get; set; } = new();
    public bool Favorite { get; set; }
    public bool Owned { get; set; }
}

public class CheckoutVm
{
    public Cart Cart { get; set; } = new();
    public Profile? Profile { get; set; }
    public string? DiaChi { get; set; }
    public string? Voucher { get; set; }
    public string PhuongThuc { get; set; } = "TienMat";
    public decimal Discount { get; set; }
    public string? VoucherMessage { get; set; }
    public bool VoucherOk { get; set; }
    public decimal Shipping { get; set; }
    public decimal Total => Cart.TamTinh - Discount + Shipping;
    public List<string> Errors { get; set; } = new();
}

public class ReaderVm
{
    public Product Product { get; set; } = new();
    public List<List<string>> Pages { get; set; } = new();
    public int Page { get; set; }
    public int Total { get; set; }
    public bool Trial { get; set; }
    public LibraryItem? Item { get; set; }
}

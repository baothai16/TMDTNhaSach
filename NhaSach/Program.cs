using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.WebEncoders;
using NhaSach.Infrastructure;
using NhaSach.Services;

// Đọc/ghi số theo dạng chuẩn (dấu chấm thập phân) bất kể cài đặt vùng của Windows,
// để ô nhập "2.4" (MB) không bị hiểu thành 24. Tiền và ngày được định dạng riêng theo kiểu Việt Nam.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(o =>
{
    // Mọi form POST đều kiểm tra token chống giả mạo (CSRF)
    o.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute());
});
builder.Services.AddHttpContextAccessor();
// Giữ nguyên chữ tiếng Việt trong HTML (không mã hóa thành &#x...;)
builder.Services.Configure<WebEncoderOptions>(o => o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/TaiKhoan/DangNhap";
        o.AccessDeniedPath = "/TaiKhoan/KhongCoQuyen";
        o.ExpireTimeSpan = TimeSpan.FromDays(7);
        o.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();

// Truy cập CSDL và các module nghiệp vụ
builder.Services.AddSingleton<Db>();
builder.Services.AddScoped<XmlService>();
builder.Services.AddScoped<AccountService>();    // 1. Tài khoản & phân quyền
builder.Services.AddScoped<CatalogService>();    // 2. Danh mục & sản phẩm
builder.Services.AddScoped<InventoryService>();  // 3. Kho & nhập hàng
builder.Services.AddScoped<CartService>();       // 4. Giỏ hàng & yêu thích
builder.Services.AddScoped<OrderService>();      // 5. Đặt hàng, thanh toán & khuyến mãi
builder.Services.AddScoped<LibraryService>();    // 6. Thư viện e-book
builder.Services.AddScoped<SupportService>();    // 7. Hậu mãi, hỗ trợ
builder.Services.AddScoped<ReportService>();     //    & thống kê

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Loi");
}
app.UseStatusCodePagesWithReExecute("/Home/Loi", "?code={0}");

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

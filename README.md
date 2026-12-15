# Nhà sách Trang Mới – Quản lý nhà sách trực tuyến (Nhóm 6 – Công nghệ XML)

Website bán sách in, truyện tranh, vật phẩm và e-book, làm theo thiết kế trong báo cáo nhóm
(BFC 7 nhóm chức năng, DFD, CSDL 22 bảng, các tài liệu XML/XSD/XSLT).

- ASP.NET Core MVC (.NET 10), C#, Razor
- SQL Server (ADO.NET, thư viện `Microsoft.Data.SqlClient`)
- XML: XSD, XSLT, XPath, LINQ to XML, `FOR XML PATH`, kiểu `xml` của SQL Server, RSS 2.0

---

## 1. Cài đặt và chạy

**Cần có:** Visual Studio 2026 (workload *ASP.NET and web development*), .NET 10 SDK, SQL Server + SSMS.

1. **Tạo CSDL** – mở SSMS, kết nối tới SQL Server, lần lượt mở và chạy (F5):
   - `NhaSach/Database/01_TaoCSDL.sql` – tạo CSDL `NhaSachDB`, 22 bảng và dữ liệu mẫu
     (chạy lại file này sẽ xóa và tạo lại CSDL – dùng khi muốn trả dữ liệu về ban đầu);
   - `NhaSach/Database/02_ThuTuc_XML.sql` – tạo 2 thủ tục `sp_XuatNhaSachXML`, `sp_NhapPhieuTuXML`.
2. **Sửa chuỗi kết nối** trong `NhaSach/appsettings.json` cho đúng tên máy chủ SQL Server
   (xem tên ở ô *Server name* khi kết nối trong SSMS). Trong JSON, dấu `\` phải viết thành `\\`:

   | Tên máy chủ trong SSMS | Giá trị `Server=` |
   |---|---|
   | `.` hoặc `localhost` | `Server=.` |
   | `.\SQLEXPRESS` | `Server=.\\SQLEXPRESS` |
   | `DESKTOP-G1G4KDD\MSSQLSERVER02` | `Server=DESKTOP-G1G4KDD\\MSSQLSERVER02` (hoặc `.\\MSSQLSERVER02`) |

3. Mở `NhaSach.slnx` bằng Visual Studio, bấm **F5**. Lần build đầu Visual Studio tự tải gói NuGet
   `Microsoft.Data.SqlClient` (cần mạng).

**Tài khoản mẫu** (mật khẩu đều là `123456`):

| Tài khoản | Vai trò |
|---|---|
| `admin` | Quản trị viên |
| `nhanvien1`, `nhanvien2` | Nhân viên cửa hàng |
| `khach1`, `khach2`, `khach3` | Khách hàng |

**Voucher mẫu:** `SACHMOI10` (đến 31/12/2026), `GIANGSINH20` (15/12/2026 – 05/01/2027), `THANG10` (đã hết hạn).

---

## 2. Chức năng theo 7 nhóm (BFC)

| Nhóm | Khách vãng lai / khách hàng | Nhân viên / quản trị viên |
|---|---|---|
| 1. Tài khoản & phân quyền | Đăng ký, đăng nhập, khôi phục mật khẩu (xác thực bằng email/SĐT), hồ sơ, đổi mật khẩu | Khóa/mở khóa, tạo tài khoản nhân viên, đặt lại mật khẩu (QTV) |
| 2. Danh mục & sản phẩm | Duyệt theo loại/danh mục 2 cấp, tìm kiếm AJAX, xem chi tiết và đánh giá | Thêm/sửa/ngừng bán/xóa sách in, e-book, vật phẩm; ảnh; danh mục; ẩn đánh giá |
| 3. Kho & nhập hàng | – | Nhà cung cấp, lập phiếu nhập, **nhập phiếu từ file XML** (kiểm tra XSD), tồn kho |
| 4. Giỏ hàng & yêu thích | Giỏ tạm theo phiên (gộp vào tài khoản khi đăng nhập), giỏ hàng, yêu thích | – |
| 5. Đặt hàng, thanh toán, khuyến mãi | Đặt hàng, voucher, tiền mặt hoặc ví điện tử (cổng thanh toán mô phỏng), hủy đơn | Xác nhận – giao – hoàn thành – hủy đơn; quản lý voucher (QTV) |
| 6. Thư viện e-book | Đọc thử, nhận e-book sau thanh toán, đọc online (lưu trang đang đọc), tải về có giới hạn lượt | – |
| 7. Hậu mãi, hỗ trợ, thống kê | Yêu cầu đổi/trả, đánh giá, chat hỗ trợ, RSS sách mới | Duyệt đổi/trả (hoàn tiền vào ví), trả lời chat, thống kê doanh thu (QTV) |

Quy tắc nghiệp vụ chính:
- Đặt hàng trừ kho trong một giao dịch; hết hàng giữa chừng thì hủy toàn bộ.
- Đơn chỉ có e-book: không cần địa chỉ, không phí giao, phải thanh toán ví; trả tiền xong đơn tự hoàn thành.
- Đơn ví điện tử phải thanh toán xong mới được giao; đơn tiền mặt ghi nhận đã thu tiền khi hoàn thành.
- Hủy đơn: hoàn kho, hoàn lượt voucher, thu hồi e-book; đơn đã trả tiền được hoàn vào ví khách.
- Phí giao 20.000 ₫, miễn phí từ 300.000 ₫.

---

## 3. Phần XML (menu **XML** trong trang quản lý)

| Chức năng | Kỹ thuật | Tệp |
|---|---|---|
| CSDL → XML | Thủ tục `sp_XuatNhaSachXML` dùng `FOR XML PATH`, lưu `Data/Export/NhaSach.xml`, kiểm tra XSD | `Database/02_ThuTuc_XML.sql`, `Data/Schemas/NhaSach.xsd` |
| Hiển thị trên trình duyệt | XSLT: `xsl:key`, `xsl:for-each`, `xsl:if`, `format-number` | `Data/Xslt/SanPham_HTML.xslt` |
| RSS sách mới (`/Rss/SachMoi`) | XSLT sinh RSS 2.0 | `Data/Xslt/SachMoi_RSS.xslt` |
| Truy vấn XPath | `XPathEvaluate` trên file đã xuất | – |
| Kiểm tra hợp lệ | `XmlReader` + `XmlSchemaSet` (kiểu, mẫu, key/keyref) | `Data/Schemas/*.xsd` |
| Nhập phiếu từ XML → CSDL | Kiểm tra `PhieuNhap.xsd`, gọi `sp_NhapPhieuTuXML` (`nodes()`, `value()`) | `Data/Samples/PhieuNhap_*.xml` |
| Sửa XML → cập nhật CSDL | LINQ to XML sửa/xóa trên file, rồi ghi giá và trạng thái vào bảng `SanPham` | – |
| Đơn hàng → XML | LINQ to XML (`XElement`, `XAttribute`), kiểm tra `DonHang.xsd` | `Data/Schemas/DonHang.xsd` |
| Hóa đơn | XML hóa đơn → `HoaDon.xslt` | `Data/Xslt/HoaDon.xslt` |
| Tải e-book | Nội dung e-book lưu XML → `EBook_HTML.xslt` | `Data/EBooks/*.xml` |

---

## 4. Cấu trúc thư mục

```
NhaSach/
├─ Areas/Admin/            trang quản lý (Controllers + Views)
├─ Controllers/            trang khách hàng
├─ Services/               nghiệp vụ 7 module + XmlService
├─ Infrastructure/         Db (ADO.NET), phân quyền, băm mật khẩu, định dạng
├─ Models/                 lớp dữ liệu và ViewModel
├─ Views/                  giao diện khách hàng, layout dùng chung
├─ Data/Schemas  Xslt  Samples  EBooks  Export
├─ Database/               script SQL Server
└─ wwwroot/                CSS, JS (tìm kiếm AJAX), font Inter, icon Lucide, ảnh tải lên
```

---

## 5. Giới hạn của bản demo

- **Cổng thanh toán là mô phỏng:** trang thanh toán cho chọn *thành công* hoặc *hủy*, không kết nối VNPay/MoMo thật.
- **Chatbot trả lời theo quy tắc từ khóa** (tìm sách, tra cứu đơn, voucher, giao hàng, đổi trả), không gọi dịch vụ AI bên ngoài.
- **Khôi phục mật khẩu** xác thực bằng email/SĐT trùng khớp, không gửi mã OTP.
- **Nội dung e-book là văn bản minh họa**, không phải nội dung thật của tác phẩm; bản tải về là trang HTML.
- Sản phẩm mẫu chưa có ảnh (hiển thị bìa màu); thêm ảnh trong trang *Sản phẩm → Sửa*.

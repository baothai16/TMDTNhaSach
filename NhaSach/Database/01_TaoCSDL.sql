-- =====================================================================
-- NHÀ SÁCH TRỰC TUYẾN – Nhóm 6 – Công nghệ XML
-- Tạo CSDL NhaSachDB: 22 bảng + dữ liệu mẫu
-- Chạy trong SSMS: mở file, bấm Execute (F5). Chạy lại sẽ xóa và tạo lại CSDL.
-- Collation Vietnamese_CI_AI: so sánh không phân biệt hoa thường, không phân biệt dấu
-- =====================================================================
USE master;
GO
IF DB_ID(N'NhaSachDB') IS NOT NULL
BEGIN
    ALTER DATABASE NhaSachDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE NhaSachDB;
END
GO
CREATE DATABASE NhaSachDB COLLATE Vietnamese_CI_AI;
GO
USE NhaSachDB;
GO

-- Tài khoản đăng nhập dùng chung cho khách hàng, nhân viên và quản trị viên
CREATE TABLE NguoiDung
(
    MaND            NVARCHAR(10)    NOT NULL,
    TenDangNhap     NVARCHAR(50)    NOT NULL UNIQUE,
    MatKhau         NVARCHAR(255)   NOT NULL,
    Email           NVARCHAR(100)   NOT NULL UNIQUE,
    SDT             NVARCHAR(15)    NOT NULL,
    VaiTro          NVARCHAR(30)    NOT NULL,
    TrangThai       NVARCHAR(30)    NOT NULL,
    NgayTao         DATETIME        NOT NULL DEFAULT GETDATE(),
    CONSTRAINT PK_NguoiDung PRIMARY KEY (MaND),
    CONSTRAINT CK_NguoiDung_1 CHECK (VaiTro IN (N'KhachHang', N'NhanVien', N'QuanTriVien')),
    CONSTRAINT CK_NguoiDung_2 CHECK (TrangThai IN (N'HoatDong', N'BiKhoa'))
);
GO

-- Hồ sơ khách hàng
CREATE TABLE KhachHang
(
    MaKH            NVARCHAR(10)    NOT NULL,
    MaND            NVARCHAR(10)    NOT NULL,
    HoTen           NVARCHAR(100)   NOT NULL,
    GioiTinh        NVARCHAR(10)    NULL,
    NgaySinh        DATE            NULL,
    DiaChi          NVARCHAR(255)   NULL,
    SoDuVi          DECIMAL(18,0)   NOT NULL DEFAULT 0,
    CONSTRAINT PK_KhachHang PRIMARY KEY (MaKH),
    CONSTRAINT FK_KhachHang_MaND FOREIGN KEY (MaND) REFERENCES NguoiDung (MaND)
);
GO

-- Hồ sơ nhân viên cửa hàng
CREATE TABLE NhanVien
(
    MaNV            NVARCHAR(10)    NOT NULL,
    MaND            NVARCHAR(10)    NOT NULL,
    HoTen           NVARCHAR(100)   NOT NULL,
    ChucVu          NVARCHAR(50)    NOT NULL,
    DiaChi          NVARCHAR(255)   NULL,
    NgayVaoLam      DATE            NOT NULL,
    CONSTRAINT PK_NhanVien PRIMARY KEY (MaNV),
    CONSTRAINT FK_NhanVien_MaND FOREIGN KEY (MaND) REFERENCES NguoiDung (MaND)
);
GO

-- Danh mục nhiều cấp: Sách, Truyện tranh, Vật phẩm, E-book và các mục con
CREATE TABLE DanhMuc
(
    MaDM            NVARCHAR(10)    NOT NULL,
    MaDMCha         NVARCHAR(10)    NULL,
    TenDM           NVARCHAR(150)   NOT NULL,
    MoTa            NVARCHAR(500)   NULL,
    TrangThai       NVARCHAR(30)    NOT NULL,
    CONSTRAINT PK_DanhMuc PRIMARY KEY (MaDM),
    CONSTRAINT FK_DanhMuc_MaDMCha FOREIGN KEY (MaDMCha) REFERENCES DanhMuc (MaDM),
    CONSTRAINT CK_DanhMuc_1 CHECK (TrangThai IN (N'HienThi', N'An'))
);
GO

-- Thông tin chung của mọi sản phẩm
CREATE TABLE SanPham
(
    MaSP            NVARCHAR(10)    NOT NULL,
    MaDM            NVARCHAR(10)    NOT NULL,
    TenSP           NVARCHAR(250)   NOT NULL,
    LoaiSP          NVARCHAR(20)    NOT NULL,
    GiaBan          DECIMAL(18,0)   NOT NULL,
    SoLuongTon      INT             NULL,
    HinhAnh         NVARCHAR(255)   NULL,
    MoTa            NVARCHAR(1000)  NULL,
    TrangThai       NVARCHAR(30)    NOT NULL,
    NgayTao         DATETIME        NOT NULL DEFAULT GETDATE(),
    CONSTRAINT PK_SanPham PRIMARY KEY (MaSP),
    CONSTRAINT FK_SanPham_MaDM FOREIGN KEY (MaDM) REFERENCES DanhMuc (MaDM),
    CONSTRAINT CK_SanPham_1 CHECK (LoaiSP IN (N'SachIn', N'EBook', N'VatPham')),
    CONSTRAINT CK_SanPham_2 CHECK (TrangThai IN (N'DangBan', N'NgungBan')),
    CONSTRAINT CK_SanPham_3 CHECK (GiaBan >= 0),
    CONSTRAINT CK_SanPham_4 CHECK (SoLuongTon IS NULL OR SoLuongTon >= 0)
);
GO

-- Thông tin xuất bản, dùng cho sách in, truyện tranh và e-book
CREATE TABLE ThongTinSach
(
    MaSP            NVARCHAR(10)    NOT NULL,
    ISBN            NVARCHAR(20)    NULL,
    TacGia          NVARCHAR(150)   NOT NULL,
    DichGia         NVARCHAR(150)   NULL,
    NhaXuatBan      NVARCHAR(150)   NOT NULL,
    NamXuatBan      INT             NULL,
    SoTrang         INT             NULL,
    NgonNgu         NVARCHAR(30)    NOT NULL,
    LoaiBia         NVARCHAR(30)    NULL,
    CONSTRAINT PK_ThongTinSach PRIMARY KEY (MaSP),
    CONSTRAINT FK_ThongTinSach_MaSP FOREIGN KEY (MaSP) REFERENCES SanPham (MaSP)
);
GO

-- Thông tin riêng của vật phẩm
CREATE TABLE ThongTinVatPham
(
    MaSP            NVARCHAR(10)    NOT NULL,
    ThuongHieu      NVARCHAR(100)   NULL,
    ChatLieu        NVARCHAR(100)   NULL,
    KichThuoc       NVARCHAR(50)    NULL,
    XuatXu          NVARCHAR(50)    NULL,
    CONSTRAINT PK_ThongTinVatPham PRIMARY KEY (MaSP),
    CONSTRAINT FK_ThongTinVatPham_MaSP FOREIGN KEY (MaSP) REFERENCES SanPham (MaSP)
);
GO

-- Thông tin tệp e-book
CREATE TABLE ThongTinEBook
(
    MaSP            NVARCHAR(10)    NOT NULL,
    DinhDang        NVARCHAR(10)    NOT NULL,
    DungLuongMB     DECIMAL(8,2)    NOT NULL,
    DuongDanFile    NVARCHAR(255)   NOT NULL,
    SoTrangDocThu   INT             NOT NULL,
    SoThietBiToiDa  INT             NOT NULL,
    ChoPhepTai      BIT             NOT NULL,
    CONSTRAINT PK_ThongTinEBook PRIMARY KEY (MaSP),
    CONSTRAINT FK_ThongTinEBook_MaSP FOREIGN KEY (MaSP) REFERENCES SanPham (MaSP),
    CONSTRAINT CK_ThongTinEBook_1 CHECK (DinhDang IN (N'PDF', N'EPUB'))
);
GO

-- Nhà phát hành, nhà xuất bản cung cấp hàng
CREATE TABLE NhaCungCap
(
    MaNCC           NVARCHAR(10)    NOT NULL,
    TenNCC          NVARCHAR(150)   NOT NULL,
    DiaChi          NVARCHAR(255)   NULL,
    SDT             NVARCHAR(15)    NOT NULL,
    Email           NVARCHAR(100)   NULL,
    CONSTRAINT PK_NhaCungCap PRIMARY KEY (MaNCC)
);
GO

-- Phiếu nhập hàng từ nhà cung cấp
CREATE TABLE PhieuNhap
(
    MaPN            NVARCHAR(10)    NOT NULL,
    MaNCC           NVARCHAR(10)    NOT NULL,
    MaNV            NVARCHAR(10)    NOT NULL,
    NgayNhap        DATETIME        NOT NULL,
    NguonNhap       NVARCHAR(20)    NOT NULL,
    TongTien        DECIMAL(18,0)   NOT NULL,
    CONSTRAINT PK_PhieuNhap PRIMARY KEY (MaPN),
    CONSTRAINT FK_PhieuNhap_MaNCC FOREIGN KEY (MaNCC) REFERENCES NhaCungCap (MaNCC),
    CONSTRAINT FK_PhieuNhap_MaNV FOREIGN KEY (MaNV) REFERENCES NhanVien (MaNV),
    CONSTRAINT CK_PhieuNhap_1 CHECK (NguonNhap IN (N'ThuCong', N'FileXML'))
);
GO

-- Các dòng hàng của phiếu nhập
CREATE TABLE ChiTietPhieuNhap
(
    MaCTPN          NVARCHAR(10)    NOT NULL,
    MaPN            NVARCHAR(10)    NOT NULL,
    MaSP            NVARCHAR(10)    NOT NULL,
    SoLuong         INT             NOT NULL,
    DonGiaNhap      DECIMAL(18,0)   NOT NULL,
    CONSTRAINT PK_ChiTietPhieuNhap PRIMARY KEY (MaCTPN),
    CONSTRAINT FK_ChiTietPhieuNhap_MaPN FOREIGN KEY (MaPN) REFERENCES PhieuNhap (MaPN),
    CONSTRAINT FK_ChiTietPhieuNhap_MaSP FOREIGN KEY (MaSP) REFERENCES SanPham (MaSP),
    CONSTRAINT CK_ChiTietPhieuNhap_1 CHECK (SoLuong > 0),
    CONSTRAINT CK_ChiTietPhieuNhap_2 CHECK (DonGiaNhap > 0)
);
GO

-- Giỏ hàng tạm (theo phiên) hoặc giỏ hàng của khách hàng
CREATE TABLE GioHang
(
    MaGH            NVARCHAR(10)    NOT NULL,
    MaKH            NVARCHAR(10)    NULL,
    MaPhien         NVARCHAR(100)   NULL,
    NgayCapNhat     DATETIME        NOT NULL,
    CONSTRAINT PK_GioHang PRIMARY KEY (MaGH),
    CONSTRAINT FK_GioHang_MaKH FOREIGN KEY (MaKH) REFERENCES KhachHang (MaKH)
);
GO

-- Sản phẩm trong giỏ hàng
CREATE TABLE ChiTietGioHang
(
    MaCTGH          NVARCHAR(10)    NOT NULL,
    MaGH            NVARCHAR(10)    NOT NULL,
    MaSP            NVARCHAR(10)    NOT NULL,
    SoLuong         INT             NOT NULL,
    DonGia          DECIMAL(18,0)   NOT NULL,
    CONSTRAINT PK_ChiTietGioHang PRIMARY KEY (MaCTGH),
    CONSTRAINT FK_ChiTietGioHang_MaGH FOREIGN KEY (MaGH) REFERENCES GioHang (MaGH),
    CONSTRAINT FK_ChiTietGioHang_MaSP FOREIGN KEY (MaSP) REFERENCES SanPham (MaSP),
    CONSTRAINT CK_ChiTietGioHang_1 CHECK (SoLuong > 0)
);
GO

-- Sản phẩm khách hàng đánh dấu yêu thích
CREATE TABLE YeuThich
(
    MaYT            NVARCHAR(10)    NOT NULL,
    MaKH            NVARCHAR(10)    NOT NULL,
    MaSP            NVARCHAR(10)    NOT NULL,
    NgayThem        DATETIME        NOT NULL,
    CONSTRAINT PK_YeuThich PRIMARY KEY (MaYT),
    CONSTRAINT FK_YeuThich_MaKH FOREIGN KEY (MaKH) REFERENCES KhachHang (MaKH),
    CONSTRAINT FK_YeuThich_MaSP FOREIGN KEY (MaSP) REFERENCES SanPham (MaSP)
);
GO

-- Chương trình khuyến mãi / voucher
CREATE TABLE KhuyenMai
(
    MaKM            NVARCHAR(10)    NOT NULL,
    MaCode          NVARCHAR(30)    NOT NULL UNIQUE,
    TenCT           NVARCHAR(150)   NOT NULL,
    PhanTramGiam    DECIMAL(5,2)    NOT NULL,
    GiamToiDa       DECIMAL(18,0)   NULL,
    NgayBatDau      DATETIME        NOT NULL,
    NgayKetThuc     DATETIME        NOT NULL,
    SoLuongCon      INT             NOT NULL,
    CONSTRAINT PK_KhuyenMai PRIMARY KEY (MaKM),
    CONSTRAINT CK_KhuyenMai_1 CHECK (PhanTramGiam > 0 AND PhanTramGiam <= 100),
    CONSTRAINT CK_KhuyenMai_2 CHECK (NgayKetThuc >= NgayBatDau),
    CONSTRAINT CK_KhuyenMai_3 CHECK (SoLuongCon >= 0)
);
GO

-- Đơn đặt hàng
CREATE TABLE DonHang
(
    MaDH            NVARCHAR(10)    NOT NULL,
    MaKH            NVARCHAR(10)    NOT NULL,
    MaNV            NVARCHAR(10)    NULL,
    MaKM            NVARCHAR(10)    NULL,
    NgayDat         DATETIME        NOT NULL,
    DiaChiGiao      NVARCHAR(255)   NULL,
    PhiVanChuyen    DECIMAL(18,0)   NOT NULL DEFAULT 0,
    TongTien        DECIMAL(18,0)   NOT NULL,
    TrangThai       NVARCHAR(50)    NOT NULL,
    CONSTRAINT PK_DonHang PRIMARY KEY (MaDH),
    CONSTRAINT FK_DonHang_MaKH FOREIGN KEY (MaKH) REFERENCES KhachHang (MaKH),
    CONSTRAINT FK_DonHang_MaNV FOREIGN KEY (MaNV) REFERENCES NhanVien (MaNV),
    CONSTRAINT FK_DonHang_MaKM FOREIGN KEY (MaKM) REFERENCES KhuyenMai (MaKM),
    CONSTRAINT CK_DonHang_1 CHECK (TrangThai IN (N'ChoXacNhan', N'DangGiao', N'HoanThanh', N'DaHuy'))
);
GO

-- Các dòng hàng của đơn hàng
CREATE TABLE ChiTietDonHang
(
    MaCTDH          NVARCHAR(10)    NOT NULL,
    MaDH            NVARCHAR(10)    NOT NULL,
    MaSP            NVARCHAR(10)    NOT NULL,
    SoLuong         INT             NOT NULL,
    DonGia          DECIMAL(18,0)   NOT NULL,
    ThanhTien       DECIMAL(18,0)   NOT NULL,
    CONSTRAINT PK_ChiTietDonHang PRIMARY KEY (MaCTDH),
    CONSTRAINT FK_ChiTietDonHang_MaDH FOREIGN KEY (MaDH) REFERENCES DonHang (MaDH),
    CONSTRAINT FK_ChiTietDonHang_MaSP FOREIGN KEY (MaSP) REFERENCES SanPham (MaSP),
    CONSTRAINT CK_ChiTietDonHang_1 CHECK (SoLuong > 0)
);
GO

-- Giao dịch thanh toán của đơn hàng
CREATE TABLE ThanhToan
(
    MaTT            NVARCHAR(10)    NOT NULL,
    MaDH            NVARCHAR(10)    NOT NULL,
    PhuongThuc      NVARCHAR(50)    NOT NULL,
    SoTien          DECIMAL(18,0)   NOT NULL,
    MaGiaoDich      NVARCHAR(100)   NULL,
    TrangThai       NVARCHAR(50)    NOT NULL,
    NgayThanhToan   DATETIME        NULL,
    CONSTRAINT PK_ThanhToan PRIMARY KEY (MaTT),
    CONSTRAINT FK_ThanhToan_MaDH FOREIGN KEY (MaDH) REFERENCES DonHang (MaDH),
    CONSTRAINT CK_ThanhToan_1 CHECK (PhuongThuc IN (N'ViDienTu', N'TienMat')),
    CONSTRAINT CK_ThanhToan_2 CHECK (TrangThai IN (N'ChoThanhToan', N'ThanhCong', N'ThatBai'))
);
GO

-- Quyền đọc e-book của khách hàng sau khi mua
CREATE TABLE ThuVienSo
(
    MaTV            NVARCHAR(10)    NOT NULL,
    MaKH            NVARCHAR(10)    NOT NULL,
    MaSP            NVARCHAR(10)    NOT NULL,
    MaDH            NVARCHAR(10)    NOT NULL,
    NgayCap         DATETIME        NOT NULL,
    SoLanTai        INT             NOT NULL DEFAULT 0,
    TrangDocCuoi    INT             NOT NULL DEFAULT 0,
    TrangThai       NVARCHAR(30)    NOT NULL,
    CONSTRAINT PK_ThuVienSo PRIMARY KEY (MaTV),
    CONSTRAINT FK_ThuVienSo_MaKH FOREIGN KEY (MaKH) REFERENCES KhachHang (MaKH),
    CONSTRAINT FK_ThuVienSo_MaSP FOREIGN KEY (MaSP) REFERENCES SanPham (MaSP),
    CONSTRAINT FK_ThuVienSo_MaDH FOREIGN KEY (MaDH) REFERENCES DonHang (MaDH),
    CONSTRAINT CK_ThuVienSo_1 CHECK (TrangThai IN (N'ConHieuLuc', N'BiThuHoi'))
);
GO

-- Yêu cầu đổi hàng / trả hàng hoàn tiền (chỉ áp dụng hàng vật lý)
CREATE TABLE YeuCauDoiTra
(
    MaYC            NVARCHAR(10)    NOT NULL,
    MaDH            NVARCHAR(10)    NOT NULL,
    MaKH            NVARCHAR(10)    NOT NULL,
    MaNV            NVARCHAR(10)    NULL,
    LoaiYeuCau      NVARCHAR(30)    NOT NULL,
    LyDo            NVARCHAR(500)   NOT NULL,
    TrangThai       NVARCHAR(50)    NOT NULL,
    NgayTao         DATETIME        NOT NULL,
    CONSTRAINT PK_YeuCauDoiTra PRIMARY KEY (MaYC),
    CONSTRAINT FK_YeuCauDoiTra_MaDH FOREIGN KEY (MaDH) REFERENCES DonHang (MaDH),
    CONSTRAINT FK_YeuCauDoiTra_MaKH FOREIGN KEY (MaKH) REFERENCES KhachHang (MaKH),
    CONSTRAINT FK_YeuCauDoiTra_MaNV FOREIGN KEY (MaNV) REFERENCES NhanVien (MaNV),
    CONSTRAINT CK_YeuCauDoiTra_1 CHECK (LoaiYeuCau IN (N'TraHangHoanTien', N'DoiHang')),
    CONSTRAINT CK_YeuCauDoiTra_2 CHECK (TrangThai IN (N'ChoXuLy', N'DaDuyet', N'TuChoi', N'HoanTat'))
);
GO

-- Đánh giá của khách hàng đã mua sản phẩm
CREATE TABLE DanhGia
(
    MaDG            NVARCHAR(10)    NOT NULL,
    MaKH            NVARCHAR(10)    NOT NULL,
    MaSP            NVARCHAR(10)    NOT NULL,
    MaDH            NVARCHAR(10)    NOT NULL,
    SoSao           INT             NOT NULL,
    BinhLuan        NVARCHAR(500)   NULL,
    NgayDanhGia     DATETIME        NOT NULL,
    CONSTRAINT PK_DanhGia PRIMARY KEY (MaDG),
    CONSTRAINT FK_DanhGia_MaKH FOREIGN KEY (MaKH) REFERENCES KhachHang (MaKH),
    CONSTRAINT FK_DanhGia_MaSP FOREIGN KEY (MaSP) REFERENCES SanPham (MaSP),
    CONSTRAINT FK_DanhGia_MaDH FOREIGN KEY (MaDH) REFERENCES DonHang (MaDH),
    CONSTRAINT CK_DanhGia_1 CHECK (SoSao BETWEEN 1 AND 5)
);
GO

-- Lịch sử hỏi đáp với Chatbot AI và nhân viên
CREATE TABLE LichSuChatAI
(
    MaChat          NVARCHAR(10)    NOT NULL,
    MaKH            NVARCHAR(10)    NULL,
    MaNV            NVARCHAR(10)    NULL,
    NoiDungHoi      NVARCHAR(1000)  NOT NULL,
    NoiDungTraLoi   NVARCHAR(2000)  NOT NULL,
    LoaiHoTro       NVARCHAR(50)    NOT NULL,
    ThoiGian        DATETIME        NOT NULL,
    CONSTRAINT PK_LichSuChatAI PRIMARY KEY (MaChat),
    CONSTRAINT FK_LichSuChatAI_MaKH FOREIGN KEY (MaKH) REFERENCES KhachHang (MaKH),
    CONSTRAINT FK_LichSuChatAI_MaNV FOREIGN KEY (MaNV) REFERENCES NhanVien (MaNV),
    CONSTRAINT CK_LichSuChatAI_1 CHECK (LoaiHoTro IN (N'ChatbotAI', N'TraCuuDonHang', N'NhanVienHoTro'))
);
GO

CREATE UNIQUE INDEX UX_ThongTinSach_ISBN ON ThongTinSach (ISBN) WHERE ISBN IS NOT NULL;
GO

-- =====================================================================
-- DỮ LIỆU MẪU (mật khẩu mọi tài khoản: 123456)
-- =====================================================================
INSERT INTO NguoiDung (MaND, TenDangNhap, MatKhau, Email, SDT, VaiTro, TrangThai, NgayTao) VALUES
    (N'ND001', N'admin', N'PBKDF2$100000$K8mQBZRzRI5uvUQqoWv6oA==$IbFTJmkKGHqKtRoPpsFlY3nAdRV2DY8B4kLbxWaj1AQ=', N'admin@nhasach.vn', N'0905000001', N'QuanTriVien', N'HoatDong', '2026-09-01T00:00:00'),
    (N'ND002', N'nhanvien1', N'PBKDF2$100000$3JDPB96QfMxkY2zt2zjlUg==$+xSVrIC5iUo3joi8cHvSagLgoWCa0WrfddPGK9erLLA=', N'mai.tt@nhasach.vn', N'0905000002', N'NhanVien', N'HoatDong', '2026-09-01T00:00:00'),
    (N'ND003', N'nhanvien2', N'PBKDF2$100000$28RXmuKzqykyE/QruFJwbg==$gROZXba3qHleNm7i63tBcprJeLhI1pH4nW9D+tJqN/Q=', N'hung.lv@nhasach.vn', N'0905000003', N'NhanVien', N'HoatDong', '2026-09-05T00:00:00'),
    (N'ND004', N'khach1', N'PBKDF2$100000$unaZKmB5B0MRKFM0F33dpQ==$pvFdFzIxwjgBN/dHlcJDPCKR5OX1KGYdy9V0ORioVNo=', N'minhanh@gmail.com', N'0912000004', N'KhachHang', N'HoatDong', '2026-10-02T00:00:00'),
    (N'ND005', N'khach2', N'PBKDF2$100000$UeDtXAAPMgWoi8qUmLOZIg==$6h8DfO61s2W6PLLE5QXWcjasLVIgN4z++bB/QWU5GMI=', N'quocbao@gmail.com', N'0912000005', N'KhachHang', N'HoatDong', '2026-10-15T00:00:00'),
    (N'ND006', N'khach3', N'PBKDF2$100000$zE78auDScP1IFszuolXpWQ==$bIWJhqN36jjqTd4aroZf3Dl8l/YXq9BzQPltGiFU2UA=', N'hanhvo@gmail.com', N'0912000006', N'KhachHang', N'HoatDong', '2026-11-01T00:00:00');
INSERT INTO NhanVien (MaNV, MaND, HoTen, ChucVu, DiaChi, NgayVaoLam) VALUES
    (N'NV001', N'ND001', N'Nguyễn Bảo Thái', N'Quản trị', N'Hải Châu, Đà Nẵng', '2026-09-01T00:00:00'),
    (N'NV002', N'ND002', N'Trần Thị Mai', N'Bán hàng', N'Thanh Khê, Đà Nẵng', '2026-09-01T00:00:00'),
    (N'NV003', N'ND003', N'Lê Văn Hùng', N'Kho', N'Liên Chiểu, Đà Nẵng', '2026-09-05T00:00:00');
INSERT INTO KhachHang (MaKH, MaND, HoTen, GioiTinh, NgaySinh, DiaChi, SoDuVi) VALUES
    (N'KH001', N'ND004', N'Nguyễn Minh Anh', N'Nữ', '2004-05-12T00:00:00', N'48 Cao Thắng, Hải Châu, Đà Nẵng', 0),
    (N'KH002', N'ND005', N'Phạm Quốc Bảo', N'Nam', '2003-08-20T00:00:00', N'12 Lê Duẩn, Hải Châu, Đà Nẵng', 0),
    (N'KH003', N'ND006', N'Võ Thị Hạnh', N'Nữ', '2005-01-30T00:00:00', N'25 Nguyễn Lương Bằng, Liên Chiểu, Đà Nẵng', 0);
INSERT INTO DanhMuc (MaDM, MaDMCha, TenDM, MoTa, TrangThai) VALUES
    (N'DM01', NULL, N'Sách', N'Sách in các thể loại', N'HienThi'),
    (N'DM02', N'DM01', N'Văn học', NULL, N'HienThi'),
    (N'DM03', N'DM01', N'Kỹ năng sống', NULL, N'HienThi'),
    (N'DM04', N'DM01', N'Thiếu nhi', NULL, N'HienThi'),
    (N'DM05', NULL, N'Truyện tranh', N'Manga, comic và truyện tranh Việt Nam', N'HienThi'),
    (N'DM06', N'DM05', N'Manga', NULL, N'HienThi'),
    (N'DM07', N'DM05', N'Truyện tranh Việt Nam', NULL, N'HienThi'),
    (N'DM08', NULL, N'Vật phẩm', N'Đồ lưu niệm, văn phòng phẩm', N'HienThi'),
    (N'DM09', N'DM08', N'Móc khóa – Sticker', NULL, N'HienThi'),
    (N'DM10', N'DM08', N'Văn phòng phẩm', NULL, N'HienThi'),
    (N'DM11', N'DM08', N'Bookmark', NULL, N'HienThi'),
    (N'DM12', NULL, N'E-book', N'Sách điện tử đọc online hoặc tải về', N'HienThi'),
    (N'DM13', N'DM12', N'E-book Văn học', NULL, N'HienThi'),
    (N'DM14', N'DM12', N'E-book Kỹ năng', NULL, N'HienThi');
INSERT INTO SanPham (MaSP, MaDM, TenSP, LoaiSP, GiaBan, SoLuongTon, HinhAnh, MoTa, TrangThai, NgayTao) VALUES
    (N'SP001', N'DM02', N'Nhà Giả Kim', N'SachIn', 79000, 35, N'/uploads/SP001.jpg', N'Hành trình theo đuổi giấc mơ của chàng chăn cừu Santiago.', N'DangBan', '2026-09-02T00:00:00'),
    (N'SP002', N'DM03', N'Đắc Nhân Tâm', N'SachIn', 86000, 8, N'/uploads/SP002.jpg', N'Nghệ thuật giao tiếp và ứng xử.', N'DangBan', '2026-10-15T00:00:00'),
    (N'SP003', N'DM03', N'Tuổi Trẻ Đáng Giá Bao Nhiêu', N'SachIn', 90000, 22, N'/uploads/SP003.jpg', N'Những trải nghiệm và lời khuyên cho người trẻ.', N'DangBan', '2026-10-20T00:00:00'),
    (N'SP004', N'DM02', N'Cho Tôi Xin Một Vé Đi Tuổi Thơ', N'SachIn', 80000, 40, NULL, N'Câu chuyện về thế giới tuổi thơ.', N'DangBan', '2026-11-03T00:00:00'),
    (N'SP005', N'DM02', N'Mắt Biếc', N'SachIn', 110000, 15, N'/uploads/SP005.jpg', N'Mối tình đơn phương của Ngạn dành cho Hà Lan.', N'DangBan', '2026-11-12T00:00:00'),
    (N'SP006', N'DM04', N'Hoàng Tử Bé', N'SachIn', 65000, 30, N'/uploads/SP006.jpg', N'Câu chuyện về cậu hoàng tử đến từ tiểu tinh cầu B612.', N'DangBan', '2026-10-08T00:00:00'),
    (N'SP007', N'DM04', N'Dế Mèn Phiêu Lưu Ký', N'SachIn', 45000, 5, N'/uploads/SP007.jpg', N'Cuộc phiêu lưu của chú Dế Mèn.', N'DangBan', '2026-09-25T00:00:00'),
    (N'SP008', N'DM06', N'Doraemon – Tập 1', N'SachIn', 25000, 120, N'/uploads/SP008.jpg', N'Chú mèo máy đến từ thế kỷ 22.', N'DangBan', '2026-11-20T00:00:00'),
    (N'SP009', N'DM06', N'Thám tử lừng danh Conan – Tập 100', N'SachIn', 30000, 6, N'/uploads/SP009.jpg', N'Tập 100 của bộ truyện trinh thám.', N'DangBan', '2026-12-01T00:00:00'),
    (N'SP010', N'DM06', N'One Piece – Tập 1', N'SachIn', 25000, 60, N'/uploads/SP010.jpg', N'Khởi đầu hành trình của Luffy.', N'DangBan', '2026-12-06T00:00:00'),
    (N'SP011', N'DM07', N'Thần Đồng Đất Việt – Tập 1', N'SachIn', 20000, 45, NULL, N'Truyện tranh Việt Nam về cậu bé Tí thông minh.', N'DangBan', '2026-12-09T00:00:00'),
    (N'SP012', N'DM13', N'Nhà Giả Kim (E-book)', N'EBook', 59000, NULL, N'/uploads/SP012.jpg', N'Bản điện tử của Nhà Giả Kim.', N'DangBan', '2026-11-05T00:00:00'),
    (N'SP013', N'DM14', N'Tuổi Trẻ Đáng Giá Bao Nhiêu (E-book)', N'EBook', 69000, NULL, N'/uploads/SP013.jpg', N'Bản điện tử, chỉ đọc online.', N'DangBan', '2026-12-08T00:00:00'),
    (N'SP014', N'DM14', N'Đắc Nhân Tâm (E-book)', N'EBook', 65000, NULL, N'/uploads/SP014.jpg', N'Bản điện tử của Đắc Nhân Tâm.', N'DangBan', '2026-10-28T00:00:00'),
    (N'SP015', N'DM13', N'Mắt Biếc (E-book)', N'EBook', 75000, NULL, N'/uploads/SP015.jpg', N'Bản điện tử của Mắt Biếc.', N'DangBan', '2026-12-11T00:00:00'),
    (N'SP016', N'DM09', N'Móc khóa acrylic nhân vật chibi', N'VatPham', 35000, 4, NULL, N'Móc khóa in hai mặt.', N'DangBan', '2026-10-28T00:00:00'),
    (N'SP017', N'DM09', N'Bộ sticker văn học 20 hình', N'VatPham', 25000, 80, NULL, N'Sticker trích dẫn văn học.', N'DangBan', '2026-11-18T00:00:00'),
    (N'SP018', N'DM10', N'Sổ tay bìa da A5', N'VatPham', 65000, 50, N'/uploads/SP018.jpg', N'Sổ 200 trang kẻ ngang.', N'DangBan', '2026-09-18T00:00:00'),
    (N'SP019', N'DM10', N'Bút gel mực đen 0.5 mm (hộp 10)', N'VatPham', 45000, 70, NULL, N'Hộp 10 bút gel.', N'DangBan', '2026-09-20T00:00:00'),
    (N'SP020', N'DM11', N'Bookmark kim loại hoa sen', N'VatPham', 30000, 3, NULL, N'Bookmark khắc hoa sen.', N'DangBan', '2026-11-25T00:00:00'),
    (N'SP021', N'DM11', N'Bookmark gỗ khắc chữ', N'VatPham', 20000, 0, NULL, N'Bookmark gỗ, tạm hết hàng.', N'DangBan', '2026-12-02T00:00:00');
INSERT INTO ThongTinSach (MaSP, ISBN, TacGia, DichGia, NhaXuatBan, NamXuatBan, SoTrang, NgonNgu, LoaiBia) VALUES
    (N'SP001', N'978-604-1001-1', N'Paulo Coelho', N'Lê Chu Cầu', N'NXB Hội Nhà Văn', 2020, 228, N'Tiếng Việt', N'BiaMem'),
    (N'SP002', N'978-604-1002-2', N'Dale Carnegie', N'Nguyễn Văn Phước', N'NXB Tổng hợp TP.HCM', 2021, 320, N'Tiếng Việt', N'BiaMem'),
    (N'SP003', N'978-604-1003-3', N'Rosie Nguyễn', NULL, N'NXB Hội Nhà Văn', 2018, 285, N'Tiếng Việt', N'BiaMem'),
    (N'SP004', N'978-604-1004-4', N'Nguyễn Nhật Ánh', NULL, N'NXB Trẻ', 2018, 208, N'Tiếng Việt', N'BiaMem'),
    (N'SP005', N'978-604-1005-5', N'Nguyễn Nhật Ánh', NULL, N'NXB Trẻ', 2019, 300, N'Tiếng Việt', N'BiaCung'),
    (N'SP006', N'978-604-1006-6', N'Antoine de Saint-Exupéry', N'Trác Phong', N'NXB Hội Nhà Văn', 2019, 104, N'Tiếng Việt', N'BiaMem'),
    (N'SP007', N'978-604-1007-7', N'Tô Hoài', NULL, N'NXB Kim Đồng', 2020, 144, N'Tiếng Việt', N'BiaMem'),
    (N'SP008', N'978-604-1008-8', N'Fujiko F. Fujio', NULL, N'NXB Kim Đồng', 2023, 192, N'Tiếng Việt', N'BiaMem'),
    (N'SP009', N'978-604-1009-9', N'Gosho Aoyama', NULL, N'NXB Kim Đồng', 2023, 184, N'Tiếng Việt', N'BiaMem'),
    (N'SP010', N'978-604-1010-0', N'Eiichiro Oda', NULL, N'NXB Kim Đồng', 2022, 208, N'Tiếng Việt', N'BiaMem'),
    (N'SP011', N'978-604-1011-1', N'Lê Linh', NULL, N'NXB Trẻ', 2021, 120, N'Tiếng Việt', N'BiaMem'),
    (N'SP012', N'978-604-1050-0', N'Paulo Coelho', N'Lê Chu Cầu', N'NXB Hội Nhà Văn', 2020, 228, N'Tiếng Việt', NULL),
    (N'SP013', N'978-604-1051-1', N'Rosie Nguyễn', NULL, N'NXB Hội Nhà Văn', 2018, 285, N'Tiếng Việt', NULL),
    (N'SP014', N'978-604-1052-2', N'Dale Carnegie', N'Nguyễn Văn Phước', N'NXB Tổng hợp TP.HCM', 2021, 320, N'Tiếng Việt', NULL),
    (N'SP015', N'978-604-1053-3', N'Nguyễn Nhật Ánh', NULL, N'NXB Trẻ', 2019, 300, N'Tiếng Việt', NULL);
INSERT INTO ThongTinEBook (MaSP, DinhDang, DungLuongMB, DuongDanFile, SoTrangDocThu, SoThietBiToiDa, ChoPhepTai) VALUES
    (N'SP012', N'EPUB', 2.4, N'EBooks/SP012.xml', 3, 3, 1),
    (N'SP013', N'PDF', 5.8, N'EBooks/SP013.xml', 3, 2, 0),
    (N'SP014', N'EPUB', 3.1, N'EBooks/SP014.xml', 3, 3, 1),
    (N'SP015', N'EPUB', 2.0, N'EBooks/SP015.xml', 3, 2, 1);
INSERT INTO ThongTinVatPham (MaSP, ThuongHieu, ChatLieu, KichThuoc, XuatXu) VALUES
    (N'SP016', N'Sao Mai Merch', N'Acrylic', N'6 x 4 cm', N'Việt Nam'),
    (N'SP017', N'Sao Mai Merch', N'Giấy decal chống nước', N'Khổ A5', N'Việt Nam'),
    (N'SP018', N'Mộc Book', N'Giấy 100gsm, bìa da PU', N'A5 (14,8 x 21 cm)', N'Việt Nam'),
    (N'SP019', N'Thiên Long', N'Nhựa', N'14 cm', N'Việt Nam'),
    (N'SP020', N'Mộc Book', N'Thép không gỉ', N'12 x 3 cm', N'Việt Nam'),
    (N'SP021', N'Mộc Book', N'Gỗ thông', N'15 x 4 cm', N'Việt Nam');
INSERT INTO NhaCungCap (MaNCC, TenNCC, DiaChi, SDT, Email) VALUES
    (N'NCC01', N'Công ty Phát hành sách Minh An', N'120 Nguyễn Văn Linh, Đà Nẵng', N'0236000001', N'donhang@minhan.vn'),
    (N'NCC02', N'Xưởng vật phẩm Sao Mai', N'45 Hùng Vương, Đà Nẵng', N'0905123456', N'saomai.merch@gmail.com'),
    (N'NCC03', N'Công ty Văn phòng phẩm Hòa Bình', N'8 Điện Biên Phủ, Đà Nẵng', N'0236000003', NULL);
INSERT INTO PhieuNhap (MaPN, MaNCC, MaNV, NgayNhap, NguonNhap, TongTien) VALUES
    (N'PN001', N'NCC01', N'NV003', '2026-11-20T09:00:00', N'ThuCong', 1950000),
    (N'PN002', N'NCC02', N'NV003', '2026-11-25T14:30:00', N'ThuCong', 1340000);
INSERT INTO ChiTietPhieuNhap (MaCTPN, MaPN, MaSP, SoLuong, DonGiaNhap) VALUES
    (N'CTPN000001', N'PN001', N'SP001', 20, 55000),
    (N'CTPN000002', N'PN001', N'SP008', 50, 17000),
    (N'CTPN000003', N'PN002', N'SP016', 30, 18000),
    (N'CTPN000004', N'PN002', N'SP018', 20, 40000);
INSERT INTO KhuyenMai (MaKM, MaCode, TenCT, PhanTramGiam, GiamToiDa, NgayBatDau, NgayKetThuc, SoLuongCon) VALUES
    (N'KM001', N'SACHMOI10', N'Giảm 10% mừng sách mới', 10, 30000, '2026-11-01T00:00:00', '2026-12-31T23:59:00', 99),
    (N'KM002', N'GIANGSINH20', N'Giáng sinh giảm 20%', 20, 50000, '2026-12-15T00:00:00', '2027-01-05T23:59:00', 50),
    (N'KM003', N'THANG10', N'Ưu đãi tháng 10 (đã hết hạn)', 15, 40000, '2026-10-01T00:00:00', '2026-10-31T23:59:00', 10);
INSERT INTO GioHang (MaGH, MaKH, MaPhien, NgayCapNhat) VALUES
    (N'GH000001', N'KH002', NULL, '2026-12-12T20:00:00');
INSERT INTO ChiTietGioHang (MaCTGH, MaGH, MaSP, SoLuong, DonGia) VALUES
    (N'CTGH000001', N'GH000001', N'SP010', 1, 25000);
INSERT INTO YeuThich (MaYT, MaKH, MaSP, NgayThem) VALUES
    (N'YT000001', N'KH001', N'SP005', '2026-12-01T00:00:00'),
    (N'YT000002', N'KH001', N'SP015', '2026-12-11T00:00:00');
INSERT INTO DonHang (MaDH, MaKH, MaNV, MaKM, NgayDat, DiaChiGiao, PhiVanChuyen, TongTien, TrangThai) VALUES
    (N'DH00001', N'KH001', N'NV002', NULL, '2026-12-02T10:15:00', N'48 Cao Thắng, Hải Châu, Đà Nẵng', 20000, 149000, N'HoanThanh'),
    (N'DH00002', N'KH002', NULL, NULL, '2026-12-05T21:40:00', NULL, 0, 59000, N'HoanThanh'),
    (N'DH00003', N'KH001', NULL, NULL, '2026-12-10T19:05:00', N'48 Cao Thắng, Hải Châu, Đà Nẵng', 20000, 159000, N'ChoXacNhan'),
    (N'DH00004', N'KH003', N'NV002', N'KM001', '2026-12-08T08:30:00', N'25 Nguyễn Lương Bằng, Liên Chiểu, Đà Nẵng', 20000, 177500, N'DangGiao'),
    (N'DH00005', N'KH001', N'NV002', NULL, '2026-11-15T15:20:00', N'48 Cao Thắng, Hải Châu, Đà Nẵng', 20000, 171000, N'HoanThanh'),
    (N'DH00006', N'KH002', N'NV002', NULL, '2026-11-28T11:00:00', N'12 Lê Duẩn, Hải Châu, Đà Nẵng', 20000, 50000, N'DaHuy');
INSERT INTO ChiTietDonHang (MaCTDH, MaDH, MaSP, SoLuong, DonGia, ThanhTien) VALUES
    (N'CTDH000001', N'DH00001', N'SP001', 1, 79000, 79000),
    (N'CTDH000002', N'DH00001', N'SP008', 2, 25000, 50000),
    (N'CTDH000003', N'DH00002', N'SP012', 1, 59000, 59000),
    (N'CTDH000004', N'DH00003', N'SP016', 2, 35000, 70000),
    (N'CTDH000005', N'DH00003', N'SP013', 1, 69000, 69000),
    (N'CTDH000006', N'DH00004', N'SP005', 1, 110000, 110000),
    (N'CTDH000007', N'DH00004', N'SP018', 1, 65000, 65000),
    (N'CTDH000008', N'DH00005', N'SP014', 1, 65000, 65000),
    (N'CTDH000009', N'DH00005', N'SP002', 1, 86000, 86000),
    (N'CTDH000010', N'DH00006', N'SP009', 1, 30000, 30000);
INSERT INTO ThanhToan (MaTT, MaDH, PhuongThuc, SoTien, MaGiaoDich, TrangThai, NgayThanhToan) VALUES
    (N'TT000001', N'DH00001', N'TienMat', 149000, NULL, N'ThanhCong', '2026-12-04T16:00:00'),
    (N'TT000002', N'DH00002', N'ViDienTu', 59000, N'GD20261205214100', N'ThanhCong', '2026-12-05T21:41:00'),
    (N'TT000003', N'DH00003', N'ViDienTu', 159000, NULL, N'ChoThanhToan', NULL),
    (N'TT000004', N'DH00004', N'TienMat', 177500, NULL, N'ChoThanhToan', NULL),
    (N'TT000005', N'DH00005', N'ViDienTu', 171000, N'GD20261115152200', N'ThanhCong', '2026-11-15T15:22:00'),
    (N'TT000006', N'DH00006', N'TienMat', 50000, NULL, N'ThatBai', NULL);
INSERT INTO ThuVienSo (MaTV, MaKH, MaSP, MaDH, NgayCap, SoLanTai, TrangDocCuoi, TrangThai) VALUES
    (N'TV000001', N'KH002', N'SP012', N'DH00002', '2026-12-05T21:41:00', 0, 2, N'ConHieuLuc'),
    (N'TV000002', N'KH001', N'SP014', N'DH00005', '2026-11-15T15:22:00', 1, 6, N'ConHieuLuc');
INSERT INTO YeuCauDoiTra (MaYC, MaDH, MaKH, MaNV, LoaiYeuCau, LyDo, TrangThai, NgayTao) VALUES
    (N'YC000001', N'DH00001', N'KH001', NULL, N'DoiHang', N'Truyện Doraemon bị gấp mép bìa, muốn đổi cuốn khác.', N'ChoXuLy', '2026-12-06T09:00:00');
INSERT INTO DanhGia (MaDG, MaKH, MaSP, MaDH, SoSao, BinhLuan, NgayDanhGia) VALUES
    (N'DG000001', N'KH001', N'SP001', N'DH00001', 5, N'Sách đẹp, giao nhanh.', '2026-12-05T08:00:00'),
    (N'DG000002', N'KH002', N'SP012', N'DH00002', 5, N'Đọc trên điện thoại rất tiện.', '2026-12-06T22:00:00'),
    (N'DG000003', N'KH001', N'SP002', N'DH00005', 4, N'Nội dung hay, giấy hơi mỏng.', '2026-11-20T10:00:00');
INSERT INTO LichSuChatAI (MaChat, MaKH, MaNV, NoiDungHoi, NoiDungTraLoi, LoaiHoTro, ThoiGian) VALUES
    (N'CH000001', N'KH001', NULL, N'Đơn DH00003 của tôi tới đâu rồi?', N'Đơn DH00003 đang ở trạng thái: Chờ xác nhận. Thanh toán: Chờ thanh toán.', N'TraCuuDonHang', '2026-12-10T19:30:00'),
    (N'CH000002', NULL, NULL, N'Có sách Mắt Biếc không?', N'Mình tìm thấy: Mắt Biếc – 110.000 ₫ (còn 15); Mắt Biếc (E-book) – 75.000 ₫.', N'ChatbotAI', '2026-12-12T08:15:00'),
    (N'CH000003', N'KH002', NULL, N'Tôi muốn gặp nhân viên để hỏi về xuất hóa đơn công ty.', N'', N'NhanVienHoTro', '2026-12-13T10:00:00');
GO

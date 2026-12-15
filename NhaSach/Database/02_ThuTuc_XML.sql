-- =====================================================================
-- Thủ tục chuyển đổi CSDL <-> XML (chạy SAU 01_TaoCSDL.sql)
-- =====================================================================
USE NhaSachDB;
GO

-- ---------------------------------------------------------------------
-- 1. CSDL -> XML: xuất danh mục và sản phẩm đang bán thành tài liệu
--    cùng cấu trúc NhaSach.xml (kiểm tra được bằng Data/Schemas/NhaSach.xsd)
-- ---------------------------------------------------------------------
CREATE OR ALTER PROCEDURE sp_XuatNhaSachXML
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @x XML =
    (
        SELECT
            (SELECT dm.MaDM     AS '@MaDM',
                    dm.MaDMCha  AS '@MaDMCha',
                    dm.TenDM    AS 'TenDM'
             FROM DanhMuc dm
             ORDER BY dm.MaDM
             FOR XML PATH('DanhMuc'), ROOT('DanhSachDanhMuc'), TYPE),

            (SELECT sp.MaSP     AS '@MaSP',
                    sp.MaDM     AS '@MaDM',
                    sp.LoaiSP   AS '@LoaiSP',
                    sp.TenSP    AS 'TenSP',
                    sp.GiaBan   AS 'GiaBan',
                    -- SoLuongTon NULL (e-book) thì không sinh thẻ
                    sp.SoLuongTon AS 'SoLuongTon',
                    CONVERT(char(10), sp.NgayTao, 23) AS 'NgayTao',
                    -- Thông tin riêng: chỉ một trong ba khối có dữ liệu
                    (SELECT s.ISBN, s.TacGia, s.DichGia, s.NhaXuatBan, s.NamXuatBan,
                            s.SoTrang, s.NgonNgu, s.LoaiBia
                     FROM ThongTinSach s
                     WHERE s.MaSP = sp.MaSP AND sp.LoaiSP = 'SachIn'
                     FOR XML PATH('Sach'), TYPE),
                    (SELECT s.ISBN, s.TacGia, s.DichGia, s.NhaXuatBan, s.NamXuatBan,
                            s.SoTrang, s.NgonNgu, e.DinhDang, e.DungLuongMB,
                            e.SoTrangDocThu, e.SoThietBiToiDa,
                            CASE e.ChoPhepTai WHEN 1 THEN 'true' ELSE 'false' END
                                AS ChoPhepTai
                     FROM ThongTinSach s JOIN ThongTinEBook e ON e.MaSP = s.MaSP
                     WHERE s.MaSP = sp.MaSP AND sp.LoaiSP = 'EBook'
                     FOR XML PATH('EBook'), TYPE),
                    (SELECT v.ThuongHieu, v.ChatLieu, v.KichThuoc, v.XuatXu
                     FROM ThongTinVatPham v
                     WHERE v.MaSP = sp.MaSP
                     FOR XML PATH('VatPham'), TYPE)
             FROM SanPham sp
             WHERE sp.TrangThai = N'DangBan'
             ORDER BY sp.MaSP
             FOR XML PATH('SanPham'), ROOT('DanhSachSanPham'), TYPE)
        FOR XML PATH(''), ROOT('NhaSach'), TYPE
    );

    SELECT CAST(@x AS NVARCHAR(MAX)) AS NoiDungXML;
END;
GO

-- ---------------------------------------------------------------------
-- 2. XML -> CSDL: ghi phiếu nhập từ file XML của nhà cung cấp
--    (ứng dụng đã kiểm tra file bằng PhieuNhap.xsd trước khi gọi)
-- ---------------------------------------------------------------------
CREATE OR ALTER PROCEDURE sp_NhapPhieuTuXML
    @xml   XML,
    @MaNV  NVARCHAR(10)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;   -- lỗi bất kỳ -> hủy toàn bộ giao dịch
    BEGIN TRAN;

    DECLARE @MaPN NVARCHAR(10) = @xml.value('(/PhieuNhap/@MaPN)[1]', 'nvarchar(10)');

    INSERT INTO PhieuNhap (MaPN, MaNCC, MaNV, NgayNhap, NguonNhap, TongTien)
    SELECT @MaPN,
           @xml.value('(/PhieuNhap/NhaCungCap/@MaNCC)[1]', 'nvarchar(10)'),
           @MaNV,
           @xml.value('(/PhieuNhap/@NgayNhap)[1]', 'date'),
           N'FileXML',
           0;

    INSERT INTO ChiTietPhieuNhap (MaCTPN, MaPN, MaSP, SoLuong, DonGiaNhap)
    SELECT CONCAT(@MaPN, '-', ROW_NUMBER() OVER (ORDER BY (SELECT NULL))),
           @MaPN,
           d.value('(MaSP)[1]', 'nvarchar(10)'),
           d.value('(SoLuong)[1]', 'int'),
           d.value('(DonGiaNhap)[1]', 'decimal(18,0)')
    FROM @xml.nodes('/PhieuNhap/DongNhap') AS T(d);

    UPDATE PhieuNhap
    SET TongTien = (SELECT SUM(SoLuong * DonGiaNhap)
                    FROM ChiTietPhieuNhap WHERE MaPN = @MaPN)
    WHERE MaPN = @MaPN;

    -- Cộng tồn kho cho các sản phẩm vừa nhập
    UPDATE sp
    SET sp.SoLuongTon = ISNULL(sp.SoLuongTon, 0) + ct.SoLuong
    FROM SanPham sp
    JOIN ChiTietPhieuNhap ct ON ct.MaSP = sp.MaSP
    WHERE ct.MaPN = @MaPN;

    COMMIT;
END;
GO

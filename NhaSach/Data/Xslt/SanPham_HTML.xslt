<?xml version="1.0" encoding="UTF-8"?>
<!-- Chuyển NhaSach.xml thành trang HTML: mỗi loại sản phẩm một bảng -->
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <!-- Định dạng số kiểu Việt Nam: 79.000 -->
  <xsl:decimal-format name="vn" decimal-separator="," grouping-separator="."/>
  <xsl:output method="html" encoding="UTF-8" indent="yes"/>

  <xsl:key name="dm" match="DanhMuc" use="@MaDM"/>

  <xsl:template match="/NhaSach">
    <html>
      <head>
        <meta charset="UTF-8"/>
        <title>Danh mục sản phẩm</title>
        <style>
          body { font-family: Arial, sans-serif; font-size: 14px; color: #222; margin: 24px; }
          h1 { font-size: 20px; margin: 0 0 4px; }
          h2 { font-size: 16px; margin: 24px 0 8px; }
          p.note { color: #555; margin: 0; }
          table { border-collapse: collapse; width: 100%; }
          th, td { border: 1px solid #c8ccd2; padding: 6px 8px; text-align: left; }
          th { background: #eef1f5; }
          td.so { text-align: right; }
          tr.saphet td { background: #fdecea; }
        </style>
      </head>
      <body>
        <h1>Danh mục sản phẩm nhà sách</h1>
        <p class="note">
          Tổng số: <xsl:value-of select="count(DanhSachSanPham/SanPham)"/> sản phẩm.
          Dòng tô đỏ: hàng còn dưới 10 cuốn/chiếc.
        </p>

        <h2>Sách in và truyện tranh</h2>
        <table>
          <tr><th>Mã</th><th>Tên sách</th><th>Tác giả</th><th>Danh mục</th><th>Giá bán</th><th>Tồn</th></tr>
          <xsl:for-each select="DanhSachSanPham/SanPham[@LoaiSP='SachIn']">
            <xsl:sort select="@MaSP"/>
            <tr>
              <xsl:if test="SoLuongTon &lt; 10">
                <xsl:attribute name="class">saphet</xsl:attribute>
              </xsl:if>
              <td><xsl:value-of select="@MaSP"/></td>
              <td><xsl:value-of select="TenSP"/></td>
              <td><xsl:value-of select="Sach/TacGia"/></td>
              <td><xsl:value-of select="key('dm', @MaDM)/TenDM"/></td>
              <td class="so"><xsl:value-of select="format-number(GiaBan, '#.##0', 'vn')"/> đ</td>
              <td class="so"><xsl:value-of select="SoLuongTon"/></td>
            </tr>
          </xsl:for-each>
        </table>

        <h2>E-book</h2>
        <table>
          <tr><th>Mã</th><th>Tên e-book</th><th>Tác giả</th><th>Định dạng</th><th>Đọc thử</th><th>Tải về</th><th>Giá bán</th></tr>
          <xsl:for-each select="DanhSachSanPham/SanPham[@LoaiSP='EBook']">
            <tr>
              <td><xsl:value-of select="@MaSP"/></td>
              <td><xsl:value-of select="TenSP"/></td>
              <td><xsl:value-of select="EBook/TacGia"/></td>
              <td><xsl:value-of select="EBook/DinhDang"/> (<xsl:value-of select="EBook/DungLuongMB"/> MB)</td>
              <td class="so"><xsl:value-of select="EBook/SoTrangDocThu"/> trang</td>
              <td>
                <xsl:choose>
                  <xsl:when test="EBook/ChoPhepTai = 'true'">Có</xsl:when>
                  <xsl:otherwise>Chỉ đọc online</xsl:otherwise>
                </xsl:choose>
              </td>
              <td class="so"><xsl:value-of select="format-number(GiaBan, '#.##0', 'vn')"/> đ</td>
            </tr>
          </xsl:for-each>
        </table>

        <h2>Vật phẩm</h2>
        <table>
          <tr><th>Mã</th><th>Tên vật phẩm</th><th>Thương hiệu</th><th>Chất liệu</th><th>Giá bán</th><th>Tồn</th></tr>
          <xsl:for-each select="DanhSachSanPham/SanPham[@LoaiSP='VatPham']">
            <tr>
              <xsl:if test="SoLuongTon &lt; 10">
                <xsl:attribute name="class">saphet</xsl:attribute>
              </xsl:if>
              <td><xsl:value-of select="@MaSP"/></td>
              <td><xsl:value-of select="TenSP"/></td>
              <td><xsl:value-of select="VatPham/ThuongHieu"/></td>
              <td><xsl:value-of select="VatPham/ChatLieu"/></td>
              <td class="so"><xsl:value-of select="format-number(GiaBan, '#.##0', 'vn')"/> đ</td>
              <td class="so"><xsl:value-of select="SoLuongTon"/></td>
            </tr>
          </xsl:for-each>
        </table>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>

<?xml version="1.0" encoding="UTF-8"?>
<!-- Chuyển XML hóa đơn (HoaDon) thành khối HTML để xem và in -->
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="UTF-8" indent="yes"/>
  <xsl:decimal-format name="vn" decimal-separator="," grouping-separator="."/>

  <xsl:template match="/HoaDon">
    <div class="invoice">
      <div class="inv-head">
        <div>
          <div class="inv-shop">Nhà sách Trang Mới</div>
          <div class="inv-muted">48 Trần Phú, Hải Châu, Đà Nẵng · 0236 000 000</div>
        </div>
        <div class="inv-right">
          <div class="inv-title">HÓA ĐƠN BÁN HÀNG</div>
          <div>Số: <strong><xsl:value-of select="@MaDH"/></strong></div>
          <div class="inv-muted">Ngày đặt: <xsl:value-of select="@NgayDat"/></div>
        </div>
      </div>
      <div class="inv-customer">
        <div><strong>Khách hàng:</strong><xsl:text> </xsl:text><xsl:value-of select="KhachHang/HoTen"/></div>
        <div><strong>Điện thoại:</strong><xsl:text> </xsl:text><xsl:value-of select="KhachHang/SDT"/></div>
        <div>
          <strong>Giao đến:</strong>
          <xsl:text> </xsl:text>
          <xsl:choose>
            <xsl:when test="KhachHang/DiaChi != ''"><xsl:value-of select="KhachHang/DiaChi"/></xsl:when>
            <xsl:otherwise>Không giao hàng (đơn chỉ có e-book)</xsl:otherwise>
          </xsl:choose>
        </div>
      </div>
      <table class="inv-table">
        <thead>
          <tr><th>STT</th><th>Sản phẩm</th><th class="num">SL</th><th class="num">Đơn giá</th><th class="num">Thành tiền</th></tr>
        </thead>
        <tbody>
          <xsl:for-each select="Dong">
            <tr>
              <td><xsl:value-of select="position()"/></td>
              <td>
                <xsl:value-of select="@TenSP"/>
                <xsl:if test="@LoaiSP = 'EBook'"> (e-book)</xsl:if>
              </td>
              <td class="num"><xsl:value-of select="@SoLuong"/></td>
              <td class="num"><xsl:value-of select="format-number(@DonGia, '#.##0', 'vn')"/></td>
              <td class="num"><xsl:value-of select="format-number(@ThanhTien, '#.##0', 'vn')"/></td>
            </tr>
          </xsl:for-each>
        </tbody>
        <tfoot>
          <tr><td colspan="4">Tạm tính</td><td class="num"><xsl:value-of select="format-number(TamTinh, '#.##0', 'vn')"/></td></tr>
          <xsl:if test="GiamGia &gt; 0">
            <tr><td colspan="4">Giảm giá (<xsl:value-of select="GiamGia/@MaCode"/>)</td><td class="num">-<xsl:value-of select="format-number(GiamGia, '#.##0', 'vn')"/></td></tr>
          </xsl:if>
          <tr><td colspan="4">Phí vận chuyển</td><td class="num"><xsl:value-of select="format-number(PhiVanChuyen, '#.##0', 'vn')"/></td></tr>
          <tr><td colspan="4"><strong>Tổng cộng</strong></td><td class="num"><strong><xsl:value-of select="format-number(TongTien, '#.##0', 'vn')"/><xsl:text> ₫</xsl:text></strong></td></tr>
        </tfoot>
      </table>
      <p class="inv-muted">
        Thanh toán: <xsl:value-of select="ThanhToan/@PhuongThuc"/><xsl:text> – </xsl:text><xsl:value-of select="ThanhToan/@TrangThai"/>
      </p>
      <p class="inv-thanks">Cảm ơn quý khách đã mua hàng!</p>
    </div>
  </xsl:template>
</xsl:stylesheet>

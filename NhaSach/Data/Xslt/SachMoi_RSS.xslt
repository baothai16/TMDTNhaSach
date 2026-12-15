<?xml version="1.0" encoding="UTF-8"?>
<!-- Tạo RSS 2.0 "Sách mới": sách in và e-book, mới nhất lên đầu, lấy 5 mục -->
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <!-- Định dạng số kiểu Việt Nam: 79.000 -->
  <xsl:decimal-format name="vn" decimal-separator="," grouping-separator="."/>
  <xsl:output method="xml" encoding="UTF-8" indent="yes"/>

  <xsl:param name="site" select="'https://nhasach.example'"/>

  <xsl:template match="/NhaSach">
    <rss version="2.0">
      <channel>
        <title>Nhà sách trực tuyến – Sách mới</title>
        <link><xsl:value-of select="$site"/></link>
        <description>Sách in, truyện tranh và e-book vừa lên kệ</description>
        <language>vi</language>
        <xsl:for-each select="DanhSachSanPham/SanPham[@LoaiSP='SachIn' or @LoaiSP='EBook']">
          <!-- Ngày dạng yyyy-mm-dd: sắp xếp chuỗi giảm dần = mới nhất trước -->
          <xsl:sort select="NgayTao" order="descending"/>
          <xsl:if test="position() &lt;= 5">
            <item>
              <title><xsl:value-of select="TenSP"/></title>
              <link><xsl:value-of select="concat($site, '/san-pham/', @MaSP)"/></link>
              <guid isPermaLink="false"><xsl:value-of select="@MaSP"/></guid>
              <category>
                <xsl:choose>
                  <xsl:when test="@LoaiSP = 'EBook'">E-book</xsl:when>
                  <xsl:otherwise>Sách in</xsl:otherwise>
                </xsl:choose>
              </category>
              <description>
                <xsl:value-of select="concat((Sach|EBook)/TacGia, ' – ',
                  format-number(GiaBan, '#.##0', 'vn'), ' đ')"/>
              </description>
              <!-- RSS 2.0 dùng ngày dạng RFC 822, ví dụ: 08 Dec 2026 00:00:00 +0700 -->
              <xsl:variable name="d" select="NgayTao"/>
              <pubDate>
                <xsl:value-of select="concat(substring($d, 9, 2), ' ',
                  substring('JanFebMarAprMayJunJulAugSepOctNovDec',
                            (substring($d, 6, 2) - 1) * 3 + 1, 3), ' ',
                  substring($d, 1, 4), ' 00:00:00 +0700')"/>
              </pubDate>
            </item>
          </xsl:if>
        </xsl:for-each>
      </channel>
    </rss>
  </xsl:template>
</xsl:stylesheet>

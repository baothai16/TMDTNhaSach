<?xml version="1.0" encoding="UTF-8"?>
<!-- Chuyển nội dung e-book (XML) thành một trang HTML để tải về đọc offline -->
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="UTF-8" indent="yes"/>
  <xsl:param name="nguoiMua" select="''"/>

  <xsl:template match="/EBook">
    <html lang="vi">
      <head>
        <meta charset="UTF-8"/>
        <title><xsl:value-of select="@TieuDe"/></title>
        <style>
          body { max-width: 680px; margin: 32px auto; padding: 0 16px; font: 17px/1.7 Georgia, serif; color: #222; }
          h1 { font-size: 26px; margin-bottom: 4px; }
          .tg { color: #666; margin-top: 0; }
          .ban-quyen { font: 13px Arial, sans-serif; color: #666; border-top: 1px solid #ddd; padding-top: 8px; }
          section { border-top: 1px solid #eee; padding-top: 12px; margin-top: 24px; }
          section h2 { font: 600 13px Arial, sans-serif; color: #888; text-transform: uppercase; }
        </style>
      </head>
      <body>
        <h1><xsl:value-of select="@TieuDe"/></h1>
        <p class="tg"><xsl:value-of select="@TacGia"/></p>
        <xsl:for-each select="Trang">
          <section>
            <h2>Trang <xsl:value-of select="@So"/></h2>
            <xsl:for-each select="DoanVan">
              <p><xsl:value-of select="."/></p>
            </xsl:for-each>
          </section>
        </xsl:for-each>
        <p class="ban-quyen">Bản tải về dành riêng cho <xsl:value-of select="$nguoiMua"/>. Vui lòng không chia sẻ.</p>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>

<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8" indent="yes"/>

  <xsl:template match="/Schedule">
    <html lang="uk">
      <head>
        <meta charset="utf-8"/>
        <title>Розклад занять</title>
        <style>
          body { font-family: Segoe UI, Arial, sans-serif; margin: 24px; color: #222; }
          table { border-collapse: collapse; width: 100%; }
          th, td { border: 1px solid #ccc; padding: 6px 10px; text-align: left; }
          th { background: #eef2f7; }
        </style>
      </head>
      <body>
        <h1>Розклад занять</h1>
        <p>Кількість занять: <b><xsl:value-of select="count(Lesson)"/></b></p>
        <table>
          <tr>
            <th>День</th><th>Час</th><th>Дисципліна</th><th>Вид</th><th>Викладач</th>
            <th>Група</th><th>Студентів</th><th>Навчальний план</th>
            <th>Аудиторія</th><th>Корпус</th><th>Факультет</th><th>Кафедра</th>
          </tr>
          <xsl:apply-templates select="Lesson"/>
        </table>
      </body>
    </html>
  </xsl:template>

  <xsl:template match="Lesson">
    <tr>
      <td><xsl:value-of select="@Day"/></td>
      <td><xsl:value-of select="@Time"/></td>
      <td><xsl:value-of select="Subject"/></td>
      <td><xsl:value-of select="Type"/></td>
      <td><xsl:value-of select="Teacher"/></td>
      <td><xsl:value-of select="Group"/></td>
      <td><xsl:value-of select="Students"/></td>
      <td><xsl:value-of select="Plan"/></td>
      <td><xsl:value-of select="@Room"/></td>
      <td>
        <xsl:choose>
          <xsl:when test="@Building"><xsl:value-of select="@Building"/></xsl:when>
          <xsl:otherwise>—</xsl:otherwise>
        </xsl:choose>
      </td>
      <td><xsl:value-of select="@Faculty"/></td>
      <td><xsl:value-of select="@Department"/></td>
    </tr>
  </xsl:template>
</xsl:stylesheet>

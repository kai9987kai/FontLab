Option Strict On

Imports System.Globalization
Imports System.IO
Imports System.Text

' Standalone, script-free HTML. Font names are quoted by Specimen for CSS,
' and all text nodes use HTML escaping, including the copyable CSS block.
Public NotInheritable Class WebProof
    Private Sub New()
    End Sub

    Private Shared Function Escape(value As String) As String
        Return System.Security.SecurityElement.Escape(value)
    End Function

    Private Shared Function Page(title As String, paper As Color, styles As String, body As String) As String
        Return "<!doctype html><html lang=""en""><head><meta charset=""utf-8"">" &
            "<meta name=""viewport"" content=""width=device-width,initial-scale=1"">" &
            "<meta http-equiv=""Content-Security-Policy"" content=""default-src 'none'; style-src 'unsafe-inline'; base-uri 'none'; form-action 'none'"">" &
            "<title>Font Lab · " & Escape(title) & "</title><style>" &
            "body{margin:0;padding:4vw;background:#f4f6f4;color:#20221f;font:16px/1.5 'Segoe UI',sans-serif}" &
            "main{max-width:72rem;margin:auto}header{color:#16624a;font-weight:650}h1{line-height:1.2;margin:.4em 0}" &
            "section,details{background:white;border:1px solid #dbe1dc;border-radius:14px;margin:1.2rem 0;overflow:hidden}" &
            "section,details,summary{break-inside:avoid}h2,details{padding:.85rem 1.25rem;font-size:1rem;margin-top:0}h2{margin-bottom:0}" &
            ".paper{padding:clamp(1rem,4vw,3rem);overflow:auto;background:" & Specimen.HexColor(paper) & "}" &
            ".sample,pre{overflow-wrap:anywhere;tab-size:4}pre{white-space:pre-wrap;font-size:.9rem}" &
            "ol{padding:0 2.5rem}li{margin:1rem 0}.code{display:inline-block;background:#f4f6f4;border-radius:.4rem;" &
            "padding:.25rem .6rem;margin:.15rem;font-size:.9rem}.code bdi{font-size:1.2rem;margin-right:.5rem}" &
            ".coverage{break-inside:auto}td,th{overflow-wrap:anywhere}table{table-layout:fixed}" &
            "summary{cursor:pointer;font-weight:600;color:#16624a}table{border-collapse:collapse;width:100%;text-align:left}" &
            "td,th{padding:.6rem;border-bottom:1px solid #dbe1dc}th{background:#e2f0e9}tr{break-inside:avoid}" &
            "@media print{body{padding:0;background:white}*{print-color-adjust:exact}details{display:none}}" &
            styles & "</style></head><body><main><header>Font Lab</header><h1>" & Escape(title) & "</h1>" &
            body & "<p>Uses installed fonts. Browser shaping, fallback and line breaks may vary.</p></main></body></html>"
    End Function

    Private Shared Sub AddProof(styles As StringBuilder, body As StringBuilder, index As Integer, doc As Specimen, families As String())
        Dim id = "proof" & index.ToString(CultureInfo.InvariantCulture)
        Dim rule = doc.CssForFamilies(families)
        styles.Append(".").Append(id).Append(rule.Substring(".specimen".Length)).AppendLine()
        body.Append("<section><h2>").Append(Escape(String.Join(" · ", families))).Append(" &nbsp; / &nbsp; ").
            Append(doc.Size.ToString("0.##", CultureInfo.InvariantCulture)).Append(" pt</h2>")
        body.Append("<div class=""paper""><div class=""sample ").Append(id).Append(""">").
            Append(Escape(doc.Sample)).Append("</div></div></section>")
    End Sub

    Private Shared Function CssDetails(rule As String) As String
        Return "<details><summary>CSS</summary><pre>" & Escape(rule) & "</pre></details>"
    End Function

    Public Shared Function Render(doc As Specimen) As String
        Dim styles As New StringBuilder()
        Dim body As New StringBuilder()
        Dim value = doc.Copy()
        Dim title = "Specimen"
        If doc.Mode = "scale" Then
            title = "Type scale"
            Dim i = 0
            For Each points In doc.ScalePoints()
                value.Size = points
                AddProof(styles, body, i, value, {doc.Family})
                i += 1
            Next
        Else
            AddProof(styles, body, 0, value, {doc.Family})
            If doc.Mode = "compare" Then
                title = "Compare fonts"
                AddProof(styles, body, 1, value, {doc.Reference})
            End If
        End If
        body.Append(CssDetails(doc.Css()))
        Return Page(title, doc.Paper, styles.ToString(), body.ToString())
    End Function

    Private Shared Sub CharacterList(body As StringBuilder, codes As IEnumerable(Of Integer))
        body.Append("<div>")
        For Each code In codes
            body.Append("<span class=""code""><bdi>").Append(Escape(Char.ConvertFromUtf32(code))).
                Append("</bdi>U+").Append(code.ToString("X4")).Append("</span>")
        Next
        body.Append("</div>")
    End Sub

    Public Shared Function MatchReport(doc As Specimen, matches As IEnumerable(Of FontMatch), stack As FontStack) As String
        Dim styles As New StringBuilder()
        Dim body As New StringBuilder()
        body.Append("<p>Suggested font stack · ").Append(stack.Missing.Count).Append(" unmapped. ")
        body.Append("Each fallback covers the most remaining characters at that step, up to six fonts.</p>")
        AddProof(styles, body, 0, doc, stack.Families.ToArray())
        body.Append(CssDetails(doc.CssForFamilies(stack.Families)))
        body.Append("<section class=""coverage""><h2>Coverage by font</h2><ol>")
        For i = 0 To stack.Families.Count - 1
            Dim family = stack.Families(i)
            body.Append("<li><strong>").Append(Escape(family)).Append("</strong> · ").
                Append(stack.Contributions(i)).Append(If(i = 0, " mapped by the first font", " additional"))
            If i > 0 Then CharacterList(body, stack.FallbackCodes(family))
            body.Append("</li>")
        Next
        body.Append("</ol></section>")
        If stack.Missing.Count > 0 Then
            body.Append("<h2>Still missing</h2>")
            CharacterList(body, stack.Missing)
        End If
        body.Append("<h2>Local font coverage</h2><p>Distinct checked code points only. Whitespace, controls, formatting characters and variation selectors are skipped. A mapping alone cannot confirm shaping.</p>")
        body.Append("<table><thead><tr><th>Family</th><th>Physical face</th><th>Mapped</th></tr></thead><tbody>")
        For Each item In matches
            body.Append("<tr><td>").Append(Escape(item.Family)).Append("</td><td>").Append(Escape(item.Check.Face)).
                Append("</td><td>").Append(If(item.Check.Available, item.Mapped.ToString() & " / " & item.Check.Total.ToString(), "Unavailable")).
                Append("</td></tr>")
        Next
        body.Append("</tbody></table>")
        Return Page("Font matches", doc.Paper, styles.ToString(), body.ToString())
    End Function

    Public Shared Sub Save(path As String, html As String)
        Dim bytes = New UTF8Encoding(False, True).GetBytes(html)
        Specimen.WriteAtomically(path, Sub(stream) stream.Write(bytes, 0, bytes.Length))
    End Sub
End Class

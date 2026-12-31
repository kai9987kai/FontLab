Option Strict On
Imports System.Drawing.Drawing2D
Imports System.Drawing.Text
Imports System.Globalization

' A proof is laid out once in device pixels. Preview scrolling and PNG export
' use exactly the same line breaks, glyph positions, and section labels.
Public Class ProofCanvas
    Inherits ScrollableControl

    Private Class Section
        Public Family As String
        Public Caption As String
        Public Points As Single
        Public Lines As New List(Of String)
        Public Baseline As Single
        Public Leading As Single
        Public Advance As Single
        Public Column As Integer
        Public TextHeight As Single
        Public Y As Single
        Public Height As Single
    End Class

    Private document As New Specimen()
    Private ReadOnly sections As New List(Of Section)
    Private sheet As Size
    Private widest As Integer
    Private gutter As Integer
    Private factor As Single = 1
    Private arranging As Boolean
    Private showLines As Boolean

    Public Sub New()
        Name = "Proof"
        AccessibleName = "Type preview"
        AutoScroll = True
        DoubleBuffered = True
        ResizeRedraw = True
        TabStop = True
        BackColor = document.Paper
    End Sub

    Public Shared Function MakeFont(family As String, points As Single, style As FontStyle) As Font
        Try
            Return New Font(family, points, style, GraphicsUnit.Point)
        Catch ex As ArgumentException
            ' Some families expose only a weight or italic face.
            Dim decoration = style And (FontStyle.Underline Or FontStyle.Strikeout)
            Using face As New FontFamily(family)
                For Each weight In {FontStyle.Regular, FontStyle.Bold, FontStyle.Italic, FontStyle.Bold Or FontStyle.Italic}
                    If face.IsStyleAvailable(weight) Then Return New Font(face, points, weight Or decoration)
                Next
            End Using
        End Try
        Return New Font(FontFamily.GenericSansSerif, points, style)
    End Function

    Public Sub UpdateProof(value As Specimen, guides As Boolean)
        showLines = guides
        Dim relayout = document.Family <> value.Family OrElse document.Reference <> value.Reference OrElse
                       document.Size <> value.Size OrElse document.Mode <> value.Mode OrElse
                       document.LineHeight <> value.LineHeight OrElse document.ColumnWidth <> value.ColumnWidth OrElse
                       document.ScaleSteps <> value.ScaleSteps OrElse
                       document.Style <> value.Style OrElse document.Sample <> value.Sample
        document = value.Copy()
        BackColor = document.Paper
        AccessibleDescription = document.Family & ", " & document.Size.ToString() & " pt. " & document.Sample
        If relayout OrElse sections.Count = 0 Then
            AutoScrollPosition = Point.Empty
            Arrange()
        End If
        Invalidate()
    End Sub

    Protected Overrides Sub OnHandleCreated(e As EventArgs)
        MyBase.OnHandleCreated(e)
        Arrange()
    End Sub

    Protected Overrides Sub OnSizeChanged(e As EventArgs)
        MyBase.OnSizeChanged(e)
        Arrange()
    End Sub

    Private Sub Arrange()
        If arranging OrElse Not IsHandleCreated OrElse Width < 100 OrElse Height < 40 Then Return
        arranging = True
        Try
            Using g = CreateGraphics()
                factor = g.DpiX / 96.0F
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit
                Dim available = Width
                LayoutSheet(g, available)
                If sheet.Height > Height OrElse sheet.Width > Width Then
                    available -= SystemInformation.VerticalScrollBarWidth
                    LayoutSheet(g, available)
                End If
                ' Clear previously visible bars when a fitted proof fills the client exactly.
                Dim horizontal = sheet.Width > available
                AutoScrollMinSize = New Size(If(horizontal, sheet.Width, 0),
                                             If(horizontal OrElse sheet.Height > Height, sheet.Height, 0))
            End Using
        Finally
            arranging = False
        End Try
    End Sub

    ' Search for a common point size for both faces without changing the text.
    Public Function FitSize() As Single
        If document.Mode = "scale" OrElse document.Sample.Trim().Length = 0 Then Return document.Size
        Dim low = 1, high = 512
        Dim compare = document.Mode = "compare"
        Dim column = Math.Max(1, Width - 2 * GutterFor(Width))
        ' Each comparison occupies at least half the sheet. Stop a trial as
        ' soon as it exceeds its share, without changing the displayed proof.
        Dim limit = If(compare, Height / 2.0F - 38 * factor, Height - 40 * factor)
        Using g = CreateGraphics()
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit
            While low < high
                Dim mid = (low + high + 1) \ 2
                If MeasureSection(g, document.Family, mid, column, limit) IsNot Nothing AndAlso
                   (Not compare OrElse MeasureSection(g, document.Reference, mid, column, limit) IsNot Nothing) Then
                    low = mid
                Else
                    high = mid - 1
                End If
            End While
        End Using
        Return low
    End Function

    Private Function GutterFor(widthPx As Integer) As Integer
        Return Math.Max(CInt(22 * factor), CInt(widthPx * 0.052))
    End Function

    Private Sub LayoutSheet(g As Graphics, widthPx As Integer)
        sections.Clear()
        widest = 0
        gutter = GutterFor(widthPx)
        Dim column = Math.Max(1, widthPx - 2 * gutter)
        Select Case document.Mode
            Case "compare"
                sections.Add(MeasureSection(g, document.Family, document.Size, column))
                sections.Add(MeasureSection(g, document.Reference, document.Size, column))
            Case "scale"
                For Each points In document.ScalePoints()
                    sections.Add(MeasureSection(g, document.Family, points, column))
                Next
            Case Else
                sections.Add(MeasureSection(g, document.Family, document.Size, column))
        End Select
        Dim y As Single = 0
        For Each group In sections
            widest = Math.Max(widest, group.Column)
            group.Y = y
            ' Keep space for one complete line even with tightly set baselines.
            group.TextHeight = group.Leading + (group.Lines.Count - 1) * group.Advance
            Dim h = group.TextHeight + If(document.Mode = "compare", 38, If(sections.Count > 1, 64, 40)) * factor
            group.Height = Math.Max(h, CSng(Height / sections.Count))
            y += group.Height
        Next
        sheet = New Size(Math.Max(widthPx, widest + 2 * gutter), CInt(Math.Ceiling(y)))
    End Sub

    Private Function MeasureSection(g As Graphics, family As String, points As Single, column As Integer,
                                    Optional heightLimit As Single = Single.MaxValue) As Section
        Dim group As New Section With {.Family = family, .Points = points}
        Dim available = column
        Dim measuredRows As New HashSet(Of String)(StringComparer.Ordinal)
        Using face = MakeFont(family, points, document.Style), metrics = face.FontFamily, fmt = StringFormat.GenericTypographic
            group.Caption = If(String.Equals(face.Name, family, StringComparison.OrdinalIgnoreCase), family, face.Name & " (substitute)")
            group.Leading = face.GetHeight(g)
            If group.Leading > heightLimit Then Return Nothing
            Dim em = points * g.DpiY / 72.0F
            group.Advance = If(document.LineHeight = 0, group.Leading, em * document.LineHeight / 100.0F)
            If document.ColumnWidth > 0 Then column = Math.Min(column, CInt(Math.Ceiling(em * document.ColumnWidth)))
            group.Column = column
            group.Baseline = group.Leading * metrics.GetCellAscent(face.Style) / metrics.GetLineSpacing(face.Style)
            fmt.FormatFlags = StringFormatFlags.LineLimit Or StringFormatFlags.MeasureTrailingSpaces
            fmt.SetTabStops(0, {group.Leading * 2})
            Dim limit As New SizeF(column, group.Leading * 1.25F)
            For Each paragraph In document.Sample.Replace(vbCrLf, vbLf).Split(ChrW(10))
                If group.Leading + group.Lines.Count * group.Advance > heightLimit Then Return Nothing
                If paragraph.Length = 0 Then group.Lines.Add("")
                Dim offset = 0
                While offset < paragraph.Length
                    If group.Leading + group.Lines.Count * group.Advance > heightLimit Then Return Nothing
                    Dim used, rows As Integer
                    ' Avoid shaping the entire remaining paragraph for each short line.
                    Dim remaining = paragraph.Length - offset, take = Math.Min(128, remaining)
                    Dim rest As String
                    Do
                        If take < remaining AndAlso Char.IsLowSurrogate(paragraph(offset + take)) Then take += 1
                        rest = paragraph.Substring(offset, take)
                        g.MeasureString(rest, face, limit, fmt, used, rows)
                        If used < take OrElse take = remaining Then Exit Do
                        take = Math.Min(remaining, take * 2)
                    Loop
                    ' Always advance by a complete text element, even at extreme sizes.
                    If used < 1 Then used = StringInfo.GetNextTextElement(rest).Length
                    If used < rest.Length AndAlso Char.IsLowSurrogate(rest(used)) Then used += 1
                    Dim row = rest.Substring(0, used).TrimEnd(" "c)
                    group.Lines.Add(row)
                    If row.Length > 0 AndAlso measuredRows.Add(row) Then
                        Dim measured = g.MeasureString(row, face, Integer.MaxValue, fmt)
                        group.Column = Math.Max(group.Column, CInt(Math.Ceiling(measured.Width)))
                        If heightLimit < Single.MaxValue AndAlso group.Column > available Then Return Nothing
                    End If
                    offset += used
                End While
            Next
        End Using
        Return group
    End Function

    Private Sub Render(g As Graphics, viewport As Rectangle, Optional transparent As Boolean = False)
        g.Clear(If(transparent, Color.Transparent, document.Paper))
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit
        Using inkBrush As New SolidBrush(document.Ink), caption As New SolidBrush(Color.FromArgb(190, document.Ink)),
              marker As New Pen(Color.FromArgb(55, document.Ink), factor), labelFont = UiFont(9.5F, True),
              fmt = StringFormat.GenericTypographic
            fmt.FormatFlags = StringFormatFlags.NoWrap Or StringFormatFlags.NoClip
            fmt.Alignment = If(document.Alignment = "center", StringAlignment.Center,
                               If(document.Alignment = "right", StringAlignment.Far, StringAlignment.Near))
            For Each group In sections
                If group.Y + group.Height < viewport.Top OrElse group.Y > viewport.Bottom Then Continue For
                Dim y = group.Y + (group.Height - group.TextHeight) / 2.0F
                Dim column = If(document.ColumnWidth > 0, group.Column, sheet.Width - 2 * gutter)
                Dim start = (sheet.Width - column) / 2.0F
                If sections.Count > 1 Then
                    marker.DashStyle = DashStyle.Solid
                    If group.Y > 0 Then g.DrawLine(marker, gutter, group.Y, sheet.Width - gutter, group.Y)
                    Dim header = group.Caption & "   /   " & group.Points.ToString("0.##") & " pt"
                    g.DrawString(header, labelFont, caption, gutter, group.Y + If(document.Mode = "compare", 6, 14) * factor)
                    y += 12 * factor
                End If
                marker.DashStyle = DashStyle.Dash
                fmt.SetTabStops(0, {group.Leading * 2})
                Using face = MakeFont(group.Family, group.Points, document.Style)
                    For Each row In group.Lines
                        If y > viewport.Bottom + group.Leading Then Exit For
                        If y + 2 * group.Leading >= viewport.Top Then
                            If showLines Then g.DrawLine(marker, start, y + group.Baseline, start + column, y + group.Baseline)
                            g.DrawString(row, face, inkBrush, New RectangleF(start, y, column, group.Leading), fmt)
                        End If
                        y += group.Advance
                    Next
                End Using
            Next
        End Using
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        Dim offset = AutoScrollPosition
        e.Graphics.TranslateTransform(offset.X, offset.Y)
        Render(e.Graphics, New Rectangle(-offset.X, -offset.Y, ClientSize.Width, ClientSize.Height))
        MyBase.OnPaint(e)
    End Sub

    Protected Overrides Function IsInputKey(keyData As Keys) As Boolean
        Select Case keyData
            Case Keys.Left, Keys.Right, Keys.Up, Keys.Down, Keys.PageUp, Keys.PageDown, Keys.Home, Keys.End
                Return True
        End Select
        Return MyBase.IsInputKey(keyData)
    End Function

    Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
        Dim pos = -AutoScrollPosition.Y
        Dim x = -AutoScrollPosition.X
        Select Case e.KeyCode
            Case Keys.Left
                x -= CInt(36 * factor)
            Case Keys.Right
                x += CInt(36 * factor)
            Case Keys.Up
                pos -= CInt(36 * factor)
            Case Keys.Down
                pos += CInt(36 * factor)
            Case Keys.PageUp
                pos -= Height
            Case Keys.PageDown
                pos += Height
            Case Keys.Home
                pos = 0
            Case Keys.End
                pos = sheet.Height
            Case Else
                MyBase.OnKeyDown(e)
                Return
        End Select
        AutoScrollPosition = New Point(Math.Max(0, x), Math.Max(0, pos))
        e.Handled = True
    End Sub

    Public Function OutputSize(multiplier As Integer) As Size
        If multiplier < 1 OrElse multiplier > 3 Then Throw New ArgumentOutOfRangeException("multiplier")
        Return New Size(sheet.Width * multiplier, sheet.Height * multiplier)
    End Function

    Public Sub ExportPng(path As String)
        ExportPng(path, 1, False)
    End Sub

    Public Sub ExportPng(path As String, multiplier As Integer, transparent As Boolean)
        Dim output = OutputSize(multiplier)
        If output.IsEmpty Then Throw New InvalidOperationException("The preview is not ready.")
        If output.Height > 16384 OrElse output.Width > 32767 OrElse CLng(output.Width) * output.Height > 25000000 Then
            Throw New InvalidOperationException("This proof is too large. Reduce the export scale, sample length or point size.")
        End If
        Using image As New Bitmap(output.Width, output.Height, Imaging.PixelFormat.Format32bppArgb)
            image.SetResolution(96 * factor, 96 * factor)
            Using g = Graphics.FromImage(image)
                ' Rasterize the measured proof at output density without reflowing lines.
                g.ScaleTransform(multiplier, multiplier)
                Render(g, New Rectangle(Point.Empty, sheet), transparent)
            End Using
            image.SetResolution(96 * factor * multiplier, 96 * factor * multiplier)
            Specimen.WriteAtomically(path, Sub(stream) image.Save(stream, Imaging.ImageFormat.Png))
        End Using
    End Sub
End Class

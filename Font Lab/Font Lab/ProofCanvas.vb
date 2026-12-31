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
        Dim original = document.Size
        Dim low = 1, high = 512
        Try
            Using g = CreateGraphics()
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit
                While low < high
                    Dim mid = (low + high + 1) \ 2
                    document.Size = mid
                    LayoutSheet(g, Width)
                    If sheet.Height <= Height AndAlso sheet.Width <= Width Then
                        low = mid
                    Else
                        high = mid - 1
                    End If
                End While
            End Using
        Finally
            document.Size = original
            Arrange()
        End Try
        Return low
    End Function

    Private Sub LayoutSheet(g As Graphics, widthPx As Integer)
        sections.Clear()
        widest = 0
        gutter = Math.Max(CInt(22 * factor), CInt(widthPx * 0.052))
        Dim column = Math.Max(1, widthPx - 2 * gutter)
        Select Case document.Mode
            Case "compare"
                AddSection(g, document.Family, document.Size, column)
                AddSection(g, document.Reference, document.Size, column)
            Case "scale"
                Dim sizes As New List(Of Single) From {12, 16, 24, 32, 48}
                If Not sizes.Contains(document.Size) Then sizes.Add(document.Size)
                sizes.Sort()
                For Each points In sizes
                    AddSection(g, document.Family, points, column)
                Next
            Case Else
                AddSection(g, document.Family, document.Size, column)
        End Select
        Dim y As Single = 0
        For Each group In sections
            group.Y = y
            Dim h = group.Lines.Count * group.Leading + If(document.Mode = "compare", 38, If(sections.Count > 1, 64, 40)) * factor
            group.Height = Math.Max(h, CSng(Height / sections.Count))
            y += group.Height
        Next
        sheet = New Size(Math.Max(widthPx, widest + 2 * gutter), CInt(Math.Ceiling(y)))
    End Sub

    Private Sub AddSection(g As Graphics, family As String, points As Single, column As Integer)
        Dim group As New Section With {.Family = family, .Points = points}
        Using face = MakeFont(family, points, document.Style), metrics = face.FontFamily, fmt = StringFormat.GenericTypographic
            group.Caption = If(String.Equals(face.Name, family, StringComparison.OrdinalIgnoreCase), family, face.Name & " (substitute)")
            group.Leading = face.GetHeight(g)
            group.Baseline = group.Leading * metrics.GetCellAscent(face.Style) / metrics.GetLineSpacing(face.Style)
            fmt.FormatFlags = StringFormatFlags.LineLimit Or StringFormatFlags.MeasureTrailingSpaces
            fmt.SetTabStops(0, {group.Leading * 2})
            Dim limit As New SizeF(column, group.Leading * 1.25F)
            For Each paragraph In document.Sample.Replace(vbCrLf, vbLf).Split(ChrW(10))
                If paragraph.Length = 0 Then group.Lines.Add("")
                Dim offset = 0
                While offset < paragraph.Length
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
                    If row.Length > 0 Then
                        Dim measured = g.MeasureString(row, face, Integer.MaxValue, fmt)
                        widest = Math.Max(widest, CInt(Math.Ceiling(measured.Width)))
                    End If
                    offset += used
                End While
            Next
        End Using
        sections.Add(group)
    End Sub

    Private Sub Render(g As Graphics, viewport As Rectangle)
        g.Clear(document.Paper)
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit
        Dim column = sheet.Width - 2 * gutter
        Using inkBrush As New SolidBrush(document.Ink), caption As New SolidBrush(Color.FromArgb(190, document.Ink)),
              marker As New Pen(Color.FromArgb(55, document.Ink), factor), labelFont = UiFont(9.5F, True),
              fmt = StringFormat.GenericTypographic
            fmt.FormatFlags = StringFormatFlags.NoWrap Or StringFormatFlags.NoClip
            fmt.Alignment = If(document.Alignment = "center", StringAlignment.Center,
                               If(document.Alignment = "right", StringAlignment.Far, StringAlignment.Near))
            For Each group In sections
                If group.Y + group.Height < viewport.Top OrElse group.Y > viewport.Bottom Then Continue For
                Dim y = group.Y + (group.Height - group.Leading * group.Lines.Count) / 2.0F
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
                            If showLines Then g.DrawLine(marker, gutter, y + group.Baseline, sheet.Width - gutter, y + group.Baseline)
                            g.DrawString(row, face, inkBrush, New RectangleF(gutter, y, column, group.Leading), fmt)
                        End If
                        y += group.Leading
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

    Public Sub ExportPng(path As String)
        If sheet.IsEmpty Then Throw New InvalidOperationException("The preview is not ready.")
        If sheet.Height > 16384 OrElse CLng(sheet.Width) * sheet.Height > 25000000 Then
            Throw New InvalidOperationException("The full proof is too tall to export. Reduce the sample length or point size.")
        End If
        Using image As New Bitmap(sheet.Width, sheet.Height)
            image.SetResolution(96 * factor, 96 * factor)
            Using g = Graphics.FromImage(image)
                Render(g, New Rectangle(Point.Empty, sheet))
            End Using
            Specimen.WriteAtomically(path, Sub(stream) image.Save(stream, Imaging.ImageFormat.Png))
        End Using
    End Sub
End Class

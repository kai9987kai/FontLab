Option Strict On
Imports System.Drawing.Drawing2D

Friend Module StudioTheme
    Friend ReadOnly Ink As Color = Color.FromArgb(32, 34, 31)
    Friend ReadOnly Muted As Color = Color.FromArgb(91, 102, 96)
    Friend ReadOnly Accent As Color = Color.FromArgb(22, 98, 74)
    Friend ReadOnly Mint As Color = Color.FromArgb(226, 240, 233)
    Friend ReadOnly Edge As Color = Color.FromArgb(219, 225, 220)
    Friend ReadOnly Workspace As Color = Color.FromArgb(244, 246, 244)

    Friend Function UiFont(points As Single, Optional strong As Boolean = False) As Font
        Return New Font(If(strong, "Segoe UI Semibold", "Segoe UI"), points)
    End Function

    Friend Sub RoundBox(g As Graphics, bounds As Rectangle, radius As Integer, fill As Color, line As Color)
        If bounds.Width <= 1 OrElse bounds.Height <= 1 Then Return
        Dim d = Math.Min(2 * radius, Math.Min(bounds.Width, bounds.Height) - 1)
        Using path As New GraphicsPath()
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90)
            path.AddArc(bounds.Right - d - 1, bounds.Y, d, d, 270, 90)
            path.AddArc(bounds.Right - d - 1, bounds.Bottom - d - 1, d, d, 0, 90)
            path.AddArc(bounds.X, bounds.Bottom - d - 1, d, d, 90, 90)
            path.CloseFigure()
            g.SmoothingMode = SmoothingMode.AntiAlias
            Using brush As New SolidBrush(fill)
                g.FillPath(brush, path)
            End Using
            If Not line.IsEmpty Then
                Using pen As New Pen(line, Math.Max(1.0F, g.DpiX / 120))
                    g.DrawPath(pen, path)
                End Using
            End If
        End Using
    End Sub

    ' 20-unit line icons avoid depending on a particular Windows symbol font.
    Friend Sub Symbol(g As Graphics, name As String, x As Integer, y As Integer, tint As Color)
        Dim state = g.Save()
        Dim scale = g.DpiX / 96.0F
        g.TranslateTransform(x, y)
        g.ScaleTransform(scale, scale)
        g.SmoothingMode = SmoothingMode.AntiAlias
        Using p As New Pen(tint, 1.55F) With {.StartCap = LineCap.Round, .EndCap = LineCap.Round, .LineJoin = LineJoin.Round}
            Select Case name
                Case "undo", "redo"
                    If name = "redo" Then
                        g.TranslateTransform(20, 0)
                        g.ScaleTransform(-1, 1)
                    End If
                    g.DrawLines(p, {New Point(7, 4), New Point(3, 8), New Point(7, 12)})
                    g.DrawLine(p, 3, 8, 12, 8)
                    g.DrawArc(p, 8, 8, 8, 8, 270, 180)
                    g.DrawLine(p, 12, 16, 9, 16)
                Case "code"
                    g.DrawLines(p, {New Point(5, 6), New Point(1, 10), New Point(5, 14)})
                    g.DrawLines(p, {New Point(15, 6), New Point(19, 10), New Point(15, 14)})
                    g.DrawLine(p, 12, 3, 8, 17)
                Case "download"
                    g.DrawLine(p, 10, 2, 10, 12)
                    g.DrawLines(p, {New Point(6, 8), New Point(10, 12), New Point(14, 8)})
                    g.DrawLines(p, {New Point(3, 13), New Point(3, 17), New Point(17, 17), New Point(17, 13)})
                Case "match"
                    g.DrawEllipse(p, 2, 2, 13, 13)
                    g.DrawLine(p, 13, 13, 18, 18)
                    g.DrawLines(p, {New Point(5, 8), New Point(8, 11), New Point(12, 6)})
                Case "map"
                    For Each dx In {3, 11}
                        For Each dy In {3, 11}
                            g.DrawRectangle(p, dx, dy, 6, 6)
                        Next
                    Next
                Case "settings"
                    For i = 0 To 2
                        Dim yLine = 4 + i * 6
                        Dim knob = If(i = 1, 13, 7)
                        g.DrawLine(p, 2, yLine, knob - 2, yLine)
                        g.DrawLine(p, knob + 2, yLine, 18, yLine)
                        g.DrawEllipse(p, knob - 2, yLine - 2, 4, 4)
                    Next
                Case "down"
                    g.DrawLines(p, {New Point(6, 8), New Point(10, 12), New Point(14, 8)})
                Case "swap"
                    g.DrawLines(p, {New Point(3, 7), New Point(17, 7), New Point(14, 4)})
                    g.DrawLines(p, {New Point(17, 13), New Point(3, 13), New Point(6, 16)})
                Case "guides"
                    g.DrawLine(p, 3, 4, 17, 4)
                    g.DrawLine(p, 3, 16, 17, 16)
                    p.DashStyle = DashStyle.Dot
                    g.DrawLine(p, 3, 10, 17, 10)
                Case "reset"
                    g.DrawArc(p, 3, 3, 14, 14, 215, 300)
                    g.DrawLines(p, {New Point(4, 2), New Point(4, 7), New Point(9, 7)})
                Case "search"
                    g.DrawEllipse(p, 3, 3, 10, 10)
                    g.DrawLine(p, 12, 12, 17, 17)
                Case "clear"
                    g.DrawLine(p, 5, 5, 15, 15)
                    g.DrawLine(p, 5, 15, 15, 5)
                Case "star", "star-filled"
                    Dim pts(9) As PointF
                    For i = 0 To 9
                        Dim r = If(i Mod 2 = 0, 8.5, 4.2)
                        pts(i) = New PointF(CSng(10 + r * Math.Sin(i * Math.PI / 5)), CSng(10 - r * Math.Cos(i * Math.PI / 5)))
                    Next
                    If name = "star-filled" Then
                        Using b As New SolidBrush(tint)
                            g.FillPolygon(b, pts)
                        End Using
                    End If
                    g.DrawPolygon(p, pts)
                Case "plus", "minus"
                    g.DrawLine(p, 4, 10, 16, 10)
                    If name = "plus" Then g.DrawLine(p, 10, 4, 10, 16)
                Case "left", "center", "right"
                    For i = 0 To 3
                        Dim length = If(i Mod 2 = 0, 14, 8)
                        Dim startX = If(name = "left", 3, If(name = "center", 10 - length \ 2, 17 - length))
                        g.DrawLine(p, startX, 4 + 4 * i, startX + length, 4 + 4 * i)
                    Next
                Case "compare"
                    g.DrawRectangle(p, 2, 3, 6, 14)
                    g.DrawRectangle(p, 12, 3, 6, 14)
                Case "single"
                    g.DrawLine(p, 3, 4, 17, 4)
                    g.DrawLine(p, 3, 4, 3, 7)
                    g.DrawLine(p, 17, 4, 17, 7)
                    g.DrawLine(p, 10, 4, 10, 16)
                    g.DrawLine(p, 7, 16, 13, 16)
                Case "scale"
                    g.DrawLine(p, 3, 4, 17, 4)
                    g.DrawLine(p, 3, 10, 13, 10)
                    g.DrawLine(p, 3, 16, 9, 16)
                Case "palette"
                    g.DrawEllipse(p, 2, 3, 13, 13)
                    Using b As New SolidBrush(tint)
                        g.FillEllipse(b, 10, 9, 8, 8)
                    End Using
            End Select
        End Using
        g.Restore(state)
    End Sub
End Module

Friend Class Surface
    Inherits Panel
    Public Radius As Integer = 9
    Public Outline As Color = Edge
    Public Search As Boolean

    Public Sub New()
        DoubleBuffered = True
        ResizeRedraw = True
        BackColor = Color.White
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        Dim s = e.Graphics.DpiX / 96.0F
        e.Graphics.Clear(Parent.BackColor)
        RoundBox(e.Graphics, ClientRectangle, CInt(Radius * s), BackColor, Outline)
        If Search Then Symbol(e.Graphics, "search", CInt(10 * s), (Height - CInt(20 * s)) \ 2, Muted)
        MyBase.OnPaint(e)
    End Sub
End Class

Friend Class LabButton
    Inherits Button
    Public Glyph As String
    Public Kind As String
    Public Arrow As Boolean
    Public Swatch As Color
    Private hot As Boolean
    Private active As Boolean

    Public Property Chosen As Boolean
        Get
            Return active
        End Get
        Set(value As Boolean)
            If value = active Then Return
            active = value
            Invalidate()
        End Set
    End Property

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        FlatStyle = FlatStyle.Flat
        FlatAppearance.BorderSize = 0
        UseVisualStyleBackColor = False
        Cursor = Cursors.Hand
    End Sub

    Protected Overrides Sub OnMouseEnter(e As EventArgs)
        hot = True
        Invalidate()
        MyBase.OnMouseEnter(e)
    End Sub

    Protected Overrides Sub OnMouseLeave(e As EventArgs)
        hot = False
        Invalidate()
        MyBase.OnMouseLeave(e)
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        Dim g = e.Graphics
        Dim s = g.DpiX / 96.0F
        Dim fill = Parent.BackColor, line = Color.Empty, tint = ForeColor
        If Kind = "outline" Then line = Edge
        If Kind = "tab" Then tint = Muted
        If hot AndAlso Enabled Then fill = Color.FromArgb(234, 239, 235)
        If active Then
            tint = Accent
            fill = If(hot, Color.FromArgb(206, 230, 218), Mint)
        End If
        If Kind = "primary" AndAlso Enabled Then
            tint = Color.White
            fill = If(hot, Color.FromArgb(13, 76, 55), Accent)
        End If
        If Not Enabled Then
            tint = Color.FromArgb(141, 152, 145)
            If Kind = "primary" Then fill = Workspace
        End If
        g.Clear(Parent.BackColor)
        Dim pad = CInt(8 * s), iconSize = CInt(20 * s)
        RoundBox(g, ClientRectangle, CInt(7 * s), fill, line)
        Dim flags = TextFormatFlags.SingleLine Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPrefix Or
                    TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPadding
        Dim tw = If(Text.Length > 0, TextRenderer.MeasureText(g, Text, Font, New Size(32767, Height),
                    flags And Not TextFormatFlags.EndEllipsis).Width, 0)
        Dim leftSpace = If(String.IsNullOrEmpty(Glyph), 0, iconSize + If(tw > 0, pad, 0))
        Dim rightSpace = If(Arrow, iconSize + pad \ 2, 0)
        Dim startX = Math.Max(pad \ 2, (Width - tw - leftSpace - rightSpace) \ 2)
        If Kind = "family" Then startX = pad
        Dim topY = (Height - iconSize) \ 2
        If leftSpace > 0 Then Symbol(g, Glyph, startX, topY, tint)
        If Arrow Then Symbol(g, "down", If(Kind = "family", Width - iconSize - pad, Width - iconSize - startX), topY, tint)
        If Not Swatch.IsEmpty Then
            RoundBox(g, New Rectangle((Width - iconSize) \ 2, topY, iconSize, iconSize), CInt(5 * s), Swatch, Color.FromArgb(60, 36, 50, 38))
        End If
        If tw > 0 Then
            Dim rect As New Rectangle(startX + leftSpace, 0, Width - startX - leftSpace - rightSpace - pad \ 2, Height)
            TextRenderer.DrawText(g, Text, Font, rect, tint, flags)
        End If
        If Focused AndAlso ShowFocusCues Then ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -3, -3), tint, fill)
    End Sub
End Class

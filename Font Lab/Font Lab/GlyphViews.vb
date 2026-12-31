Option Strict On
Imports System.Drawing.Drawing2D

' Limit the outline cache to the current page, even for very large CJK fonts.
Friend Class GlyphGrid
    Inherits Control
    Public Event Picked(code As Integer)
    Private Const Columns As Integer = 8
    Private Const Rows As Integer = 5
    Private Const PageSize As Integer = Columns * Rows
    Friend Shared ReadOnly Secondary As Color = Color.FromArgb(67, 83, 178)
    Private ReadOnly first As GlyphAtlas
    Private ReadOnly second As GlyphAtlas
    Private ReadOnly paths As New Dictionary(Of Integer, GraphicsPath)()
    Private ReadOnly legend As Font = UiFont(8.5F)
    Private shown As New List(Of Integer)()
    Private position As Integer = -1

    Public Sub New(primary As GlyphAtlas, reference As GlyphAtlas)
        Name = "grid"
        AccessibleRole = AccessibleRole.List
        first = primary
        second = reference
        SetStyle(ControlStyles.Selectable Or ControlStyles.AllPaintingInWmPaint Or
                 ControlStyles.UserPaint Or ControlStyles.OptimizedDoubleBuffer, True)
        TabStop = True
        ResizeRedraw = True
        BackColor = Color.White
        Cursor = Cursors.Hand
    End Sub

    Private Sub Flush()
        For Each path In paths.Values
            path.Dispose()
        Next
        paths.Clear()
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            Flush()
            legend.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub

    Public ReadOnly Property PageStart As Integer
        Get
            Return (position \ PageSize) * PageSize
        End Get
    End Property

    Public ReadOnly Property PageEnd As Integer
        Get
            Return Math.Min(shown.Count, PageStart + PageSize)
        End Get
    End Property

    Public ReadOnly Property Count As Integer
        Get
            Return shown.Count
        End Get
    End Property

    Public Sub ShowCodes(codes As IEnumerable(Of Integer), preferred As Integer)
        Flush()
        shown = codes.ToList()
        SelectIndex(Math.Max(0, shown.IndexOf(preferred)))
    End Sub

    Public Function JumpTo(code As Integer) As Boolean
        Dim index = shown.IndexOf(code)
        If index < 0 Then Return False
        SelectIndex(index)
        Return True
    End Function

    Public Sub ChangePage(direction As Integer)
        SelectIndex(PageStart + PageSize * direction)
    End Sub

    Private Sub SelectIndex(index As Integer)
        Dim previous = PageStart
        position = Math.Min(shown.Count - 1, Math.Max(index, 0))
        If previous <> PageStart Then Flush()
        Dim value = If(position < 0, -1, shown(position))
        AccessibleName = If(value < 0, "Empty glyph map", "Glyph map, U+" & value.ToString("X4"))
        Invalidate()
        RaiseEvent Picked(value)
    End Sub

    Protected Overrides Function IsInputKey(keyData As Keys) As Boolean
        Select Case keyData
            Case Keys.Left, Keys.Right, Keys.Up, Keys.Down, Keys.Home, Keys.End, Keys.PageDown, Keys.PageUp
                Return True
        End Select
        Return MyBase.IsInputKey(keyData)
    End Function

    Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
        Select Case e.KeyCode
            Case Keys.Left
                SelectIndex(position - 1)
            Case Keys.Right
                SelectIndex(position + 1)
            Case Keys.Up
                SelectIndex(position - Columns)
            Case Keys.Down
                SelectIndex(position + Columns)
            Case Keys.Home
                SelectIndex(0)
            Case Keys.End
                SelectIndex(shown.Count - 1)
            Case Keys.PageUp
                ChangePage(-1)
            Case Keys.PageDown
                ChangePage(1)
            Case Else
                MyBase.OnKeyDown(e)
                Return
        End Select
        e.Handled = True
    End Sub

    Public Function IsCell(point As Point) As Boolean
        Return ClientRectangle.Contains(point) AndAlso PageStart + (point.Y * Rows \ Height) * Columns + point.X * Columns \ Width < Count
    End Function

    Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
        MyBase.OnMouseDown(e)
        If e.Button <> MouseButtons.Left OrElse Not ClientRectangle.Contains(e.Location) Then Return
        Focus()
        Dim index = PageStart + (e.Y * Rows \ Height) * Columns + e.X * Columns \ Width
        If index < shown.Count Then SelectIndex(index)
    End Sub

    Protected Overrides Sub OnMouseWheel(e As MouseEventArgs)
        If e.Delta < 0 AndAlso PageEnd < Count Then ChangePage(1)
        If e.Delta > 0 AndAlso PageStart > 0 Then ChangePage(-1)
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        Dim g = e.Graphics
        Dim scale = g.DpiX / 96.0F
        g.SmoothingMode = SmoothingMode.AntiAlias
        If shown.Count = 0 Then
            TextRenderer.DrawText(g, "No characters in this view", Font, ClientRectangle, Muted,
                TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter)
            Return
        End If
        For i = PageStart To PageEnd - 1
            Dim col = (i - PageStart) Mod Columns, row = (i - PageStart) \ Columns
            Dim cell = Rectangle.FromLTRB(col * Width \ Columns, row * Height \ Rows,
                                          (col + 1) * Width \ Columns, (row + 1) * Height \ Rows)
            Dim inset = CInt(scale * 2)
            cell.Inflate(-inset, -inset)
            Dim active = i = position
            RoundBox(g, cell, CInt(6 * scale), If(active, Mint, Workspace), If(active, Accent, Color.Empty))
            Dim code = shown(i)
            Dim refOnly = Not first.Contains(code) AndAlso second IsNot Nothing AndAlso second.Contains(code)
            Dim atlas = If(refOnly, second, first)
            If Not paths.ContainsKey(code) Then paths.Add(code, atlas.Outline(code))
            Dim path = paths(code)
            Dim bounds = path.GetBounds()
            Dim tint = If(refOnly, Secondary, If(active, Accent, Ink))
            Dim slot = RectangleF.FromLTRB(cell.Left + 6 * scale, cell.Top + 6 * scale, cell.Right - 6 * scale, cell.Bottom - 24 * scale)
            If path.PointCount > 0 AndAlso bounds.Width > 0 AndAlso bounds.Height > 0 Then
                Dim zoom = Math.Min(0.05F * scale, Math.Min(slot.Width / bounds.Width, slot.Height / bounds.Height))
                Dim state = g.Save()
                g.TranslateTransform(slot.X + slot.Width / 2.0F - (bounds.X + bounds.Width / 2.0F) * zoom,
                                     slot.Y + slot.Height / 2.0F - (bounds.Y + bounds.Height / 2.0F) * zoom)
                g.ScaleTransform(zoom, zoom)
                Using fill As New SolidBrush(tint)
                    g.FillPath(fill, path)
                End Using
                g.Restore(state)
            Else
                TextRenderer.DrawText(g, If(atlas.Contains(code), "·", "–"), Font, Rectangle.Round(slot), Muted,
                    TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter)
            End If
            Dim size = CInt(21 * scale)
            TextRenderer.DrawText(g, code.ToString("X4"), legend, New Rectangle(cell.Left, cell.Bottom - size, cell.Width, size),
                                  If(active, Accent, Muted), TextFormatFlags.NoPadding Or TextFormatFlags.HorizontalCenter)
        Next
        If Focused AndAlso ShowFocusCues Then ControlPaint.DrawFocusRectangle(g, ClientRectangle)
    End Sub
End Class

' Glyph outlines are measured in a shared em square and registered at x = 0
' on the baseline. Do not independently scale, centre or substitute either face.
Friend Class GlyphDiagram
    Inherits Control

    Private primaryPath As New GraphicsPath()
    Private referencePath As New GraphicsPath()
    Private primaryAdvance, referenceAdvance As Single
    Private ReadOnly second As GlyphAtlas
    Private ReadOnly first As GlyphAtlas
    Private overlay As Boolean
    Private message As String

    Public Sub New(primary As GlyphAtlas, reference As GlyphAtlas)
        Name = "diagram"
        AccessibleName = "Glyph outlines and advance widths"
        DoubleBuffered = True
        BackColor = Color.FromArgb(249, 250, 248)
        first = primary
        second = reference
    End Sub

    Public Sub ShowGlyph(code As Integer, showBoth As Boolean)
        primaryPath.Dispose()
        referencePath.Dispose()
        primaryPath = first.Outline(code)
        overlay = second IsNot Nothing AndAlso showBoth
        referencePath = If(overlay, second.Outline(code), New GraphicsPath())
        Dim index As UShort
        first.Measure(code, index, primaryAdvance)
        If overlay Then second.Measure(code, index, referenceAdvance)
        message = If(code < 0, "Select a character", If(first.Contains(code) OrElse (overlay AndAlso second.Contains(code)),
            "No vector outline", "No mapping"))
        Invalidate()
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            primaryPath.Dispose()
            referencePath.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        Dim g = e.Graphics
        Dim scale = g.DpiX / 96.0F
        If primaryPath.PointCount = 0 AndAlso referencePath.PointCount = 0 Then
            TextRenderer.DrawText(g, message, Font, ClientRectangle, Muted,
                                  TextFormatFlags.VerticalCenter Or TextFormatFlags.HorizontalCenter)
            Return
        End If
        g.SmoothingMode = SmoothingMode.AntiAlias
        Dim advance = Math.Max(primaryAdvance, If(overlay, referenceAdvance, 0.0F))
        Dim bounds As New RectangleF(0, -800, Math.Max(180, 1000 * advance), 1050)
        If primaryPath.PointCount > 0 Then bounds = RectangleF.Union(bounds, primaryPath.GetBounds())
        If referencePath.PointCount > 0 Then bounds = RectangleF.Union(bounds, referencePath.GetBounds())
        Dim zoom = Math.Min((Width - 38 * scale) / bounds.Width, (Height - 30 * scale) / bounds.Height)
        Dim originX = (Width - bounds.Width * zoom) / 2.0F - bounds.X * zoom
        Dim baseline = (Height - bounds.Height * zoom) / 2.0F - bounds.Y * zoom
        Using rule As New Pen(Edge, scale)
            g.DrawLine(rule, 0, baseline, Width, baseline)
            g.DrawLine(rule, originX, 0, originX, Height)
        End Using
        g.TranslateTransform(originX, baseline)
        g.ScaleTransform(zoom, zoom)
        PaintShape(g, primaryPath, primaryAdvance, Accent, scale / zoom)
        If overlay Then PaintShape(g, referencePath, referenceAdvance, GlyphGrid.Secondary, scale / zoom)
    End Sub

    Private Sub PaintShape(g As Graphics, path As GraphicsPath, advance As Single, tint As Color, unit As Single)
        If path.PointCount = 0 Then Return
        Using line As New Pen(tint, 1.45F * unit), fill As New SolidBrush(Color.FromArgb(If(overlay, 68, 220), tint))
            g.FillPath(fill, path)
            g.DrawPath(line, path)
            line.DashStyle = DashStyle.Dash
            line.Width = unit
            g.DrawLine(line, advance * 1000, -850, advance * 1000, 260)
        End Using
    End Sub
End Class

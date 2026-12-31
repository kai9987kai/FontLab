Option Strict On

Imports System.Collections.Generic
Imports System.Drawing
Imports System.Windows.Forms

' Keep native ListBox navigation, scrolling and accessible item names.
Public Class TypefaceList
    Inherits ListBox

    Public Event FavoriteRequested(name As String)
    Public Property Favorites As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

    Private ReadOnly hints As New ToolTip()
    Private ReadOnly nameFont As Font = UiFont(9.5F)
    Private Const labelFlags As TextFormatFlags = TextFormatFlags.SingleLine Or
        TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPrefix Or TextFormatFlags.NoPadding Or
        TextFormatFlags.PreserveGraphicsClipping
    Private factor As Single = 1
    Private hovered As Integer = -1
    Private overStar As Boolean
    Private pressedName As String

    Public Sub New()
        DrawMode = DrawMode.OwnerDrawFixed
        BorderStyle = BorderStyle.None
        IntegralHeight = False
        BackColor = Color.White
        ForeColor = Ink
        AccessibleName = "Typefaces"
        AccessibleDescription = "Use the arrow keys to preview fonts. Press Space to toggle a favourite."
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or
                 ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
    End Sub

    Protected Overrides Sub OnHandleCreated(e As EventArgs)
        MyBase.OnHandleCreated(e)
        Using g As Graphics = CreateGraphics()
            factor = g.DpiX / 96.0F
        End Using
        ItemHeight = Math.Min(255, Px(54))
    End Sub

    Private Function Px(value As Integer) As Integer
        Return CInt(value * factor)
    End Function

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        If Items.Count = 0 Then
            TextRenderer.DrawText(e.Graphics, "No matching fonts", Font,
                                  New Rectangle(0, 0, ClientSize.Width, ItemHeight), Muted,
                                  labelFlags Or TextFormatFlags.HorizontalCenter)
            Return
        End If
        For i As Integer = TopIndex To Items.Count - 1
            Dim row As Rectangle = GetItemRectangle(i)
            If row.Top >= e.ClipRectangle.Bottom Then Exit For
            If row.Bottom > e.ClipRectangle.Top Then DrawRow(e.Graphics, i, row)
        Next
    End Sub

    Private Sub DrawRow(g As Graphics, index As Integer, row As Rectangle)
        Dim familyName As String = CStr(Items(index))
        Dim selected As Boolean = index = SelectedIndex
        Dim focusRow As Boolean = Focused AndAlso ShowFocusCues AndAlso index = Math.Max(0, SelectedIndex)
        If selected OrElse index = hovered OrElse focusRow Then
            RoundBox(g, Rectangle.Inflate(row, -Px(8), -Px(2)), Px(7),
                     If(selected, Mint, Workspace), If(focusRow, Accent, Color.Empty))
        End If

        Dim sample As New Rectangle(Px(18), row.Top, Px(50), row.Height)
        Using face As Font = PreviewFont(familyName)
            TextRenderer.DrawText(g, "Aa", If(face, Font), sample, If(selected, Accent, ForeColor), labelFlags)
        End Using
        Dim caption As New Rectangle(Px(76), row.Top, Math.Max(0, row.Width - Px(116)), row.Height)
        TextRenderer.DrawText(g, familyName, nameFont, caption, ForeColor, labelFlags Or TextFormatFlags.EndEllipsis)
        Dim saved As Boolean = Favorites.Contains(familyName)
        Dim hot As Boolean = index = hovered AndAlso overStar
        Symbol(g, If(saved, "star-filled", "star"), row.Right - Px(34), row.Top + (row.Height - Px(20)) \ 2,
               If(saved OrElse hot, Accent, Color.FromArgb(146, 155, 149)))
    End Sub

    Private Shared Function PreviewFont(familyName As String) As Font
        Try
            Using family As New FontFamily(familyName)
                For Each style As FontStyle In New FontStyle() {FontStyle.Regular, FontStyle.Bold,
                                                               FontStyle.Italic, FontStyle.Bold Or FontStyle.Italic}
                    If family.IsStyleAvailable(style) Then Return New Font(family, 19.0F, style)
                Next
            End Using
        Catch ex As ArgumentException
            ' A font may have been uninstalled while the window was open.
        End Try
        Return Nothing
    End Function

    Private Function IsStar(index As Integer, point As Point) As Boolean
        If index < 0 Then Return False
        Dim row As Rectangle = GetItemRectangle(index)
        Return Math.Abs(point.X - row.Right + Px(24)) <= Px(16) AndAlso
               Math.Abs(point.Y - row.Top - row.Height \ 2) <= Px(16)
    End Function

    Private Sub UpdateHover(index As Integer, star As Boolean)
        If index = hovered AndAlso star = overStar Then Return
        If hovered >= 0 AndAlso hovered < Items.Count Then Invalidate(GetItemRectangle(hovered))
        hovered = index
        overStar = star
        Cursor = If(star, Cursors.Hand, Cursors.Default)
        Dim message As String = ""
        If index >= 0 Then
            Invalidate(GetItemRectangle(index))
            Dim familyName As String = CStr(Items(index))
            If star Then
                message = If(Favorites.Contains(familyName), "Remove from favourites", "Add to favourites")
            ElseIf TextRenderer.MeasureText(familyName, nameFont, Size.Empty, labelFlags).Width > ClientSize.Width - Px(116) Then
                message = familyName
            End If
        End If
        hints.SetToolTip(Me, message)
    End Sub

    Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
        MyBase.OnMouseMove(e)
        Dim index As Integer = IndexFromPoint(e.Location)
        UpdateHover(index, IsStar(index, e.Location))
    End Sub

    Protected Overrides Sub OnMouseLeave(e As EventArgs)
        UpdateHover(-1, False)
        MyBase.OnMouseLeave(e)
    End Sub

    ' Native selection happens before MouseDown, so intercept the star hit here.
    Protected Overrides Sub WndProc(ByRef m As Message)
        Const WM_LBUTTONDOWN As Integer = &H201, WM_LBUTTONUP As Integer = &H202, WM_LBUTTONDBLCLK As Integer = &H203
        Const WM_VSCROLL As Integer = &H115, WM_MOUSEWHEEL As Integer = &H20A, LB_RESETCONTENT As Integer = &H184
        If m.Msg = WM_VSCROLL OrElse m.Msg = WM_MOUSEWHEEL OrElse m.Msg = LB_RESETCONTENT Then UpdateHover(-1, False)
        If m.Msg = WM_LBUTTONDOWN OrElse m.Msg = WM_LBUTTONDBLCLK OrElse
            (m.Msg = WM_LBUTTONUP AndAlso pressedName IsNot Nothing) Then
            Dim packed As Long = m.LParam.ToInt64()
            Dim pt As New Point(CInt(packed And &HFFFFL), CInt((packed >> 16) And &HFFFFL))
            Dim index As Integer = IndexFromPoint(pt)
            If m.Msg = WM_LBUTTONUP Then
                Dim original As String = pressedName
                Capture = False
                If IsStar(index, pt) AndAlso original = CStr(Items(index)) Then
                    UpdateHover(-1, False)
                    RaiseEvent FavoriteRequested(original)
                End If
                Return
            ElseIf IsStar(index, pt) Then
                pressedName = CStr(Items(index))
                Capture = True
                Return
            End If
        End If
        MyBase.WndProc(m)
    End Sub

    Protected Overrides Sub OnMouseCaptureChanged(e As EventArgs)
        If Not Capture Then pressedName = Nothing
        MyBase.OnMouseCaptureChanged(e)
    End Sub

    Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
        If e.KeyData = Keys.Space AndAlso SelectedIndex >= 0 Then
            e.SuppressKeyPress = True
            RaiseEvent FavoriteRequested(CStr(SelectedItem))
        Else
            MyBase.OnKeyDown(e)
        End If
    End Sub

    Protected Overrides Sub OnSelectedIndexChanged(e As EventArgs)
        MyBase.OnSelectedIndexChanged(e)
        Invalidate()
    End Sub

    Protected Overrides Sub OnGotFocus(e As EventArgs)
        MyBase.OnGotFocus(e)
        Invalidate()
    End Sub

    Protected Overrides Sub OnLostFocus(e As EventArgs)
        MyBase.OnLostFocus(e)
        Invalidate()
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            hints.Dispose()
            nameFont.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub
End Class

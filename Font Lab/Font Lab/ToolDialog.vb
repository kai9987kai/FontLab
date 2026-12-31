Option Strict On

' Shared DPI-aware controls for tools that edit a copy of the current specimen.
Friend MustInherit Class ToolDialog
    Inherits Form

    Private ReadOnly factor As Single

    Protected Sub New(owner As Form, title As String, w As Integer, h As Integer)
        Using g = owner.CreateGraphics()
            factor = g.DpiX / 96.0F
        End Using
        Text = title
        Icon = owner.Icon
        Font = owner.Font
        BackColor = Workspace
        ForeColor = Ink
        AutoScaleMode = AutoScaleMode.None
        FormBorderStyle = FormBorderStyle.FixedDialog
        Dim content As New Size(Px(w), Px(h))
        ClientSize = content
        ' Keep the actions reachable on small screens with high display scaling.
        Dim area = Screen.FromControl(owner).WorkingArea
        If Width > area.Width OrElse Height > area.Height Then
            AutoScroll = True
            AutoScrollMinSize = content
            Size = New Size(Math.Min(area.Width, Width + SystemInformation.VerticalScrollBarWidth),
                            Math.Min(area.Height, Height + SystemInformation.HorizontalScrollBarHeight))
        End If
        StartPosition = FormStartPosition.CenterParent
        MinimizeBox = False
        MaximizeBox = False
        ShowInTaskbar = False
        DoubleBuffered = True
    End Sub

    Protected Function Px(units As Integer) As Integer
        Return CInt(units * factor)
    End Function

    Protected Sub Put(host As Control, item As Control, x As Integer, y As Integer, w As Integer, h As Integer)
        host.Controls.Add(item)
        item.SetBounds(Px(x), Px(y), Px(x + w) - Px(x), Px(y + h) - Px(y))
    End Sub

    Protected Function Card(x As Integer, y As Integer, w As Integer, h As Integer) As Surface
        Dim item As New Surface()
        Put(Me, item, x, y, w, h)
        Return item
    End Function

    Protected Function Caption(host As Control, value As String, x As Integer, y As Integer, w As Integer, h As Integer,
                               Optional sizePt As Single = 10, Optional strong As Boolean = False) As Label
        Dim item As New Label With {.Text = value, .Font = UiFont(sizePt, strong), .ForeColor = If(strong, Ink, Muted),
            .AutoEllipsis = True, .TextAlign = ContentAlignment.MiddleLeft, .UseMnemonic = False}
        Put(host, item, x, y, w, h)
        Return item
    End Function

    Protected Function ToolButton(host As Control, key As String, label As String, x As Integer, y As Integer,
                                  widthUnits As Integer, handler As EventHandler, Optional kind As String = "outline",
                                  Optional iconName As String = "") As LabButton
        Dim item As New LabButton With {.Name = key, .Text = label, .AccessibleName = label, .Kind = kind,
            .Font = UiFont(10, True), .Glyph = iconName, .ForeColor = Ink}
        Put(host, item, x, y, widthUnits, 36)
        If handler IsNot Nothing Then AddHandler item.Click, handler
        Return item
    End Function

    Protected Function Dismiss(x As Integer, y As Integer, Optional value As String = "Cancel") As LabButton
        Dim item = ToolButton(Me, "cancel", value, x, y, 88, Nothing)
        item.DialogResult = DialogResult.Cancel
        CancelButton = item
        Return item
    End Function

    Protected Function Choices(host As Control, key As String, label As String, x As Integer, y As Integer,
                               w As Integer, ParamArray options As String()) As ComboBox
        Dim item As New ComboBox With {.Name = key, .AccessibleName = label, .DropDownStyle = ComboBoxStyle.DropDownList,
                                       .FlatStyle = FlatStyle.Flat, .Font = UiFont(10)}
        item.Items.AddRange(options)
        item.SelectedIndex = 0
        Put(host, item, x, y, w, 28)
        Return item
    End Function

    Protected Function SearchInput(key As String, label As String, x As Integer, y As Integer, w As Integer) As TextBox
        Dim frame = Card(x, y, w, 36)
        frame.Search = True
        Dim item As New TextBox With {.BorderStyle = BorderStyle.None, .AccessibleName = label, .Name = key,
                                      .Font = UiFont(10.5F), .ForeColor = Ink}
        Put(frame, item, 36, 8, w - 45, 24)
        AddHandler item.Enter, Sub() Highlight(frame, Accent)
        AddHandler item.Leave, Sub() Highlight(frame, Edge)
        Return item
    End Function

    Private Sub Highlight(frame As Surface, tint As Color)
        frame.Outline = tint
        frame.Invalidate()
    End Sub

    Protected Sub CopyText(value As String, feedback As Label, message As String)
        Try
            Clipboard.SetText(value)
            feedback.Text = message
        Catch ex As Runtime.InteropServices.ExternalException
            feedback.Text = "Clipboard is busy. Try again."
        End Try
    End Sub
End Class

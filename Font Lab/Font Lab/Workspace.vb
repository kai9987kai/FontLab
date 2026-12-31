Option Strict On

Partial Public Class Form1
    Private ReadOnly buttons As New Dictionary(Of String, LabButton)()
    Private ReadOnly header, library, topLine, sideLine, toolLine, paperLine, separator, styleLine, alignLine As New Panel()
    Private ReadOnly card, editor, finder, stepper, inkWell, paperWell As New Surface()
    Private ReadOnly search, sampleText, fontSize, inkCode, paperCode As New TextBox()
    Private ReadOnly faces As New TypefaceList()
    Private ReadOnly preview As New ProofCanvas()
    Private ReadOnly referenceBox As New ComboBox()
    Private mark, titleLabel, libraryTitle, countLabel, hint, unitLabel, against, inkLabel, paperLabel As Label
    Private stats As LabButton
    Private sampleLabel, counter, notice As Label
    Private dpiScale As Single = 1
    Private ready As Boolean

    Private Function Caption(parentControl As Control, value As String, points As Single, Optional strong As Boolean = False) As Label
        Dim item As New Label With {.Text = value, .Font = UiFont(points, strong), .ForeColor = Ink, .AutoEllipsis = True,
                                    .TextAlign = ContentAlignment.MiddleLeft, .UseMnemonic = False}
        parentControl.Controls.Add(item)
        Return item
    End Function

    Private Function ActionButton(host As Control, key As String, value As String, help As String,
                                  Optional icon As String = "", Optional kind As String = "",
                                  Optional arrow As Boolean = False) As LabButton
        Dim item As New LabButton With {.Text = value, .Name = key, .Glyph = icon, .Kind = kind, .Arrow = arrow,
                                       .ForeColor = Ink, .AccessibleName = help, .Font = UiFont(10, True)}
        tips.SetToolTip(item, help)
        buttons.Add(key, item)
        host.Controls.Add(item)
        AddHandler item.Click, Sub() RunCommand(key)
        Return item
    End Function

    Private Sub AddField(box As TextBox, frame As Surface, key As String, help As String)
        box.Name = key
        box.AccessibleName = help
        box.BorderStyle = BorderStyle.None
        box.BackColor = frame.BackColor
        box.ForeColor = Ink
        box.Font = UiFont(10.5F)
        frame.Controls.Add(box)
        tips.SetToolTip(box, help)
        AddHandler box.Enter, Sub() OutlineField(frame, True)
        AddHandler box.Leave, Sub() OutlineField(frame, False)
    End Sub

    Private Sub OutlineField(frame As Surface, focused As Boolean)
        frame.Outline = If(focused, Accent, Edge)
        frame.Invalidate()
    End Sub

    Private Sub BuildWorkspace()
        BackColor = Workspace
        Font = UiFont(10)
        DoubleBuffered = True
        header.BackColor = Color.White
        library.BackColor = Color.White
        For Each rule In {topLine, sideLine, toolLine, paperLine, separator, styleLine, alignLine}
            rule.BackColor = Edge
        Next
        Controls.AddRange({header, library, topLine, sideLine, card, editor})
        header.Controls.Add(separator)
        mark = Caption(header, "F", 18, True)
        mark.Font = New Font("Georgia", 18, FontStyle.Bold Or FontStyle.Italic)
        mark.TextAlign = ContentAlignment.MiddleCenter
        mark.BackColor = Accent
        mark.ForeColor = Color.White
        titleLabel = Caption(header, "Font Lab", 15, True)
        ActionButton(header, "file", "File", "File menu", , , True)
        ActionButton(header, "undo", "", "Undo (Ctrl+Z)", "undo")
        ActionButton(header, "redo", "", "Redo (Ctrl+Y)", "redo")
        ActionButton(header, "match", "Match fonts", "Match installed fonts to the sample (Ctrl+M)", "match")
        ActionButton(header, "atlas", "Glyph map", "Browse glyphs and compare outlines (Ctrl+Shift+G)", "map")
        ActionButton(header, "css", "Copy CSS", "Copy CSS for the primary font (Ctrl+Shift+C)", "code", "outline")
        ActionButton(header, "export", "Export PNG", "Export the entire proof (Ctrl+E)", "download", "primary")
        ActionButton(header, "formats", "", "More export options (Ctrl+Shift+E)", "down", "primary")
        notice = Caption(header, "", 9.5F, True)
        notice.ForeColor = Accent
        notice.TextAlign = ContentAlignment.MiddleRight

        libraryTitle = Caption(library, "Typefaces", 13, True)
        countLabel = Caption(library, "", 10, True)
        countLabel.ForeColor = Muted
        countLabel.TextAlign = ContentAlignment.MiddleRight
        library.Controls.AddRange({finder, faces})
        finder.Search = True
        AddField(search, finder, "search", "Search installed fonts (Ctrl+F)")
        hint = Caption(finder, "Search fonts", 10.5F)
        hint.ForeColor = Muted
        hint.BringToFront()
        AddHandler hint.Click, Sub() search.Focus()
        ActionButton(finder, "clear", "", "Clear search (Esc)", "clear").Visible = False
        ActionButton(library, "stars", "", "Show favourites only", "star", "outline")
        faces.Name = "families"
        ActionButton(Me, "single", "Specimen", "Preview a single font (Ctrl+1)", "single", "tab")
        ActionButton(Me, "compare", "Compare", "Compare two fonts (Ctrl+2)", "compare", "tab")
        ActionButton(Me, "scale", "Type scale", "Preview a range of sizes (Ctrl+3)", "scale", "tab")
        ActionButton(Me, "fit", "Fit text", "Find a point size that fits the whole proof (Ctrl+0)", , "tab")
        ActionButton(Me, "guides", "Guides", "Toggle baseline guides (Ctrl+G)", "guides", "tab")
        ActionButton(Me, "reset", "Reset", "Restore the default specimen (Ctrl+R)", "reset", "tab")

        card.Radius = 12
        card.Controls.AddRange({toolLine, paperLine, styleLine, alignLine, stepper, preview, referenceBox, inkWell, paperWell})
        ActionButton(card, "font", "", "Font, style and colour (Ctrl+D)", , "family", True).Font = UiFont(11, True)
        ActionButton(card, "typeset", "Typesetting", "Line height, column width and type scale (Ctrl+Shift+T)", "settings")
        ActionButton(stepper, "minus", "", "Decrease point size (Ctrl+minus)", "minus")
        ActionButton(stepper, "plus", "", "Increase point size (Ctrl+plus)", "plus")
        AddField(fontSize, stepper, "size", "Point size from 1 to 512")
        fontSize.TextAlign = HorizontalAlignment.Center
        unitLabel = Caption(stepper, "pt", 9.5F)
        unitLabel.ForeColor = Muted
        ActionButton(card, "bold", "B", "Bold (Ctrl+B)").Font = New Font("Segoe UI", 11, FontStyle.Bold)
        ActionButton(card, "italic", "I", "Italic (Ctrl+I)").Font = New Font("Georgia", 12, FontStyle.Italic)
        ActionButton(card, "underline", "U", "Underline (Ctrl+U)").Font = New Font("Segoe UI", 11, FontStyle.Underline)
        ActionButton(card, "strike", "S", "Strikethrough").Font = New Font("Segoe UI", 11, FontStyle.Strikeout)
        ActionButton(card, "left", "", "Align left", "left")
        ActionButton(card, "center", "", "Centre", "center")
        ActionButton(card, "right", "", "Align right", "right")
        against = Caption(card, "Compare with", 10, True)
        referenceBox.Name = "reference"
        referenceBox.AccessibleName = "Comparison font"
        referenceBox.DropDownStyle = ComboBoxStyle.DropDownList
        referenceBox.FlatStyle = FlatStyle.Flat
        referenceBox.IntegralHeight = False
        referenceBox.DropDownHeight = Px(300)
        ActionButton(card, "swapFaces", "Swap fonts", "Swap primary and comparison fonts", "swap")
        AddHandler preview.DoubleClick, Sub() EditSample()

        inkLabel = Caption(card, "Ink", 9.5F, True)
        paperLabel = Caption(card, "Paper", 9.5F, True)
        ActionButton(inkWell, "colour", "", "Text colour (Ctrl+K)")
        ActionButton(paperWell, "paper", "", "Background colour")
        AddField(inkCode, inkWell, "inkCode", "Ink colour in hex, e.g. #20221F")
        AddField(paperCode, paperWell, "paperCode", "Paper colour in hex, e.g. #FFFEFA")
        For Each field In {inkCode, paperCode}
            field.Font = New Font("Consolas", 10.5F)
        Next
        ActionButton(card, "swap", "", "Swap ink and paper", "swap")
        ActionButton(card, "palettes", "Palettes", "Apply a colour pair", "palette", , True)
        stats = ActionButton(card, "contrast", "", "Check the contrast ratio and adjust colours (Ctrl+Shift+K)", , , True)
        stats.Font = UiFont(9.5F, True)

        sampleLabel = Caption(editor, "Sample text", 10.5F, True)
        counter = Caption(editor, "", 9.5F)
        counter.ForeColor = Muted
        ActionButton(editor, "glyphs", "Check glyphs", "Check the font for missing characters (Ctrl+L)", "search", "outline")
        ActionButton(editor, "samples", "Samples", "Try a different text sample", , "outline", True)
        AddField(sampleText, editor, "sample", "Edit the live sample (Ctrl+T)")
        sampleText.Multiline = True
        sampleText.AcceptsReturn = True
        sampleText.MaxLength = Specimen.MaxSampleLength
        sampleText.ScrollBars = ScrollBars.Vertical
        sampleText.Font = UiFont(11.5F)
    End Sub

    Private Function Px(value As Integer) As Integer
        Return CInt(value * dpiScale)
    End Function

    Private Sub Place(item As Control, x As Integer, y As Integer, w As Integer, h As Integer)
        Dim scroll = If(AutoScroll AndAlso item.Parent Is Me, AutoScrollPosition, Point.Empty)
        item.SetBounds(Px(x) + scroll.X, Px(y) + scroll.Y, Px(x + w) - Px(x), Px(y + h) - Px(y))
    End Sub

    Private Sub UpdateContrast()
        Dim ratio = doc.Contrast()
        Dim display = ratio.ToString("0.00") & ":1"
        stats.ForeColor = If(ratio >= 4.5, Accent, Color.FromArgb(161, 68, 19))
        stats.Text = If(stats.Width < Px(148), "", "Contrast  ") & display
        stats.AccessibleName = "Contrast " & display & ". Adjust colours (Ctrl+Shift+K)"
    End Sub

    Private Sub ArrangeWorkspace() Handles MyBase.SizeChanged
        If Not ready OrElse WindowState = FormWindowState.Minimized Then Return
        Dim w = Math.Max(900, CInt(ClientSize.Width / dpiScale)), h = Math.Max(448, CInt(ClientSize.Height / dpiScale))
        Dim rail = Math.Min(306, Math.Max(230, CInt(w * 0.235)))
        Dim gap = If(w < 1030, 16, 26)
        Dim top = If(h < 680, 56, 66)
        Dim x = rail + gap, cw = w - x - gap
        Dim row = top + If(h < 680, 9, 15)
        Dim cy = row + If(h < 680, 45, 51)
        Dim editHeight = Math.Max(If(h < 520, 85, 96), Math.Min(144, CInt(h * 0.155)))
        Dim editY = h - editHeight - Math.Min(gap, 20)
        Dim ch = editY - cy - 16
        Dim proofY = If(doc.Mode = "compare", 106, 61)
        Dim barY = ch - 58
        SuspendLayout()
        Place(header, 0, 0, w, top)
        Place(topLine, 0, top - 1, w, 1)
        Place(library, 0, top, rail, h - top)
        Place(sideLine, rail, top, 1, h - top)
        Dim my = (top - 36) \ 2
        Place(mark, 20, my, 36, 36)
        Place(titleLabel, 66, my - 1, 104, 36)
        Place(separator, 179, my + 5, 1, 26)
        Place(buttons("file"), 190, my, 70, 36)
        Place(buttons("undo"), 268, my, 36, 36)
        Place(buttons("redo"), 306, my, 36, 36)
        Dim compact = w < 1080
        buttons("match").Text = If(compact, "", "Match fonts")
        buttons("atlas").Text = If(compact, "", "Glyph map")
        Place(buttons("match"), 352, my, If(compact, 36, 130), 36)
        Place(buttons("atlas"), If(compact, 391, 486), my, If(compact, 36, 120), 36)
        Dim noticeX = If(compact, 432, 614)
        Place(notice, noticeX, my, w - 338 - noticeX, 36)
        Place(buttons("css"), w - 324, my - 1, 122, 38)
        Place(buttons("export"), w - 192, my - 1, 134, 38)
        Place(buttons("formats"), w - 55, my - 1, 35, 38)
        Place(libraryTitle, 20, 15, rail - 116, 32)
        Place(countLabel, rail - 104, 15, 84, 32)
        Place(finder, 16, 59, rail - 78, 38)
        Place(search, 35, 9, rail - 145, 24)
        Place(hint, 33, 5, rail - 122, 28)
        Place(buttons("clear"), rail - 109, 5, 28, 28)
        Place(buttons("stars"), rail - 54, 59, 38, 38)
        Place(faces, 0, 111, rail, h - top - 111)
        Place(buttons("single"), x, row, 119, 36)
        Place(buttons("compare"), x + 123, row, 112, 36)
        Place(buttons("scale"), x + 239, row, 119, 36)
        Place(buttons("fit"), x + cw - 277, row, 78, 36)
        Place(buttons("guides"), x + cw - 191, row, 97, 36)
        Place(buttons("reset"), x + cw - 90, row, 90, 36)
        Place(card, x, cy, cw, ch)
        Dim settingsWidth = If(cw < 760, 36, 128)
        buttons("typeset").Text = If(settingsWidth = 36, "", "Typesetting")
        Place(buttons("font"), 12, 12, cw - 475 - settingsWidth, 36)
        Place(buttons("typeset"), cw - 457 - settingsWidth, 12, settingsWidth, 36)
        Place(stepper, cw - 449, 12, 132, 36)
        Place(buttons("minus"), 2, 2, 30, 32)
        Place(fontSize, 32, 8, 46, 21)
        Place(unitLabel, 79, 5, 21, 26)
        Place(buttons("plus"), 100, 2, 30, 32)
        Place(styleLine, cw - 304, 18, 1, 24)
        Dim names = {"bold", "italic", "underline", "strike", "left", "center", "right"}
        For i = 0 To names.Length - 1
            Place(buttons(names(i)), cw - 291 + i * 36 + If(i >= 4, 24, 0), 12, 34, 36)
        Next
        Place(alignLine, cw - 136, 18, 1, 24)
        Place(against, 21, 60, 108, 34)
        Place(referenceBox, 134, 64, Math.Min(320, cw - 326), 32)
        Place(buttons("swapFaces"), Math.Min(464, cw - 182), 59, 125, 35)
        Place(toolLine, 1, proofY - 1, cw - 2, 1)
        Place(preview, 1, proofY, cw - 2, barY - proofY)
        Place(paperLine, 1, barY, cw - 2, 1)
        Place(inkLabel, 20, barY + 12, 27, 34)
        Place(inkWell, 51, barY + 12, 109, 34)
        Place(buttons("swap"), 166, barY + 11, 34, 36)
        Place(paperLabel, 207, barY + 12, 42, 34)
        Place(paperWell, 254, barY + 12, 109, 34)
        Place(buttons("colour"), 2, 2, 31, 30)
        Place(buttons("paper"), 2, 2, 31, 30)
        Place(inkCode, 36, 8, 70, 22)
        Place(paperCode, 36, 8, 70, 22)
        Place(buttons("palettes"), 374, barY + 11, 121, 36)
        Dim statsWidth = Math.Min(159, cw - 506)
        Place(stats, cw - statsWidth - 10, barY + 12, statsWidth, 34)
        UpdateContrast()
        Place(editor, x, editY, cw, editHeight)
        Place(sampleLabel, 19, 9, 101, 30)
        Place(counter, 122, 10, 162, 30)
        Place(buttons("glyphs"), cw - 274, 9, 139, 32)
        Place(buttons("samples"), cw - 126, 9, 110, 32)
        Place(sampleText, 21, 49, cw - 36, editHeight - 59)
        ResumeLayout(False)
    End Sub
End Class

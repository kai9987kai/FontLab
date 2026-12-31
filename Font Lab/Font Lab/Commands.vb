Option Strict On
Imports System.IO

Partial Public Class Form1
    Private Const filter As String = "Font Lab specimen (*.fontlab)|*.fontlab"
    Private popup As ContextMenuStrip

    Private Sub MenuAction(label As String, key As String, Optional shortcut As String = "")
        Dim item As New ToolStripMenuItem(label) With {.ShortcutKeyDisplayString = shortcut}
        AddHandler item.Click, Sub() RunCommand(key)
        popup.Items.Add(item)
    End Sub

    Private Sub SampleOption(label As String, text As String)
        Dim item = popup.Items.Add(label)
        AddHandler item.Click, Sub() Apply(NewSample(text))
    End Sub

    Private Function NewSample(value As String) As Specimen
        Dim nextDoc = doc.Copy()
        nextDoc.Sample = value
        Return nextDoc
    End Function

    Private Sub BrowseGlyphs()
        Dim start = sampleText.SelectionStart
        Dim finish = start + sampleText.SelectionLength
        ' Keep a selection at a UTF-16 boundary even around pasted supplementary characters.
        If start > 0 AndAlso start < doc.Sample.Length AndAlso Char.IsLowSurrogate(doc.Sample(start)) Then start -= 1
        If finish > 0 AndAlso finish < doc.Sample.Length AndAlso Char.IsLowSurrogate(doc.Sample(finish)) Then finish += 1
        Dim room = Specimen.MaxSampleLength - doc.Sample.Length + finish - start
        Using dialog As New AtlasDialog(Me, doc, room)
            If dialog.ShowDialog(Me) <> DialogResult.OK Then Return
            Dim value = dialog.Character
            If value.Length = 0 OrElse value.Length > room Then Return
            Apply(NewSample(doc.Sample.Substring(0, start) & value & doc.Sample.Substring(finish)))
            sampleText.Focus()
            sampleText.Select(start + value.Length, 0)
            sampleText.ScrollToCaret()
        End Using
    End Sub

    Private Sub PngOption(multiplier As Integer, transparent As Boolean)
        Dim dimensions = preview.OutputSize(multiplier)
        Dim label = If(transparent, "Transparent PNG", "PNG")
        Dim item = popup.Items.Add(String.Format("{0}  ·  {1}×     {2} × {3} px", label, multiplier, dimensions.Width, dimensions.Height))
        AddHandler item.Click, Sub() ExportProof(multiplier, transparent)
    End Sub

    Private Sub PaletteOption(label As String, foreground As String, background As String)
        Dim nextDoc = doc.Copy()
        Specimen.TryColor(foreground, nextDoc.Ink)
        Specimen.TryColor(background, nextDoc.Paper)
        Dim item = popup.Items.Add("  " & label & "     " & nextDoc.Contrast().ToString("0.0") & ":1  ")
        item.ForeColor = nextDoc.Ink
        item.BackColor = nextDoc.Paper
        AddHandler item.Click, Sub() Apply(nextDoc)
    End Sub

    Private Sub ShowMenu(key As String)
        If popup IsNot Nothing Then popup.Dispose()
        popup = New ContextMenuStrip(components) With {.ShowImageMargin = False, .Font = Font}
        Select Case key
            Case "file"
                MenuAction("&New specimen", "new", "Ctrl+N")
                MenuAction("&Open…", "open", "Ctrl+O")
                MenuAction("&Save", "save", "Ctrl+S")
                MenuAction("Save &as…", "saveAs", "Ctrl+Shift+S")
                popup.Items.Add(New ToolStripSeparator())
                MenuAction("&Font…", "font", "Ctrl+D")
                MenuAction("&Colour…", "colour", "Ctrl+K")
                MenuAction("Paper colour…", "paper")
                MenuAction("Typesetting…", "typeset", "Ctrl+Shift+T")
                MenuAction("Contrast…", "contrast", "Ctrl+Shift+K")
                MenuAction("Match fonts…", "match", "Ctrl+M")
                MenuAction("Glyph map…", "atlas", "Ctrl+Shift+G")
                popup.Items.Add(New ToolStripSeparator())
                MenuAction("Copy CSS", "css", "Ctrl+Shift+C")
                MenuAction("&Export PNG…", "export", "Ctrl+E")
                MenuAction("Export HTML…", "html", "Ctrl+Shift+H")
                popup.Items.Add(New ToolStripSeparator())
                MenuAction("C&lose", "close", "Alt+F4")
            Case "formats"
                For multiplier = 1 To 3
                    PngOption(multiplier, False)
                Next
                popup.Items.Add(New ToolStripSeparator())
                For multiplier = 1 To 3
                    PngOption(multiplier, True)
                Next
                popup.Items.Add(New ToolStripSeparator())
                MenuAction("Export HTML…", "html", "Ctrl+Shift+H")
            Case "samples"
                SampleOption("Pangram", New Specimen().Sample)
                SampleOption("Headline", "A quiet revolution")
                SampleOption("Paragraph", "The first light slips through the blinds. Across the street, the baker turns the sign to open. A line forms in the cold, and the city begins to stir.")
                SampleOption("Alphabet", "ABCDEFGHIJKLMNOPQRSTUVWXYZ" & vbCrLf & "abcdefghijklmnopqrstuvwxyz")
                SampleOption("Numbers and symbols", "0123456789   $ £ € ¥   ½ ¾ %" & vbCrLf & "!? @ # & * + =  ( ) [ ] { }")
                SampleOption("Kerning and ligatures", "AVATAR  To  Wa  Yo  Ta" & vbCrLf & "fi  fl  ffi  ffl  office  affine")
                SampleOption("Lookalikes", "Il1|   O0Q   rn m   vv w   5S   2Z   8B")
                SampleOption("Multilingual", "Café  Ångström  Straße" & vbCrLf & "Ελληνικά  Привет  مرحبا" & vbCrLf & "你好  こんにちは  안녕하세요")
                popup.Items.Add(New ToolStripSeparator())
                MenuAction("Original Test Font · 36 pt", "original")
            Case "palettes"
                PaletteOption("Ivory", "20221F", "FFFEFA")
                PaletteOption("Forest", "134A36", "E7F4E6")
                PaletteOption("Midnight", "F1F3FF", "1D2442")
                PaletteOption("Clay", "78281B", "FFE4D4")
                PaletteOption("Cobalt", "153EC6", "F7F7FF")
                PaletteOption("Orchid", "F2DFFF", "412552")
                PaletteOption("Monochrome", "000000", "FFFFFF")
        End Select
        Dim anchor = buttons(key)
        Dim offset = If(key = "formats", anchor.Width - popup.GetPreferredSize(Size.Empty).Width, 0)
        popup.Show(anchor, New Point(offset, anchor.Height + Px(4)))
    End Sub

    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        If Not ready OrElse (popup IsNot Nothing AndAlso popup.Visible) Then Return MyBase.ProcessCmdKey(msg, keyData)
        If search.Focused AndAlso keyData = Keys.Escape Then
            search.Clear()
            preview.Focus()
            Return True
        End If
        If search.Focused AndAlso (keyData = Keys.Enter OrElse keyData = Keys.Down) Then
            If faces.Items.Count > 0 Then
                faces.SelectedIndex = 0
                faces.Focus()
            End If
            Return True
        End If
        Select Case keyData
            Case Keys.Control Or Keys.F
                search.Focus()
                search.SelectAll()
            Case Keys.Control Or Keys.T
                EditSample()
            Case Keys.Control Or Keys.M
                RunCommand("match")
            Case Keys.Control Or Keys.Shift Or Keys.G
                RunCommand("atlas")
            Case Keys.Control Or Keys.Shift Or Keys.T
                RunCommand("typeset")
            Case Keys.Control Or Keys.Shift Or Keys.K
                RunCommand("contrast")
            Case Keys.Control Or Keys.Shift Or Keys.E
                RunCommand("formats")
            Case Keys.Control Or Keys.Shift Or Keys.H
                RunCommand("html")
            Case Keys.Control Or Keys.D1
                RunCommand("single")
            Case Keys.Control Or Keys.D2
                RunCommand("compare")
            Case Keys.Control Or Keys.D3
                RunCommand("scale")
            Case Keys.Control Or Keys.G
                RunCommand("guides")
            Case Keys.Control Or Keys.D0
                RunCommand("fit")
            Case Keys.Control Or Keys.L
                RunCommand("glyphs")
            Case Keys.Control Or Keys.R
                RunCommand("reset")
            Case Keys.Control Or Keys.O
                RunCommand("open")
            Case Keys.Control Or Keys.N
                RunCommand("new")
            Case Keys.Control Or Keys.S
                RunCommand("save")
            Case Keys.Control Or Keys.Shift Or Keys.S
                RunCommand("saveAs")
            Case Keys.Control Or Keys.D
                RunCommand("font")
            Case Keys.Control Or Keys.K
                RunCommand("colour")
            Case Keys.Control Or Keys.E
                RunCommand("export")
            Case Keys.Control Or Keys.Shift Or Keys.C
                RunCommand("css")
            Case Keys.Control Or Keys.B
                RunCommand("bold")
            Case Keys.Control Or Keys.I
                RunCommand("italic")
            Case Keys.Control Or Keys.U
                RunCommand("underline")
            Case Keys.Control Or Keys.Oemplus, Keys.Control Or Keys.Add, Keys.Control Or Keys.Shift Or Keys.Oemplus
                RunCommand("plus")
            Case Keys.Control Or Keys.OemMinus, Keys.Control Or Keys.Subtract
                RunCommand("minus")
            Case Keys.Control Or Keys.Z, Keys.Control Or Keys.Y, Keys.Control Or Keys.Shift Or Keys.Z
                If search.Focused OrElse fontSize.Focused OrElse inkCode.Focused OrElse paperCode.Focused Then
                    Return MyBase.ProcessCmdKey(msg, keyData)
                End If
                RunCommand(If(keyData = (Keys.Control Or Keys.Z), "undo", "redo"))
            Case Else
                Return MyBase.ProcessCmdKey(msg, keyData)
        End Select
        Return True
    End Function

    Private Sub SwitchDocument(value As Specimen, path As String)
        doc = value
        saved = doc.Copy()
        fileName = path
        lastTyping = DateTime.MinValue
        undo.Clear()
        redo.Clear()
        onlyStars = False
        search.Clear()
        FilterFonts()
        RefreshDocument()
    End Sub

    Private Sub OpenDocument()
        Using picker As New OpenFileDialog With {.Filter = filter, .Title = "Open specimen"}
            If picker.ShowDialog(Me) = DialogResult.OK Then OpenPath(picker.FileName)
        End Using
    End Sub

    Private Function DroppedFile(data As IDataObject) As String
        If Not data.GetDataPresent(DataFormats.FileDrop) Then Return Nothing
        Dim paths = TryCast(data.GetData(DataFormats.FileDrop), String())
        If paths Is Nothing OrElse paths.Length <> 1 OrElse
           Not paths(0).EndsWith(".fontlab", StringComparison.OrdinalIgnoreCase) Then Return Nothing
        Return paths(0)
    End Function

    Private Sub AcceptFile(sender As Object, e As DragEventArgs) Handles MyBase.DragEnter
        If DroppedFile(e.Data) IsNot Nothing Then e.Effect = DragDropEffects.Copy
    End Sub

    Private Sub DropFile(sender As Object, e As DragEventArgs) Handles MyBase.DragDrop
        Dim path = DroppedFile(e.Data)
        If path IsNot Nothing Then OpenPath(path)
    End Sub

    Private Sub OpenPath(path As String)
        Try
            If fontSize.Focused OrElse inkCode.Focused OrElse paperCode.Focused Then preview.Focus()
            path = IO.Path.GetFullPath(path)
            If CanReplace() Then SwitchDocument(Specimen.Load(path), path)
        Catch ex As Exception
            ShowError("open the specimen", ex)
        End Try
    End Sub

    Private Function SaveDocument(saveAs As Boolean) As Boolean
        Dim path = fileName
        If saveAs OrElse String.IsNullOrEmpty(path) Then
            Using picker As New SaveFileDialog With {.Filter = filter, .DefaultExt = "fontlab", .Title = "Save specimen",
                                                      .FileName = If(String.IsNullOrEmpty(path), "Untitled", IO.Path.GetFileName(path))}
                If picker.ShowDialog(Me) <> DialogResult.OK Then Return False
                path = picker.FileName
            End Using
        End If
        Try
            doc.Save(path)
            fileName = path
            saved = doc.Copy()
            lastTyping = DateTime.MinValue
            RefreshDocument()
            Flash("Specimen saved")
            Return True
        Catch ex As Exception
            ShowError("save the specimen", ex)
            Return False
        End Try
    End Function

    Private Sub ExportHtml()
        Using picker As New SaveFileDialog With {.Filter = "HTML proof (*.html)|*.html", .DefaultExt = "html",
                                                  .Title = "Export HTML", .FileName = "Font Lab proof"}
            If picker.ShowDialog(Me) <> DialogResult.OK Then Return
            Try
                WebProof.Save(picker.FileName, WebProof.Render(doc))
                Flash("HTML exported")
            Catch ex As Exception
                ShowError("export the HTML proof", ex)
            End Try
        End Using
    End Sub

    Private Sub ExportProof(Optional multiplier As Integer = 1, Optional transparent As Boolean = False)
        Using picker As New SaveFileDialog With {.Filter = "PNG image (*.png)|*.png", .DefaultExt = "png",
                                                  .Title = "Export full proof", .FileName = "Font Lab proof"}
            If picker.ShowDialog(Me) <> DialogResult.OK Then Return
            Try
                preview.ExportPng(picker.FileName, multiplier, transparent)
                Flash("PNG exported")
            Catch ex As Exception
                ShowError("export the proof", ex)
            End Try
        End Using
    End Sub

    Private Sub ShowError(action As String, ex As Exception)
        MessageBox.Show(Me, "Could not " & action & "." & vbCrLf & ex.Message, "Font Lab", MessageBoxButtons.OK, MessageBoxIcon.Warning)
    End Sub

    Private Function CanReplace() As Boolean
        If doc.SameAs(saved) Then Return True
        Select Case MessageBox.Show(Me, "Save changes to this specimen?", "Font Lab",
                                    MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question)
            Case DialogResult.Yes
                Return SaveDocument(False)
            Case DialogResult.No
                Return True
            Case Else
                Return False
        End Select
    End Function

    Private Sub CheckChanges(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
        If ready Then
            If fontSize.Focused OrElse inkCode.Focused OrElse paperCode.Focused Then preview.Focus()
            e.Cancel = Not CanReplace()
        End If
    End Sub
End Class

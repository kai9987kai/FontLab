Option Strict On
Imports System.Globalization
Imports System.IO

Public Class Form1
    Private doc As New Specimen()
    Private saved As Specimen
    Private fileName As String
    Private ReadOnly undo As New List(Of Specimen)()
    Private ReadOnly redo As New List(Of Specimen)()
    Private ReadOnly installed As New List(Of String)()
    Private ReadOnly styleKeys As String() = {"bold", "italic", "underline", "strike"}
    Private ReadOnly favouritePath As String = Path.Combine(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Font Lab"), "favourites.txt")
    Private ReadOnly messageTimer As New Timer With {.Interval = 3500}
    Private updating As Boolean
    Private lastTyping As DateTime
    Private guidesOn As Boolean
    Private onlyStars As Boolean

    Private Sub Form1_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        SuspendLayout()
        Using g = CreateGraphics()
            dpiScale = g.DpiX / 96.0F
        End Using
        Dim area = Screen.FromControl(Me).WorkingArea
        Dim preferredMinimum = SizeFromClientSize(New Size(Px(900), Px(570)))
        MinimumSize = New Size(Math.Min(area.Width, preferredMinimum.Width), Math.Min(area.Height, preferredMinimum.Height))
        Dim compact As New Size(Px(900), Px(448))
        Dim frame = SizeFromClientSize(compact)
        If frame.Width > area.Width OrElse frame.Height > area.Height Then
            AutoScroll = True
            AutoScrollMinSize = compact
        End If
        Size = SizeFromClientSize(New Size(Px(1180), Px(780)))
        Size = New Size(Math.Min(area.Width, Width), Math.Min(area.Height, Height))
        Location = New Point(area.X + (area.Width - Width) \ 2, area.Y + (area.Height - Height) \ 2)
        BuildWorkspace()
        AllowDrop = True
        components.Add(messageTimer)
        AddHandler messageTimer.Tick, Sub() Flash("")
        For Each family In FontFamily.Families
            Using family
                installed.Add(family.Name)
            End Using
        Next
        installed.Sort(StringComparer.CurrentCultureIgnoreCase)
        referenceBox.Items.AddRange(installed.ToArray())
        LoadFavourites()
        AddHandler search.TextChanged, Sub() FilterFonts()
        AddHandler search.Enter, Sub() hint.Hide()
        AddHandler search.Leave, Sub() hint.Visible = search.TextLength = 0
        AddHandler faces.SelectedIndexChanged, AddressOf SelectFace
        AddHandler faces.FavoriteRequested, AddressOf ToggleFavourite
        AddHandler sampleText.TextChanged, AddressOf TypeSample
        AddHandler sampleText.Leave, Sub() lastTyping = DateTime.MinValue
        AddHandler referenceBox.SelectedIndexChanged, AddressOf SelectReference
        For Each field In {fontSize, inkCode, paperCode}
            AddHandler field.KeyDown, AddressOf FieldKey
            AddHandler field.Leave, AddressOf CommitField
        Next
        ready = True
        saved = doc.Copy()
        ArrangeWorkspace()
        FilterFonts()
        RefreshDocument()
        ResumeLayout(True)
        preview.Focus()
        Dim args = Environment.GetCommandLineArgs()
        If args.Length = 2 AndAlso args(1).EndsWith(".fontlab", StringComparison.OrdinalIgnoreCase) Then OpenPath(args(1))
    End Sub

    Private Sub Flash(message As String)
        messageTimer.Stop()
        notice.Text = message
        tips.SetToolTip(notice, message)
        If message <> "" Then messageTimer.Start()
    End Sub

    Private Sub LoadFavourites()
        Try
            If File.Exists(favouritePath) Then
                faces.Favorites.UnionWith(File.ReadAllLines(favouritePath))
            End If
        Catch ex As IOException
            Flash("Could not read favourites")
        Catch ex As UnauthorizedAccessException
            Flash("Could not read favourites")
        End Try
    End Sub

    Private Sub ToggleFavourite(name As String)
        If Not faces.Favorites.Add(name) Then faces.Favorites.Remove(name)
        If onlyStars Then
            FilterFonts()
        Else
            faces.Invalidate()
        End If
        Try
            Directory.CreateDirectory(Path.GetDirectoryName(favouritePath))
            File.WriteAllLines(favouritePath, faces.Favorites.ToArray())
        Catch ex As IOException
            Flash("Favourites kept for this session only")
        Catch ex As UnauthorizedAccessException
            Flash("Favourites kept for this session only")
        End Try
    End Sub

    Private Sub FilterFonts()
        Dim wasUpdating = updating
        updating = True
        faces.BeginUpdate()
        Try
            Dim query = search.Text.Trim()
            buttons("clear").Visible = search.TextLength > 0
            hint.Visible = Not search.Focused AndAlso search.TextLength = 0
            buttons("stars").Chosen = onlyStars
            buttons("stars").Glyph = If(onlyStars, "star-filled", "star")
            faces.Items.Clear()
            For Each name As String In installed
                If onlyStars AndAlso Not faces.Favorites.Contains(name) Then Continue For
                If name.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0 Then faces.Items.Add(name)
            Next
            countLabel.Text = faces.Items.Count.ToString() & If(faces.Items.Count = installed.Count, "", " / " & installed.Count.ToString())
            SyncFace()
        Finally
            faces.EndUpdate()
            updating = wasUpdating
        End Try
    End Sub

    Private Sub SyncFace()
        Dim index = faces.FindStringExact(doc.Family)
        If index = faces.SelectedIndex Then Return
        faces.SelectedIndex = index
        If index >= 0 Then faces.TopIndex = Math.Max(index - 2, 0)
    End Sub

    Private Sub SelectFace(sender As Object, e As EventArgs)
        If updating OrElse faces.SelectedIndex < 0 Then Return
        Dim nextDoc = doc.Copy()
        nextDoc.Family = CStr(faces.SelectedItem)
        Apply(nextDoc)
    End Sub

    Private Sub SelectReference(sender As Object, e As EventArgs)
        If updating OrElse referenceBox.SelectedIndex < 0 Then Return
        Dim nextDoc = doc.Copy()
        nextDoc.Reference = CStr(referenceBox.SelectedItem)
        Apply(nextDoc)
    End Sub

    Private Sub EditSample()
        sampleText.Focus()
        sampleText.SelectAll()
    End Sub

    Private Sub TypeSample(sender As Object, e As EventArgs)
        If updating Then Return
        Dim nextDoc = doc.Copy()
        nextDoc.Sample = sampleText.Text
        Apply(nextDoc, True)
    End Sub

    ' Combine a burst of typing into one undo step. Toolbar edits and saves end it.
    Private Sub Apply(nextDoc As Specimen, Optional typing As Boolean = False)
        If doc.SameAs(nextDoc) Then Return
        Dim now = DateTime.UtcNow
        If Not typing OrElse (now - lastTyping).TotalSeconds >= 0.8 Then
            undo.Add(doc)
            If undo.Count > 100 Then undo.RemoveAt(0)
        End If
        lastTyping = If(typing, now, DateTime.MinValue)
        redo.Clear()
        doc = nextDoc
        RefreshDocument()
    End Sub

    Private Sub Restore(source As List(Of Specimen), destination As List(Of Specimen))
        If source.Count = 0 Then Return
        lastTyping = DateTime.MinValue
        destination.Add(doc)
        doc = source(source.Count - 1)
        source.RemoveAt(source.Count - 1)
        RefreshDocument()
    End Sub

    Private Sub RefreshDocument()
        updating = True
        Try
            Text = If(doc.SameAs(saved), "", "*") & If(String.IsNullOrEmpty(fileName), "Font Lab",
                                                       Path.GetFileName(fileName) & " — Font Lab")
            buttons("undo").Enabled = undo.Count > 0
            buttons("redo").Enabled = redo.Count > 0
            Dim available = Enumerable.Contains(installed, doc.Family, StringComparer.OrdinalIgnoreCase)
            buttons("font").Text = doc.Family & If(available, "", " (missing)")
            For Each key In {"single", "compare", "scale"}
                buttons(key).Chosen = key = doc.Mode
            Next
            For Each key In {"left", "center", "right"}
                buttons(key).Chosen = key = doc.Alignment
            Next
            For i = 0 To styleKeys.Length - 1
                buttons(styleKeys(i)).Chosen = (CInt(doc.Style) And (1 << i)) <> 0
            Next
            buttons("guides").Chosen = guidesOn
            buttons("typeset").Chosen = doc.HasCustomLayout()
            buttons("fit").Visible = doc.Mode <> "scale"
            buttons("fit").Enabled = doc.Sample.Trim().Length > 0
            buttons("minus").Enabled = doc.Size > 1
            buttons("plus").Enabled = doc.Size < 512
            buttons("colour").Swatch = doc.Ink
            buttons("paper").Swatch = doc.Paper
            buttons("colour").Invalidate()
            buttons("paper").Invalidate()
            ResetFields()
            UpdateContrast()
            If sampleText.Text <> doc.Sample Then
                Dim caret = sampleText.SelectionStart
                sampleText.Text = doc.Sample
                sampleText.Select(Math.Min(caret, doc.Sample.Length), 0)
            End If
            counter.Text = doc.Sample.Length.ToString() & " / " & Specimen.MaxSampleLength.ToString()
            SyncFace()
            Dim compare = doc.Mode = "compare"
            against.Visible = compare
            referenceBox.Visible = compare
            buttons("swapFaces").Visible = compare
            referenceBox.SelectedIndex = referenceBox.FindStringExact(doc.Reference)
            against.Text = If(referenceBox.SelectedIndex < 0, "Missing font", "Compare with")
            tips.SetToolTip(against, doc.Reference)
            If Not available OrElse (compare AndAlso referenceBox.SelectedIndex < 0) Then
                Flash("Missing font. Windows will substitute a face.")
            End If
            If preview.Top <> Px(If(compare, 106, 61)) Then ArrangeWorkspace()
            preview.UpdateProof(doc, guidesOn)
        Finally
            updating = False
        End Try
    End Sub

    Private Sub ResetFields()
        fontSize.Text = doc.Size.ToString("R")
        inkCode.Text = Specimen.HexColor(doc.Ink)
        paperCode.Text = Specimen.HexColor(doc.Paper)
    End Sub

    Private Sub CommitField(sender As Object, e As EventArgs)
        If updating Then Return
        Dim nextDoc = doc.Copy()
        Dim field = DirectCast(sender, TextBox)
        If field Is fontSize Then
            Dim value As Single
            If Single.TryParse(field.Text, NumberStyles.AllowDecimalPoint, CultureInfo.CurrentCulture, value) AndAlso
                value >= 1 AndAlso value <= 512 Then
                nextDoc.Size = value
            Else
                Flash("Enter a size from 1 to 512 pt")
            End If
        Else
            Dim value As Color
            If Specimen.TryColor(field.Text, value) Then
                If field Is inkCode Then
                    nextDoc.Ink = value
                Else
                    nextDoc.Paper = value
                End If
            Else
                Flash("Enter a hex colour such as #16624A")
            End If
        End If
        Apply(nextDoc)
        ResetFields()
    End Sub

    Private Sub FieldKey(sender As Object, e As KeyEventArgs)
        If e.KeyCode <> Keys.Enter AndAlso e.KeyCode <> Keys.Escape Then Return
        If e.KeyCode = Keys.Escape Then ResetFields()
        preview.Focus()
        e.SuppressKeyPress = True
    End Sub

    Private Sub ChooseFont()
        Using currentFont = ProofCanvas.MakeFont(doc.Family, doc.Size, doc.Style)
            FontDialog1.Font = currentFont
            FontDialog1.ShowColor = True
            FontDialog1.Color = doc.Ink
            FontDialog1.MinSize = 1
            FontDialog1.MaxSize = 512
            If FontDialog1.ShowDialog(Me) <> DialogResult.OK Then Return
            Dim nextDoc = doc.Copy()
            nextDoc.Ink = FontDialog1.Color
            nextDoc.Family = FontDialog1.Font.Name
            nextDoc.Style = FontDialog1.Font.Style
            nextDoc.Size = Math.Min(512.0F, Math.Max(1.0F, FontDialog1.Font.SizeInPoints))
            Apply(nextDoc)
        End Using
    End Sub

    Private Sub ChooseColour(textColour As Boolean)
        ColorDialog1.Color = If(textColour, doc.Ink, doc.Paper)
        ColorDialog1.FullOpen = True
        If ColorDialog1.ShowDialog(Me) <> DialogResult.OK Then Return
        Dim nextDoc = doc.Copy()
        If textColour Then
            nextDoc.Ink = ColorDialog1.Color
        Else
            nextDoc.Paper = ColorDialog1.Color
        End If
        Apply(nextDoc)
    End Sub

    Private Sub RunCommand(key As String)
        If fontSize.Focused OrElse inkCode.Focused OrElse paperCode.Focused Then preview.Focus()
        Dim nextDoc = doc.Copy()
        Select Case key
            Case "file", "samples", "palettes", "formats"
                ShowMenu(key)
            Case "match"
                Dim skipped As Integer
                Dim codes = GlyphCheck.SampleCodes(doc.Sample, skipped)
                If codes Is Nothing OrElse codes.Count = 0 Then
                    Flash("Enter text to match fonts")
                    sampleText.Focus()
                    Return
                End If
                Using picker As New MatchDialog(Me, doc, installed, faces.Favorites)
                    If picker.ShowDialog(Me) = DialogResult.OK Then
                        If faces.FindStringExact(picker.Result.Family) < 0 Then
                            onlyStars = False
                            search.Clear()
                            FilterFonts()
                        End If
                        Apply(picker.Result)
                    End If
                End Using
            Case "atlas"
                BrowseGlyphs()
            Case "typeset"
                Using dialog As New TypesetDialog(Me, doc, guidesOn)
                    If dialog.ShowDialog(Me) = DialogResult.OK Then Apply(dialog.Result)
                End Using
            Case "contrast"
                Using dialog As New ContrastDialog(Me, doc)
                    If dialog.ShowDialog(Me) = DialogResult.OK Then Apply(dialog.Result)
                End Using
            Case "clear"
                search.Clear()
                search.Focus()
            Case "stars"
                onlyStars = Not onlyStars
                FilterFonts()
            Case "undo"
                Restore(undo, redo)
            Case "redo"
                Restore(redo, undo)
            Case "reset"
                Apply(New Specimen())
            Case "original"
                Apply(New Specimen With {.Family = "Microsoft YaHei", .Size = 36, .Ink = Color.Black,
                                         .Paper = SystemColors.Control, .Sample = "Test Font"})
            Case "single", "compare", "scale"
                nextDoc.Mode = key
                Apply(nextDoc)
            Case "guides"
                guidesOn = Not guidesOn
                RefreshDocument()
            Case "fit"
                If doc.Mode = "scale" OrElse doc.Sample.Trim().Length = 0 Then Return
                nextDoc.Size = preview.FitSize()
                Apply(nextDoc)
                If preview.VerticalScroll.Visible OrElse preview.HorizontalScroll.Visible Then Flash("Text exceeds the view even at 1 pt")
            Case "glyphs"
                ShowGlyphCheck()
            Case "swapFaces"
                nextDoc.Family = doc.Reference
                nextDoc.Reference = doc.Family
                Apply(nextDoc)
            Case "bold", "italic", "underline", "strike"
                nextDoc.Style = doc.Style Xor CType(1 << Array.IndexOf(styleKeys, key), FontStyle)
                Apply(nextDoc)
            Case "minus", "plus"
                nextDoc.Size = Math.Min(512.0F, Math.Max(1.0F, doc.Size + If(key = "plus", 1, -1)))
                Apply(nextDoc)
            Case "left", "center", "right"
                nextDoc.Alignment = key
                Apply(nextDoc)
            Case "swap"
                nextDoc.Paper = doc.Ink
                nextDoc.Ink = doc.Paper
                Apply(nextDoc)
            Case "font"
                ChooseFont()
            Case "colour", "paper"
                ChooseColour(key = "colour")
            Case "css"
                Try
                    Clipboard.SetText(doc.Css())
                    Flash("CSS copied")
                Catch ex As Runtime.InteropServices.ExternalException
                    Flash("Clipboard is busy. Try again.")
                End Try
            Case "export"
                ExportProof()
            Case "html"
                ExportHtml()
            Case "open"
                OpenDocument()
            Case "save", "saveAs"
                SaveDocument(key = "saveAs")
            Case "new"
                If CanReplace() Then SwitchDocument(New Specimen(), Nothing)
            Case "close"
                Close()
        End Select
    End Sub
End Class

Option Strict On
Imports System.ComponentModel

' Scan a snapshot, off the UI thread. The main specimen only changes on Use or Compare.
Friend Class MatchDialog
    Inherits ToolDialog

    Private ReadOnly sample As Specimen
    Private ReadOnly families As String()
    Private ReadOnly favourites As HashSet(Of String)
    Private ReadOnly worker As New BackgroundWorker With {.WorkerReportsProgress = True, .WorkerSupportsCancellation = True}
    Private ReadOnly results As New ListBox With {.Name = "matches", .AccessibleName = "Font matches",
        .BorderStyle = BorderStyle.None, .DrawMode = DrawMode.OwnerDrawFixed, .IntegralHeight = False}
    Private ReadOnly proof As New ProofCanvas()
    Private ReadOnly status, totals, displayName, score, stackTitle, feedback, emptyMessage As Label
    Private ReadOnly query As TextBox
    Private ReadOnly criteria As ComboBox
    Private ReadOnly gaps, stackNames As New TextBox()
    Private ReadOnly applyFont, compare, copyStack, saveReport As LabButton
    Private matches As List(Of FontMatch)
    Private primary As FontMatch
    Private stack As FontStack
    Private filtering As Boolean
    Private closingTool As Boolean

    Public Property Result As Specimen

    Public Sub New(owner As Form, current As Specimen, installed As IEnumerable(Of String), starred As HashSet(Of String))
        MyBase.New(owner, "Match fonts", 856, 550)
        sample = current.Copy()
        families = installed.ToArray()
        favourites = starred
        Caption(Me, "Match fonts", 18, 10, 203, 38, 17, True)
        totals = Caption(Me, "", 225, 12, 609, 34, 10, True)
        totals.TextAlign = ContentAlignment.MiddleRight
        totals.ForeColor = Accent
        status = Caption(Me, "Checking installed fonts…", 19, 49, 814, 25)
        query = SearchInput("query", "Search matching families", 20, 86, 170)
        criteria = Choices(Me, "filter", "Filter matches", 201, 91, 160,
                           "All fonts", "Full coverage", "Fill gaps", "Favourites")
        Dim listPanel = Card(20, 132, 343, 349)
        results.ItemHeight = Px(43)
        Put(listPanel, results, 3, 4, 336, 340)
        emptyMessage = Caption(listPanel, "Scanning fonts…", 15, 112, 313, 106)
        emptyMessage.TextAlign = ContentAlignment.MiddleCenter
        emptyMessage.BringToFront()
        AddHandler results.DrawItem, AddressOf DrawResult
        AddHandler results.SelectedIndexChanged, Sub() ShowSelection()
        AddHandler results.DoubleClick, Sub() Choose(False)
        AddHandler query.TextChanged, Sub() FilterList()
        AddHandler query.KeyDown, AddressOf QueryKey
        AddHandler criteria.SelectedIndexChanged, Sub() FilterList()

        Dim detail = Card(378, 86, 458, 395)
        displayName = Caption(detail, "", 16, 8, 306, 35, 13, True)
        score = Caption(detail, "", 323, 9, 118, 34, 10, True)
        score.TextAlign = ContentAlignment.MiddleRight
        score.ForeColor = Accent
        Put(detail, proof, 2, 50, 454, 110)
        gaps.Name = "gaps"
        ConfigureDetails(detail, gaps, "Missing code points", 170, 54)
        stackTitle = Caption(detail, "", 16, 227, 427, 30, 10.5F, True)
        ConfigureDetails(detail, stackNames, "Suggested CSS stack and additional characters per font", 265, 68)
        copyStack = ToolButton(detail, "copyStack", "Copy stack CSS", 15, 343, 161, Sub() CopyStackCss(), "outline", "code")
        feedback = Caption(detail, "", 187, 341, 255, 41, 9.5F)
        Dismiss(20, 496, "Close")
        saveReport = ToolButton(Me, "report", "Save HTML report", 120, 496, 161, Sub() WriteReport())
        saveReport.AccessibleDescription = "Includes this sample and the names of all scanned fonts."
        compare = ToolButton(Me, "pair", "Compare", 564, 496, 128, Sub() Choose(True), "outline", "compare")
        applyFont = ToolButton(Me, "use", "Use font", 704, 496, 132, Sub() Choose(False), "primary")
        ShowSelection()
        AddHandler worker.DoWork, AddressOf ScanFonts
        AddHandler worker.RunWorkerCompleted, AddressOf ScanFinished
        AddHandler worker.ProgressChanged, AddressOf Progress
    End Sub

    Private Sub ConfigureDetails(host As Control, field As TextBox, label As String, y As Integer, h As Integer)
        field.ReadOnly = True
        field.Multiline = True
        field.AccessibleName = label
        field.BackColor = Color.White
        field.ForeColor = Muted
        field.BorderStyle = BorderStyle.None
        field.ScrollBars = ScrollBars.Vertical
        field.Font = UiFont(10)
        Put(host, field, 18, y, 427, h)
    End Sub

    Protected Overrides Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        query.Focus()
        worker.RunWorkerAsync()
    End Sub

    Private Sub ScanFonts(sender As Object, e As DoWorkEventArgs)
        Try
            e.Result = FontMatcher.Scan(sample, families, AddressOf ContinueScanning)
        Catch ex As OperationCanceledException
            e.Cancel = True
        End Try
    End Sub

    Private Function ContinueScanning(count As Integer) As Boolean
        If worker.CancellationPending Then Return False
        If count Mod 12 = 0 Then worker.ReportProgress(CInt(count * 100 / families.Length))
        Return True
    End Function

    Private Sub Progress(sender As Object, e As ProgressChangedEventArgs)
        If Not closingTool Then totals.Text = e.ProgressPercentage.ToString() & "%"
    End Sub

    Private Sub ScanFinished(sender As Object, e As RunWorkerCompletedEventArgs)
        Try
            If e.Cancelled OrElse closingTool Then Return
            If e.Error IsNot Nothing Then
                status.Text = "Could not finish checking the installed fonts."
                emptyMessage.Text = e.Error.Message
                totals.Text = ""
                Return
            End If
            matches = DirectCast(e.Result, List(Of FontMatch))
            primary = matches.Find(Function(item) item.Family.Equals(sample.Family, StringComparison.OrdinalIgnoreCase) AndAlso item.Check.Available)
            Dim checked = matches.Where(Function(item) item.Check.Available).ToList()
            Dim full = checked.Where(Function(item) item.Gaps.Count = 0 AndAlso item.Check.Total > 0).Count()
            totals.Text = String.Format("{0} fonts checked   ·   {1} complete   ·   {2} unavailable", checked.Count, full, matches.Count - checked.Count)
            status.Text = "Ranked by distinct characters mapped in each physical face. The preview may use Windows fallback."
            FilterList()
        Finally
            worker.Dispose()
        End Try
    End Sub

    Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
        closingTool = True
        If worker.IsBusy Then worker.CancelAsync()
        MyBase.OnFormClosing(e)
    End Sub

    Private Sub QueryKey(sender As Object, e As KeyEventArgs)
        If e.KeyCode = Keys.Down OrElse e.KeyCode = Keys.Enter Then
            If results.Items.Count > 0 Then results.Focus()
            e.SuppressKeyPress = True
        End If
    End Sub

    Private Sub FilterList()
        If matches Is Nothing Then Return
        Dim previous = If(TryCast(results.SelectedItem, FontMatch), primary)
        Dim filterText = query.Text.Trim()
        Dim found = matches.Where(Function(item) item.Family.IndexOf(filterText, StringComparison.CurrentCultureIgnoreCase) >= 0)
        Dim message = "No matching families."
        Select Case criteria.SelectedIndex
            Case 1
                found = found.Where(Function(item) item.Check.Available AndAlso item.Gaps.Count = 0 AndAlso item.Mapped > 0)
                message = "No single match. Choose All fonts to try a fallback stack."
            Case 2
                If primary Is Nothing OrElse primary.Gaps.Count = 0 Then
                    found = Enumerable.Empty(Of FontMatch)()
                    message = If(primary Is Nothing, "The current face is unavailable.", "Your current font has no gaps to fill.")
                Else
                    found = found.Where(Function(item) item.AddsTo(primary.Gaps) > 0).
                        OrderByDescending(Function(item) item.AddsTo(primary.Gaps))
                    message = "No matches cover the missing characters."
                End If
            Case 3
                found = found.Where(Function(item) favourites.Contains(item.Family))
                message = "No matching favourites. Star fonts in the library first."
        End Select
        filtering = True
        results.BeginUpdate()
        Try
            results.Items.Clear()
            results.Items.AddRange(found.Cast(Of Object)().ToArray())
            emptyMessage.Text = message
            emptyMessage.Visible = results.Items.Count = 0
            If results.Items.Count > 0 Then
                Dim index = If(previous Is Nothing, -1, results.Items.IndexOf(previous))
                results.SelectedIndex = Math.Max(0, index)
                results.TopIndex = Math.Max(0, index - 2)
            End If
        Finally
            results.EndUpdate()
            filtering = False
        End Try
        ShowSelection()
    End Sub

    Private Sub DrawResult(sender As Object, e As DrawItemEventArgs)
        If e.Index < 0 OrElse e.Index >= results.Items.Count Then Return
        Dim item = DirectCast(results.Items(e.Index), FontMatch)
        Dim selected = (e.State And DrawItemState.Selected) <> 0
        Dim tint = If(selected, Accent, Ink)
        Dim row = Rectangle.Inflate(e.Bounds, -Px(5), -Px(1))
        e.Graphics.FillRectangle(Brushes.White, e.Bounds)
        If selected Then RoundBox(e.Graphics, row, Px(6), Mint, Color.Empty)
        Dim box As New Rectangle(row.Left + Px(10), row.Top + Px(3), row.Width - Px(110), Px(23))
        Dim flags = TextFormatFlags.SingleLine Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPrefix Or TextFormatFlags.EndEllipsis
        TextRenderer.DrawText(e.Graphics, item.Family, results.Font, box, tint, flags)
        box.X = row.Right - Px(100)
        box.Width = Px(90)
        Dim value As String = "Unavailable"
        If item.Check.Available Then
            value = item.Mapped & " / " & item.Check.Total
            If criteria.SelectedIndex = 2 AndAlso primary IsNot Nothing Then value = "+" & item.AddsTo(primary.Gaps) & " new"
        End If
        TextRenderer.DrawText(e.Graphics, value, results.Font, box, Muted, flags Or TextFormatFlags.Right)
        Dim track As New Rectangle(row.X + Px(12), row.Bottom - Px(10), row.Width - Px(24), Px(3))
        Using bg As New SolidBrush(Edge)
            e.Graphics.FillRectangle(bg, track)
        End Using
        If item.Check.Total > 0 Then
            track.Width = CInt(track.Width * item.Mapped / item.Check.Total)
            Using bar As New SolidBrush(If(item.Gaps.Count = 0, Accent, Color.FromArgb(93, 151, 126)))
                e.Graphics.FillRectangle(bar, track)
            End Using
        End If
        If (e.State And DrawItemState.Focus) <> 0 Then e.DrawFocusRectangle()
    End Sub

    Private Sub ShowSelection()
        If filtering Then Return
        Dim item = TryCast(results.SelectedItem, FontMatch)
        Dim valid = item IsNot Nothing AndAlso item.Check.Available
        applyFont.Enabled = valid
        compare.Enabled = valid AndAlso Not item.Family.Equals(sample.Family, StringComparison.OrdinalIgnoreCase)
        copyStack.Enabled = valid
        saveReport.Enabled = valid
        proof.Visible = valid
        feedback.Text = ""
        score.Text = ""
        gaps.Clear()
        stackNames.Clear()
        stackTitle.Text = ""
        stack = Nothing
        displayName.Text = If(item Is Nothing, "", item.Family)
        If Not valid Then
            If item IsNot Nothing Then gaps.Text = item.Check.Details
            Return
        End If
        displayName.Text = item.Check.Face
        score.Text = item.Mapped & " / " & item.Check.Total & " mapped"
        Dim example = sample.Copy()
        example.Family = item.Family
        example.Mode = "single"
        example.Size = Math.Min(21.0F, sample.Size)
        proof.UpdateProof(example, False)
        gaps.Text = FormatGaps(item.Check.Missing)
        stack = New FontStack(item, matches)
        stackTitle.Text = "Suggested CSS stack   ·   " & If(stack.Missing.Count = 0, "Complete", stack.Missing.Count & " still missing")
        Dim lines As New List(Of String)()
        For i = 0 To stack.Families.Count - 1
            Dim family = stack.Families(i)
            Dim line = (i + 1).ToString() & ".   " & family & "     +" & stack.Contributions(i)
            If i > 0 Then
                Dim added = stack.FallbackCodes(family)
                line &= "    " & String.Join(" ", added.Take(6).Select(Function(code) Char.ConvertFromUtf32(code)).ToArray())
                If added.Count > 6 Then line &= "…"
            End If
            lines.Add(line)
        Next
        stackNames.Text = String.Join(vbCrLf, lines.ToArray())
        feedback.Text = "Each + counts newly covered characters."
    End Sub

    Private Shared Function FormatGaps(codes As List(Of Integer)) As String
        If codes.Count = 0 Then Return "All checked characters are mapped."
        ' Windows edit controls can wrap between U and +. Break between complete labels.
        Dim perRow = If(codes.Any(Function(code) code > &HFFFFI), 3, 4)
        Dim content As New System.Text.StringBuilder("Missing " & codes.Count & "  ·  ")
        For i = 0 To codes.Count - 1
            If i > 0 Then content.Append(If(i Mod perRow = 0, vbCrLf, "   "))
            content.Append(Char.ConvertFromUtf32(codes(i))).Append(" U+").Append(codes(i).ToString("X4"))
        Next
        Return content.ToString()
    End Function

    Private Sub CopyStackCss()
        If stack IsNot Nothing Then CopyText(sample.CssForFamilies(stack.Families), feedback, "CSS copied for the suggested stack.")
    End Sub

    Private Sub WriteReport()
        If stack Is Nothing Then Return
        Using picker As New SaveFileDialog With {.Filter = "HTML report (*.html)|*.html", .DefaultExt = "html",
            .FileName = "Font matches", .Title = "Save sample and coverage for all installed fonts"}
            If picker.ShowDialog(Me) <> DialogResult.OK Then Return
            Try
                WebProof.Save(picker.FileName, WebProof.MatchReport(sample, matches, stack))
                feedback.Text = "HTML report saved."
            Catch ex As Exception
                MessageBox.Show(Me, ex.Message, "Could not save the report", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Using
    End Sub

    Private Sub Choose(asReference As Boolean)
        Dim item = TryCast(results.SelectedItem, FontMatch)
        If item Is Nothing OrElse Not item.Check.Available Then Return
        Result = sample.Copy()
        If asReference Then
            Result.Mode = "compare"
            Result.Reference = item.Family
        Else
            Result.Family = item.Family
        End If
        DialogResult = DialogResult.OK
    End Sub
End Class

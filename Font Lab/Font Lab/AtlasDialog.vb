Option Strict On
Imports System.Globalization

Friend Class AtlasDialog
    Inherits ToolDialog

    Private ReadOnly first As GlyphAtlas
    Private ReadOnly second As GlyphAtlas
    Private ReadOnly sampleCodes As List(Of Integer)
    Private ReadOnly grid As GlyphGrid
    Private ReadOnly diagram As GlyphDiagram
    Private ReadOnly query As TextBox
    Private ReadOnly view As ComboBox
    Private ReadOnly backPage, nextPage, copy, insert As LabButton
    Private ReadOnly range, feedback, codeLabel, category, primaryMetric, referenceMetric As Label
    Private ReadOnly overlay As New CheckBox With {.Name = "overlay", .Text = "Overlay", .ForeColor = GlyphGrid.Secondary}
    Private ReadOnly room As Integer
    Private selected As Integer = -1

    Public ReadOnly Property Character As String
        Get
            Return If(GlyphAtlas.CanInsert(selected), Char.ConvertFromUtf32(selected), "")
        End Get
    End Property

    Public Sub New(owner As Form, current As Specimen, spaceRemaining As Integer)
        MyBase.New(owner, "Glyph map", 874, 554)
        room = spaceRemaining
        first = New GlyphAtlas(current.Family, current.Style)
        If current.Mode = "compare" Then second = New GlyphAtlas(current.Reference, current.Style)
        Dim ignored As Integer
        sampleCodes = If(GlyphCheck.SampleCodes(current.Sample, ignored), New List(Of Integer)())
        Caption(Me, "Glyph map", 18, 9, 145, 39, 17, True)
        Dim heading = Caption(Me, If(first.Available, first.FaceName, first.Family & " unavailable"), 176, 10, 675, 38, 11, True)
        heading.TextAlign = ContentAlignment.MiddleRight
        heading.ForeColor = Accent
        Caption(Me, "Jump to a character or a code such as U+0041. Use the arrow keys to browse.", 19, 48, 834, 25)
        query = SearchInput("lookup", "Character or hexadecimal code", 20, 83, 201)
        ToolButton(Me, "go", "Go", 228, 83, 60, Sub() Jump())
        AddHandler query.KeyDown, AddressOf QueryKey
        view = Choices(Me, "scope", "Characters to show", 305, 88, 182, "All mapped", "Sample characters")
        If second IsNot Nothing AndAlso first.Available AndAlso second.Available Then
            view.Items.Add("Only in primary")
            view.Items.Add("Only in reference")
        End If
        Dim holder = Card(20, 130, 472, 307)
        grid = New GlyphGrid(first, second)
        Put(holder, grid, 5, 5, 462, 297)
        AddHandler grid.Picked, AddressOf SelectCharacter
        AddHandler grid.MouseDoubleClick, AddressOf InsertDoubleClick
        backPage = ToolButton(Me, "previous", "Previous", 20, 448, 93, Sub() grid.ChangePage(-1))
        nextPage = ToolButton(Me, "next", "Next", 407, 448, 85, Sub() grid.ChangePage(1))
        range = Caption(Me, "", 120, 449, 280, 32)
        range.TextAlign = ContentAlignment.MiddleCenter

        Dim cardView = Card(507, 83, 347, 401)
        codeLabel = Caption(cardView, "", 15, 7, 207, 38, 14, True)
        category = Caption(cardView, "", 16, 43, 313, 24, 9.5F)
        overlay.Visible = second IsNot Nothing AndAlso second.Available
        overlay.Checked = second IsNot Nothing AndAlso second.Available
        Put(cardView, overlay, 242, 11, 95, 31)
        diagram = New GlyphDiagram(first, second)
        Put(cardView, diagram, 1, 75, 345, 197)
        AddHandler overlay.CheckedChanged, Sub() diagram.ShowGlyph(selected, overlay.Checked)
        primaryMetric = Caption(cardView, "", 15, 279, 316, 49, 9.5F, True)
        primaryMetric.ForeColor = Accent
        referenceMetric = Caption(cardView, "", 15, 335, 316, 53, 9.5F, True)
        referenceMetric.ForeColor = GlyphGrid.Secondary
        feedback = Caption(Me, "", 19, 493, 445, 53, 9.5F)
        Dismiss(475, 502, "Close")
        copy = ToolButton(Me, "copy", "Copy", 574, 502, 97, Sub() CopyText(Character, feedback, "Character copied."))
        insert = ToolButton(Me, "insert", "Insert in sample", 682, 502, 172, Nothing, "primary", "plus")
        insert.DialogResult = DialogResult.OK
        AcceptButton = insert
        AddHandler view.SelectedIndexChanged, Sub() RefreshGrid()
        If sampleCodes.Count > 0 Then selected = sampleCodes(0)
        If Not first.Available AndAlso sampleCodes.Count > 0 Then view.SelectedIndex = 1
        RefreshGrid()
        ActiveControl = grid
    End Sub

    Private Sub RefreshGrid()
        Dim codes As IEnumerable(Of Integer) = first.Codes
        Select Case view.SelectedIndex
            Case 1
                codes = sampleCodes
            Case 2
                codes = first.Codes.Except(second.Codes)
            Case 3
                codes = second.Codes.Except(first.Codes)
        End Select
        grid.ShowCodes(codes, selected)
    End Sub

    Private Sub InsertDoubleClick(sender As Object, e As MouseEventArgs)
        If insert.Enabled AndAlso e.Button = MouseButtons.Left AndAlso grid.IsCell(e.Location) Then insert.PerformClick()
    End Sub

    Private Sub QueryKey(sender As Object, e As KeyEventArgs)
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            Jump()
        End If
    End Sub

    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        If keyData = (Keys.Control Or Keys.F) Then
            query.Focus()
            query.SelectAll()
            Return True
        End If
        If keyData = Keys.Enter AndAlso query.Focused Then
            Jump()
            Return True
        End If
        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function

    Private Sub Jump()
        Dim code As Integer
        If Not GlyphAtlas.TryCode(query.Text, code) Then
            feedback.Text = "Enter a single character or a valid hexadecimal code."
            query.SelectAll()
            Return
        End If
        If Not grid.JumpTo(code) Then
            If first.Contains(code) Then
                view.SelectedIndex = 0
            ElseIf sampleCodes.Contains(code) Then
                view.SelectedIndex = 1
            ElseIf view.Items.Count > 3 AndAlso second.Contains(code) Then
                view.SelectedIndex = 3
            End If
            If Not grid.JumpTo(code) Then
                feedback.Text = "U+" & code.ToString("X4") & " is absent from these fonts and the sample."
                query.SelectAll()
                Return
            End If
        End If
        grid.Focus()
    End Sub

    Private Sub SelectCharacter(code As Integer)
        selected = code
        range.Text = If(grid.Count = 0, "No characters", String.Format("{0:N0}–{1:N0} of {2:N0}", grid.PageStart + 1, grid.PageEnd, grid.Count))
        backPage.Enabled = grid.PageStart > 0
        nextPage.Enabled = grid.PageEnd < grid.Count
        codeLabel.Text = If(code < 0, "No selection", "U+" & code.ToString("X4"))
        Dim kind = If(code < 0, "", CharUnicodeInfo.GetUnicodeCategory(Char.ConvertFromUtf32(code), 0).ToString())
        category.Text = System.Text.RegularExpressions.Regex.Replace(kind, "(?<!^)[A-Z]", " $0")
        diagram.ShowGlyph(code, overlay.Checked)
        primaryMetric.Text = Metric(first, code)
        If second IsNot Nothing Then
            referenceMetric.Text = Metric(second, code)
        Else
            referenceMetric.ForeColor = Muted
            referenceMetric.Text = "Open Compare to overlay two fonts at the same em size and baseline."
        End If
        copy.Enabled = GlyphAtlas.CanInsert(code)
        insert.Enabled = copy.Enabled AndAlso Character.Length <= room
        feedback.Text = "Solid lines mark the origin and baseline. Dashes mark the advance width."
        If copy.Enabled AndAlso Not insert.Enabled Then feedback.Text = "The sample is full. Select or remove text to make room."
        If Not first.Available Then feedback.Text = "The primary physical face is unavailable."
    End Sub

    Private Shared Function Metric(atlas As GlyphAtlas, code As Integer) As String
        If Not atlas.Available Then Return atlas.Family & " · unavailable"
        If code < 0 Then Return ""
        Dim id As UShort
        Dim advance As Single
        Dim info As String = "No mapping"
        If atlas.Measure(code, id, advance) Then info = String.Format("Glyph {0}    ·    Advance {1:0.###} em", id, advance)
        Return atlas.FaceName & vbCrLf & info
    End Function
End Class

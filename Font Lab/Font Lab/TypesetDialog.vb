Option Strict On

Friend Class TypesetDialog
    Inherits ToolDialog

    Private ReadOnly draft As Specimen
    Private ReadOnly heightBox, widthBox, baseBox As New NumericUpDown()
    Private ReadOnly natural As New CheckBox With {.Text = "Auto", .Name = "natural"}
    Private ReadOnly wide As New CheckBox With {.Text = "Full", .Name = "fullWidth"}
    Private ReadOnly preset, mode As ComboBox
    Private ReadOnly scaleInput As New TextBox With {.Name = "steps", .AccessibleName = "Point sizes", .MaxLength = 128}
    Private ReadOnly proof As New ProofCanvas()
    Private ReadOnly apply As LabButton
    Private ReadOnly status As Label
    Private ReadOnly ratios As Double() = {1.2, 1.25, 4.0 / 3, (1 + Math.Sqrt(5)) / 2}
    Private changing As Boolean
    Private ReadOnly showGuides As Boolean

    Public ReadOnly Property Result As Specimen
        Get
            Return draft
        End Get
    End Property

    Public Sub New(owner As Form, current As Specimen, guides As Boolean)
        MyBase.New(owner, "Typesetting", 852, 540)
        draft = current.Copy()
        showGuides = guides
        Caption(Me, "Typesetting", 18, 10, 218, 42, 17, True)
        Caption(Me, "Preview", 324, 17, 151, 30, 11, True)
        mode = Choices(Me, "view", "Proof view", 650, 20, 180, "Specimen", "Compare", "Type scale")
        mode.SelectedIndex = Array.IndexOf({"single", "compare", "scale"}, current.Mode)
        Dim options = Card(20, 65, 282, 401)
        Caption(options, "Line height", 14, 10, 142, 29, 10.5F, True)
        Put(options, natural, 193, 11, 78, 28)
        SetupNumber(options, heightBox, "leading", "Line height, percent of type size", 17, 45, 75, 300, 5)
        Caption(options, "% of type size", 120, 44, 147, 28)
        Caption(options, "Column width", 14, 87, 162, 29, 10.5F, True)
        Put(options, wide, 193, 88, 78, 28)
        SetupNumber(options, widthBox, "measure", "Column width in em", 17, 122, 4, 120, 1)
        Caption(options, "em maximum", 120, 121, 147, 28)
        Caption(options, "Type scale", 14, 166, 241, 30, 10.5F, True)
        preset = Choices(options, "preset", "Scale preset", 16, 202, 247, "Default", "Minor third  ×  1.20",
                         "Major third  ×  1.25", "Perfect fourth  ×  1.33", "Golden ratio  ×  1.62", "Custom")
        SetupNumber(options, baseBox, "baseSize", "Base size in points", 17, 239, 6, 40, 1)
        Caption(options, "pt base size", 120, 238, 147, 28)
        Put(options, scaleInput, 17, 282, 246, 28)
        Caption(options, "Enter 2–8 sizes in whole points. The current size also appears in Type scale.", 14, 313, 253, 75, 9.5F)

        Dim pane = Card(322, 65, 510, 401)
        Put(pane, proof, 2, 2, 506, 397)
        ToolButton(Me, "defaults", "Reset layout", 20, 485, 132, Sub() SetLayout(New Specimen()), "outline", "reset")
        status = Caption(Me, "", 167, 476, 430, 54, 9.5F)
        Dismiss(615, 485)
        apply = ToolButton(Me, "apply", "Apply", 714, 485, 118, Nothing, "primary")
        apply.DialogResult = DialogResult.OK
        AcceptButton = apply
        AddHandler heightBox.ValueChanged, Sub() RefreshPreview()
        AddHandler widthBox.ValueChanged, Sub() RefreshPreview()
        AddHandler natural.CheckedChanged, Sub() RefreshPreview()
        AddHandler wide.CheckedChanged, Sub() RefreshPreview()
        AddHandler mode.SelectedIndexChanged, Sub() RefreshPreview()
        AddHandler preset.SelectedIndexChanged, Sub() GenerateScale()
        AddHandler baseBox.ValueChanged, Sub() GenerateScale()
        AddHandler scaleInput.TextChanged, Sub() EditScale()
        SetLayout(current)
    End Sub

    Private Sub SetupNumber(host As Control, item As NumericUpDown, key As String, description As String,
                            x As Integer, y As Integer, low As Integer, high As Integer, interval As Integer)
        item.Name = key
        item.AccessibleName = description
        item.Minimum = low
        item.Maximum = high
        item.Increment = interval
        item.TextAlign = HorizontalAlignment.Center
        Put(host, item, x, y, 92, 28)
    End Sub

    Private Sub SetLayout(value As Specimen)
        changing = True
        natural.Checked = value.LineHeight = 0
        heightBox.Value = If(natural.Checked, 140, value.LineHeight)
        wide.Checked = value.ColumnWidth = 0
        widthBox.Value = If(wide.Checked, 32, value.ColumnWidth)
        baseBox.Value = 12
        preset.SelectedIndex = If(value.ScaleSteps = Specimen.DefaultScale, 0, 5)
        scaleInput.Text = value.ScaleSteps
        changing = False
        RefreshPreview()
    End Sub

    Private Sub GenerateScale()
        If changing Then Return
        changing = True
        Select Case preset.SelectedIndex
            Case 0
                scaleInput.Text = Specimen.DefaultScale
            Case 1 To 4
                scaleInput.Text = Specimen.ModularScale(CInt(baseBox.Value), ratios(preset.SelectedIndex - 1))
        End Select
        mode.SelectedIndex = 2
        changing = False
        RefreshPreview()
    End Sub

    Private Sub EditScale()
        If changing Then Return
        changing = True
        preset.SelectedIndex = 5
        mode.SelectedIndex = 2
        changing = False
        RefreshPreview()
    End Sub

    Private Sub RefreshPreview()
        If changing Then Return
        heightBox.Enabled = Not natural.Checked
        widthBox.Enabled = Not wide.Checked
        baseBox.Enabled = preset.SelectedIndex >= 1 AndAlso preset.SelectedIndex <= 4
        Dim canonical As String = Nothing
        apply.Enabled = Specimen.TryScale(scaleInput.Text, canonical)
        status.ForeColor = If(apply.Enabled, Muted, Color.FromArgb(161, 68, 19))
        If Not apply.Enabled Then
            status.Text = "Use 2–8 distinct sizes from 1 to 512, separated by spaces or commas."
            Return
        End If
        draft.Mode = {"single", "compare", "scale"}(mode.SelectedIndex)
        draft.LineHeight = If(natural.Checked, 0, CInt(heightBox.Value))
        draft.ColumnWidth = If(wide.Checked, 0, CInt(widthBox.Value))
        draft.ScaleSteps = canonical
        status.Text = If(draft.Mode = "scale", "Scale preview includes the current " & draft.Size & " pt size.",
                         "The main proof reflows to the width of the workspace.")
        proof.UpdateProof(draft, showGuides)
    End Sub
End Class

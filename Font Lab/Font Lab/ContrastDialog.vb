Option Strict On

' Search the two sRGB paths toward black and white. Evaluate the actual
' rounded 8-bit colours, never a rounded display value of the ratio.
Public NotInheritable Class ContrastTool
    Private Sub New()
    End Sub

    Private Shared Function Shade(value As Color, toward As Color, stepIndex As Integer) As Color
        Dim amount = stepIndex / 255.0
        Return Color.FromArgb(CInt(value.R + (CInt(toward.R) - value.R) * amount),
            CInt(value.G + (CInt(toward.G) - value.G) * amount), CInt(value.B + (CInt(toward.B) - value.B) * amount))
    End Function

    Public Shared Function Suggest(source As Specimen, target As Double, change As String,
                                   Optional soften As Boolean = False) As Specimen
        If Not (target >= 1 AndAlso target <= 21) Then Throw New ArgumentOutOfRangeException("target")
        If change <> "ink" AndAlso change <> "paper" AndAlso change <> "both" Then Throw New ArgumentException("Unknown colour choice.")
        Dim candidate = source.Copy()
        If candidate.Contrast() >= target Then
            If Not soften Then Return candidate
            ' Bring the colours toward one another without crossing the target.
            Dim best = candidate.Copy()
            Dim ratio = best.Contrast()
            For t = 1 To If(change = "both", 127, 255)
                If change <> "paper" Then candidate.Ink = Shade(source.Ink, source.Paper, t)
                If change <> "ink" Then candidate.Paper = Shade(source.Paper, source.Ink, t)
                Dim actual = candidate.Contrast()
                If actual >= target AndAlso actual < ratio Then
                    ratio = actual
                    best = candidate.Copy()
                End If
            Next
            Return best
        End If
        For stepIndex = 1 To 255
            For Each darken In {True, False}
                If change <> "paper" Then candidate.Ink = Shade(source.Ink, If(darken, Color.Black, Color.White), stepIndex)
                If change <> "ink" Then candidate.Paper = Shade(source.Paper, If(darken, Color.White, Color.Black), stepIndex)
                If candidate.Contrast() >= target Then Return candidate
            Next
        Next
        Return Nothing
    End Function
End Class

Friend Class ContrastDialog
    Inherits ToolDialog
    Private ReadOnly original As Specimen
    Private ReadOnly target As ComboBox
    Private ReadOnly soften As New CheckBox With {.Text = "Soften to target", .Name = "soften"}
    Private ReadOnly choicesByKey As New Dictionary(Of String, Specimen)()
    Private ReadOnly cards As New List(Of Label)()
    Private ReadOnly captions As New List(Of Label)()
    Private ReadOnly actions As New List(Of LabButton)()
    Private ReadOnly roles As String() = {"ink", "paper", "both"}
    Private ReadOnly note As Label

    Public Property Result As Specimen

    Public Sub New(owner As Form, current As Specimen)
        MyBase.New(owner, "Contrast", 762, 415)
        original = current
        Caption(Me, "Contrast", 18, 10, 166, 40, 17, True)
        Put(Me, soften, 380, 16, 160, 32)
        Caption(Me, "Target", 546, 16, 63, 32, 10, True)
        target = Choices(Me, "target", "Minimum contrast ratio", 611, 18, 130, "3 : 1", "4.5 : 1", "7 : 1")
        target.SelectedIndex = 1
        Dim strip = Card(20, 66, 722, 64)
        strip.BackColor = original.Paper
        Dim before = Caption(strip, "Aa", 15, 3, 86, 58, 26, True)
        before.ForeColor = original.Ink
        Dim summary = Caption(strip, "Current    " & original.Contrast().ToString("0.00") & ":1       " &
                             Specimen.HexColor(original.Ink) & "    on    " & Specimen.HexColor(original.Paper), 112, 1, 608, 62, 12, True)
        summary.BackColor = Color.White
        summary.Padding = New Padding(Px(16), 0, 0, 0)
        Dim labels = {"Adjust ink", "Adjust paper", "Adjust both"}
        For i = 0 To roles.Length - 1
            Dim key = roles(i)
            Dim pane = Card(20 + 245 * i, 148, 232, 191)
            Dim swatch = Caption(pane, "Aa", 2, 2, 228, 88, 32, True)
            swatch.TextAlign = ContentAlignment.MiddleCenter
            swatch.Font = ProofCanvas.MakeFont(original.Family, 32, original.Style)
            cards.Add(swatch)
            Dim description = Caption(pane, "", 7, 94, 218, 44, 9.5F, True)
            description.TextAlign = ContentAlignment.MiddleCenter
            captions.Add(description)
            actions.Add(ToolButton(pane, key, labels(i), 14, 143, 204, Sub() AcceptChoice(key), "primary"))
        Next
        note = Caption(Me, "", 19, 344, 595, 61, 9.5F)
        Dismiss(654, 359, "Close")
        AddHandler target.SelectedIndexChanged, Sub() UpdateChoices()
        AddHandler soften.CheckedChanged, Sub() UpdateChoices()
        UpdateChoices()
    End Sub

    Private Sub UpdateChoices()
        Dim ratios = {3.0, 4.5, 7.0}
        Dim minimum = ratios(target.SelectedIndex)
        Dim passes = original.Contrast() >= minimum
        soften.Enabled = passes
        If passes Then
            note.Text = If(soften.Checked, "These softer colours still meet the selected ratio.",
                "The current pair meets this target. Select Soften to target to reduce the contrast.")
        Else
            note.Text = "Suggestions shift the ink, paper or both towards black or white. Each ratio uses the actual colour values."
        End If
        For i = 0 To roles.Length - 1
            Dim suggestion = ContrastTool.Suggest(original, minimum, roles(i), soften.Checked)
            choicesByKey(roles(i)) = suggestion
            actions(i).Enabled = suggestion IsNot Nothing AndAlso Not original.SameAs(suggestion)
            Dim display = If(suggestion, original)
            cards(i).ForeColor = display.Ink
            cards(i).BackColor = display.Paper
            captions(i).Text = If(suggestion Is Nothing, "Unreachable with this colour fixed",
                display.Contrast().ToString("0.00") & ":1" & vbCrLf & Specimen.HexColor(display.Ink) & "   /   " & Specimen.HexColor(display.Paper))
        Next
    End Sub

    Private Sub AcceptChoice(key As String)
        Result = choicesByKey(key)
        DialogResult = DialogResult.OK
    End Sub
End Class

Option Strict On

Partial Public Class Form1
    ' Keep this on demand. Checking a character map is independent of Windows'
    ' shaping and fallback during actual drawing.
    Private Sub ShowGlyphCheck()
        Dim families As New List(Of String) From {doc.Family}
        If doc.Mode = "compare" Then families.Add(doc.Reference)
        Dim missing As New List(Of Integer)()
        Dim widthUnits = If(families.Count = 2, 784, 460)
        Using report As New Form With {.Text = "Check glyphs", .Icon = Icon, .Font = Font, .BackColor = Workspace,
                                      .StartPosition = FormStartPosition.CenterParent, .MinimizeBox = False,
                                      .MaximizeBox = False, .ShowInTaskbar = False, .FormBorderStyle = FormBorderStyle.FixedDialog,
                                      .AutoScaleMode = AutoScaleMode.None, .ClientSize = New Size(Px(widthUnits), Px(480))}
            Dim heading = Caption(report, "Glyph coverage", 16, True)
            Place(heading, 18, 12, widthUnits - 36, 38)
            Dim help = Caption(report, "Checks distinct Unicode characters in this sample. Windows may use fallback fonts in the preview.", 10)
            help.ForeColor = Muted
            Place(help, 19, 49, widthUnits - 38, 46)
            Dim column = (widthUnits - 24) \ families.Count
            For i = 0 To families.Count - 1
                Dim info = GlyphCheck.Inspect(families(i), doc.Style, doc.Sample)
                Dim panel As New Surface()
                report.Controls.Add(panel)
                Place(panel, 18 + i * column, 106, column - 12, 299)
                Dim title = Caption(panel, If(info.Available, info.Face, families(i)), 11, True)
                Place(title, 14, 9, column - 42, 28)
                Dim summary = Caption(panel, "Unavailable", 10, True)
                summary.ForeColor = Accent
                Place(summary, 14, 38, column - 42, 28)
                Dim detail As New TextBox With {.ReadOnly = True, .Multiline = True, .BorderStyle = BorderStyle.None,
                    .BackColor = Color.White, .ForeColor = Ink, .ScrollBars = ScrollBars.Vertical,
                    .AccessibleName = "Missing characters in " & families(i), .Text = info.Details}
                panel.Controls.Add(detail)
                Place(detail, 17, 78, column - 45, 202)
                If info.Available Then
                    summary.Text = String.Format("{0} of {1} mapped  ·  {2} skipped", info.Total - info.Missing.Count, info.Total, info.Skipped)
                    If info.Total = 0 Then
                        detail.Text = "Enter sample text to check a font."
                    ElseIf info.Missing.Count = 0 Then
                        detail.Text = "All checked characters have a mapping."
                    Else
                        detail.Text = "Missing characters" & vbCrLf & vbCrLf & info.Details
                    End If
                    For Each code In info.Missing
                        If Not missing.Contains(code) Then missing.Add(code)
                    Next
                End If
            Next
            Dim isolate As New LabButton With {.Kind = "outline", .Text = "Preview missing characters", .Enabled = missing.Count > 0,
                                               .DialogResult = DialogResult.OK}
            Dim done As New LabButton With {.Kind = "primary", .Text = "Done", .DialogResult = DialogResult.Cancel}
            report.Controls.AddRange({isolate, done})
            Place(isolate, 18, 423, 220, 38)
            Place(done, widthUnits - 106, 423, 88, 38)
            report.CancelButton = done
            report.AcceptButton = done
            report.ActiveControl = done
            If report.ShowDialog(Me) = DialogResult.OK Then
                Dim text As New System.Text.StringBuilder()
                For Each code In missing
                    text.Append(Char.ConvertFromUtf32(code))
                Next
                Apply(NewSample(text.ToString()))
            End If
        End Using
    End Sub
End Class

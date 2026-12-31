Option Strict On

' Each match refers to the same ordered set of distinct, checkable sample characters.
Public Class FontMatch
    Public ReadOnly Family As String
    Public ReadOnly Check As GlyphCheck
    Public ReadOnly Gaps As HashSet(Of Integer)

    Public Sub New(name As String, report As GlyphCheck)
        Family = name
        Check = report
        Gaps = New HashSet(Of Integer)(report.Missing)
    End Sub

    Public ReadOnly Property Mapped As Integer
        Get
            Return Check.Total - Gaps.Count
        End Get
    End Property

    Public Function AddsTo(missing As IEnumerable(Of Integer)) As Integer
        If Not Check.Available Then Return 0
        Dim added = 0
        For Each code In missing
            If Not Gaps.Contains(code) Then added += 1
        Next
        Return added
    End Function

    Public Overrides Function ToString() As String
        Return Family & If(Check.Available, "  " & Mapped & "/" & Check.Total, "  unavailable")
    End Function
End Class

Public Class FontStack
    Public ReadOnly Families As New List(Of String)()
    Public ReadOnly Contributions As New List(Of Integer)()
    Public ReadOnly Missing As New List(Of Integer)()
    ' Keep the actual character assignments for inspection and HTML export.
    Public ReadOnly FallbackCodes As New Dictionary(Of String, List(Of Integer))(StringComparer.OrdinalIgnoreCase)

    ' At each step add the face covering the most remaining characters.
    ' Break ties by total coverage, then family name for reproducible results.
    Public Sub New(first As FontMatch, candidates As IEnumerable(Of FontMatch))
        If Not first.Check.Available Then Throw New ArgumentException("The starting font is unavailable.")
        Families.Add(first.Family)
        Contributions.Add(first.Mapped)
        Missing.AddRange(first.Check.Missing)
        While Missing.Count > 0 AndAlso Families.Count < 6
            Dim best As FontMatch = Nothing
            Dim gain = 0
            For Each item In candidates
                Dim extra = item.AddsTo(Missing)
                If extra = 0 Then Continue For
                If extra > gain OrElse (extra = gain AndAlso (item.Mapped > best.Mapped OrElse
                   (item.Mapped = best.Mapped AndAlso StringComparer.OrdinalIgnoreCase.Compare(item.Family, best.Family) < 0))) Then
                    best = item
                    gain = extra
                End If
            Next
            If best Is Nothing Then Exit While
            Families.Add(best.Family)
            Contributions.Add(gain)
            FallbackCodes.Add(best.Family, Missing.FindAll(Function(code) Not best.Gaps.Contains(code)))
            Missing.RemoveAll(Function(code) Not best.Gaps.Contains(code))
        End While
    End Sub
End Class

Public Class FontMatcher
    Public Shared Function Scan(doc As Specimen, installed As IEnumerable(Of String),
                                Optional progress As Func(Of Integer, Boolean) = Nothing) As List(Of FontMatch)
        Dim ignoredCount As Integer
        Dim codes = GlyphCheck.SampleCodes(doc.Sample, ignoredCount)
        If codes Is Nothing Then Throw New ArgumentException("The sample contains an incomplete Unicode character.")
        Dim matches As New List(Of FontMatch)()
        For Each family In installed.Distinct(StringComparer.OrdinalIgnoreCase)
            If progress IsNot Nothing AndAlso Not progress(matches.Count) Then Throw New OperationCanceledException()
            Dim report = GlyphCheck.InspectCodes(family, doc.Style, codes, ignoredCount, False)
            matches.Add(New FontMatch(family, report))
        Next
        Return matches.OrderByDescending(Function(item) item.Check.Available).
            ThenByDescending(Function(item) item.Mapped).
            ThenBy(Function(item) item.Family, StringComparer.OrdinalIgnoreCase).ToList()
    End Function
End Class

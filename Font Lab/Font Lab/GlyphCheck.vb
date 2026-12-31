Option Strict On

Imports System.Globalization
Imports System.Text
Imports Media = System.Windows.Media

' A physical font's character map does not include Windows font fallback or shaping.
Public Class GlyphCheck
    Public Available As Boolean
    Public Face As String = ""
    Public Total As Integer
    Public Missing As New List(Of Integer)
    Public Skipped As Integer
    Public Details As String = ""

    Public Shared Function Inspect(family As String, style As FontStyle, sample As String) As GlyphCheck
        Dim ignoredCount As Integer
        Dim codes = SampleCodes(sample, ignoredCount)
        If codes Is Nothing Then Return New GlyphCheck With {.Details = "The sample contains an incomplete Unicode character."}
        Return InspectCodes(family, style, codes, ignoredCount, True)
    End Function

    ' A coverage search parses the sample once and uses exactly the same code
    ' points and physical face selection as the single-font report.
    Public Shared Function SampleCodes(sample As String, ByRef ignoredCount As Integer) As List(Of Integer)
        Dim seen As New HashSet(Of Integer)()
        Dim codes As New List(Of Integer)()
        Dim position = 0
        ignoredCount = 0
        sample = If(sample, "")
        While position < sample.Length
            If Char.IsSurrogate(sample, position) AndAlso Not Char.IsSurrogatePair(sample, position) Then Return Nothing
            Dim code = Char.ConvertToUtf32(sample, position)
            If seen.Add(code) Then
                If Ignored(sample, position, code) Then
                    ignoredCount += 1
                Else
                    codes.Add(code)
                End If
            End If
            position += If(code > &HFFFFI, 2, 1)
        End While
        Return codes
    End Function

    Friend Shared Function InspectCodes(family As String, style As FontStyle, codes As List(Of Integer),
                                        ignoredCount As Integer, includeDetails As Boolean) As GlyphCheck
        Try
            Dim face = FindFace(family, style)
            If face Is Nothing Then Return New GlyphCheck With {.Details = "No matching installed physical face was found."}
            Dim result As New GlyphCheck With {.Available = True,
                .Face = FaceName(face), .Total = codes.Count, .Skipped = ignoredCount}
            Dim map = face.CharacterToGlyphMap
            Dim text As New StringBuilder()
            For Each code In codes
                Dim glyph As UShort
                If Not map.TryGetValue(code, glyph) OrElse glyph = 0 Then
                    result.Missing.Add(code)
                    If includeDetails Then
                        If text.Length > 0 Then text.AppendLine()
                        text.Append("U+").Append(code.ToString("X4")).Append("    ").Append(Char.ConvertFromUtf32(code))
                    End If
                End If
            Next
            result.Details = text.ToString()
            Return result
        Catch ex As Exception When IsFaceError(ex)
            Return New GlyphCheck With {.Details = "Windows could not read the installed font's character map."}
        End Try
    End Function

    Friend Shared Function IsFaceError(ex As Exception) As Boolean
        Return TypeOf ex Is ArgumentException OrElse TypeOf ex Is IO.IOException OrElse
               TypeOf ex Is FormatException OrElse TypeOf ex Is InvalidOperationException OrElse
               TypeOf ex Is NotSupportedException OrElse TypeOf ex Is UnauthorizedAccessException OrElse
               TypeOf ex Is Runtime.InteropServices.COMException OrElse TypeOf ex Is KeyNotFoundException
    End Function

    Private Shared Function Ignored(sample As String, position As Integer, code As Integer) As Boolean
        Dim category = CharUnicodeInfo.GetUnicodeCategory(sample, position)
        Return Char.IsWhiteSpace(sample, position) OrElse category = UnicodeCategory.Control OrElse
               category = UnicodeCategory.Format OrElse (code >= &H180B AndAlso code <= &H180D) OrElse code = &H180F OrElse
               (code >= &HFE00I AndAlso code <= &HFE0FI) OrElse (code >= &HE0100 AndAlso code <= &HE01EF)
    End Function

    Private Shared Function DisplayName(names As IDictionary(Of CultureInfo, String)) As String
        Dim name As String = Nothing
        If names.TryGetValue(CultureInfo.CurrentUICulture, name) OrElse
           names.TryGetValue(CultureInfo.GetCultureInfo("en-US"), name) Then Return name
        Return names.Values.FirstOrDefault()
    End Function

    Friend Shared Function FaceName(face As Media.GlyphTypeface) As String
        Return DisplayName(face.Win32FamilyNames) & " " & DisplayName(face.Win32FaceNames)
    End Function

    Friend Shared Function FindFace(family As String, style As FontStyle) As Media.GlyphTypeface
        If String.IsNullOrEmpty(family) Then Return Nothing
        Dim wantedWeight = If((style And FontStyle.Bold) <> 0, 700, 400)
        Dim italic = (style And FontStyle.Italic) <> 0
        Dim best As Media.GlyphTypeface = Nothing
        Dim matched As String = Nothing
        Dim score = Integer.MaxValue
        ' Never pass user text to a font URI resolver. WPF can group multiple
        ' Win32 families together, e.g. Arial, Arial Narrow and Arial Black.
        For Each installed In Media.Fonts.SystemFontFamilies
            ' A weight may occur inside a Win32 name, e.g. Eras Bold ITC.
            ' Use a shared word to narrow the search, then verify the actual name.
            If Not installed.FamilyNames.Values.Any(Function(name) family.IndexOf(name.Split(" "c)(0),
                        StringComparison.OrdinalIgnoreCase) >= 0) Then Continue For
            For Each candidate In installed.GetTypefaces()
                Dim physical As Media.GlyphTypeface = Nothing
                If Not candidate.TryGetGlyphTypeface(physical) OrElse physical.StyleSimulations <> Media.StyleSimulations.None Then Continue For
                Dim win32Name = physical.Win32FamilyNames.Values.FirstOrDefault(Function(name) SameFamily(family, name))
                If win32Name Is Nothing Then Continue For
                ' Refuse ambiguous truncated names rather than guessing a face.
                If matched IsNot Nothing AndAlso Not matched.Equals(win32Name, StringComparison.OrdinalIgnoreCase) Then Return Nothing
                matched = win32Name
                Dim distance = Math.Abs(physical.Weight.ToOpenTypeWeight() - wantedWeight)
                If italic <> (physical.Style <> System.Windows.FontStyles.Normal) Then distance += 1000
                If distance < score Then
                    best = physical
                    score = distance
                    If score = 0 AndAlso family.Length <> 31 Then Return best
                End If
            Next
        Next
        Return best
    End Function

    Private Shared Function SameFamily(requested As String, physical As String) As Boolean
        ' GDI+ exposes at most 31 UTF-16 units of a Win32 family name.
        Return requested.Equals(physical, StringComparison.OrdinalIgnoreCase) OrElse
               (requested.Length = 31 AndAlso physical.StartsWith(requested, StringComparison.OrdinalIgnoreCase))
    End Function
End Class

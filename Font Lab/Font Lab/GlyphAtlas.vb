Option Strict On

Imports System.Globalization
Imports System.Drawing.Drawing2D
Imports Media = System.Windows.Media

' Use the physical outline, so Windows fallback cannot make a missing glyph look present.
Public Class GlyphAtlas
    Private ReadOnly face As Media.GlyphTypeface
    Public ReadOnly Family As String
    Public ReadOnly FaceName As String
    Public ReadOnly Codes As New List(Of Integer)()

    Public Sub New(familyName As String, style As FontStyle)
        Family = familyName
        Try
            face = GlyphCheck.FindFace(familyName, style)
            If face Is Nothing Then Return
            FaceName = GlyphCheck.FaceName(face)
            For Each item In face.CharacterToGlyphMap
                If item.Value > 0 AndAlso IsScalar(item.Key) Then Codes.Add(item.Key)
            Next
            Codes.Sort()
        Catch ex As Exception When GlyphCheck.IsFaceError(ex)
            face = Nothing
            Codes.Clear()
        End Try
    End Sub

    Public ReadOnly Property Available As Boolean
        Get
            Return face IsNot Nothing
        End Get
    End Property

    Public Shared Function IsScalar(code As Integer) As Boolean
        Return code >= 0 AndAlso code <= &H10FFFF AndAlso (code < &HD800I OrElse code > &HDFFFI)
    End Function

    Public Shared Function CanInsert(code As Integer) As Boolean
        If Not IsScalar(code) OrElse code = &HFFFEI OrElse code = &HFFFFI Then Return False
        Return Not Char.IsControl(Char.ConvertFromUtf32(code), 0)
    End Function

    Public Shared Function TryCode(text As String, ByRef code As Integer) As Boolean
        If String.IsNullOrEmpty(text) Then Return False
        If text.Length = 1 AndAlso Not Char.IsSurrogate(text(0)) Then
            code = AscW(text(0))
            Return True
        End If
        If text.Length = 2 AndAlso Char.IsSurrogatePair(text, 0) Then
            code = Char.ConvertToUtf32(text, 0)
            Return True
        End If
        Dim value = text.Trim()
        If value.StartsWith("U+", StringComparison.OrdinalIgnoreCase) OrElse
           value.StartsWith("0x", StringComparison.OrdinalIgnoreCase) Then value = value.Substring(2)
        Dim result As Integer
        If value.Length > 6 OrElse Not Integer.TryParse(value, NumberStyles.AllowHexSpecifier,
            CultureInfo.InvariantCulture, result) OrElse Not IsScalar(result) Then Return False
        code = result
        Return True
    End Function

    Public Function Contains(code As Integer) As Boolean
        Return Codes.BinarySearch(code) >= 0
    End Function

    ' Return False for an unmapped code. A mapped space or bitmap glyph may have no path.
    Public Function Measure(code As Integer, ByRef index As UShort, ByRef advance As Single) As Boolean
        index = 0
        advance = 0
        If Not Contains(code) Then Return False
        Try
            index = face.CharacterToGlyphMap(code)
            advance = CSng(face.AdvanceWidths(index))
            Return True
        Catch ex As Exception When GlyphCheck.IsFaceError(ex)
            Return False
        End Try
    End Function

    ' All outlines share a 1000-unit em and a common baseline at y=0.
    Public Function Outline(code As Integer) As GraphicsPath
        Dim result As New GraphicsPath()
        If Not Contains(code) Then Return result
        Try
            Dim geometry = face.GetGlyphOutline(face.CharacterToGlyphMap(code), 1000, 1000)
            If geometry Is Nothing OrElse geometry.IsEmpty() Then Return result
            Dim flat = geometry.GetFlattenedPathGeometry(0.45, Media.ToleranceType.Absolute)
            Dim matrix = If(flat.Transform Is Nothing, Media.Matrix.Identity, flat.Transform.Value)
            result.FillMode = If(flat.FillRule = Media.FillRule.EvenOdd, FillMode.Alternate, FillMode.Winding)
            For Each figure In flat.Figures
                Dim points As New List(Of PointF)()
                points.Add(Project(matrix, figure.StartPoint))
                For Each segment In figure.Segments
                    If TypeOf segment Is Media.PolyLineSegment Then
                        For Each pt In DirectCast(segment, Media.PolyLineSegment).Points
                            points.Add(Project(matrix, pt))
                        Next
                    ElseIf TypeOf segment Is Media.LineSegment Then
                        points.Add(Project(matrix, DirectCast(segment, Media.LineSegment).Point))
                    End If
                Next
                If points.Count < 3 Then Continue For
                result.StartFigure()
                result.AddLines(points.ToArray())
                If figure.IsClosed Then result.CloseFigure()
            Next
        Catch ex As Exception When GlyphCheck.IsFaceError(ex)
            result.Reset()
        End Try
        Return result
    End Function

    Private Shared Function Project(matrix As Media.Matrix, point As System.Windows.Point) As PointF
        Dim transformed = matrix.Transform(point)
        Return New PointF(CSng(transformed.X), CSng(transformed.Y))
    End Function
End Class

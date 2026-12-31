Option Strict On

Imports System.Globalization
Imports System.IO
Imports System.Xml

' Keep the document independent of the available fonts and the current screen DPI.
Public Class Specimen
    Public Const MaxSampleLength As Integer = 4096
    Private Const MaxFileLength As Integer = 65536

    Public Family As String = "Georgia"
    Public Size As Single = 46
    Public Style As FontStyle = FontStyle.Regular
    Public Ink As Color = Color.FromArgb(32, 34, 31)
    Public Paper As Color = Color.FromArgb(255, 254, 250)
    Public Alignment As String = "left"
    Public Sample As String = "The quick brown fox jumps over the lazy dog."
    Public Mode As String = "single"
    Public Reference As String = "Arial"

    Public Function Copy() As Specimen
        Return DirectCast(MemberwiseClone(), Specimen)
    End Function

    Public Function SameAs(other As Specimen) As Boolean
        Return other IsNot Nothing AndAlso Family = other.Family AndAlso Size = other.Size AndAlso _
            Style = other.Style AndAlso Ink.ToArgb() = other.Ink.ToArgb() AndAlso _
            Paper.ToArgb() = other.Paper.ToArgb() AndAlso Alignment = other.Alignment AndAlso _
            Sample = other.Sample AndAlso Mode = other.Mode AndAlso Reference = other.Reference
    End Function

    Public Shared Function HexColor(value As Color) As String
        Return String.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}", value.R, value.G, value.B)
    End Function

    Public Shared Function TryColor(input As String, ByRef value As Color) As Boolean
        If input Is Nothing Then Return False
        Dim digits As String = input.Trim()
        If digits.StartsWith("#", StringComparison.Ordinal) Then digits = digits.Substring(1)
        If digits.Length <> 3 AndAlso digits.Length <> 6 Then Return False
        Dim rgb As Integer = 0
        For Each ch As Char In digits
            Dim nibble As Integer = "0123456789ABCDEF".IndexOf(Char.ToUpperInvariant(ch))
            If nibble < 0 Then Return False
            rgb = If(digits.Length = 3, rgb * 256 + nibble * 17, rgb * 16 + nibble)
        Next
        value = Color.FromArgb(rgb Or &HFF000000)
        Return True
    End Function

    Private Shared Function Linear(channel As Byte) As Double
        Dim c As Double = channel / 255.0
        Return If(c <= 0.04045, c / 12.92, Math.Pow((c + 0.055) / 1.055, 2.4))
    End Function

    Private Shared Function Luminance(value As Color) As Double
        Return 0.2126 * Linear(value.R) + 0.7152 * Linear(value.G) + 0.0722 * Linear(value.B)
    End Function

    Public Function Contrast() As Double
        Dim a As Double = Luminance(Ink)
        Dim b As Double = Luminance(Paper)
        Return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05)
    End Function

    Private Function Points() As String
        Return Size.ToString("R", CultureInfo.InvariantCulture)
    End Function

    Public Function Css() As String
        Validate()
        Dim face As String = Family.Replace("\", "\\").Replace("""", "\""").Replace("<", "\3C ")
        Dim decoration As String = ""
        If (Style And FontStyle.Underline) <> 0 Then decoration = "underline"
        If (Style And FontStyle.Strikeout) <> 0 Then decoration &= " line-through"
        If decoration = "" Then decoration = "none"
        Return ".specimen {" & vbCrLf & _
            "  font-family: """ & face & """;" & vbCrLf & _
            "  font-size: " & Points() & "pt;" & vbCrLf & _
            "  font-weight: " & If((Style And FontStyle.Bold) <> 0, "bold", "normal") & ";" & vbCrLf & _
            "  font-style: " & If((Style And FontStyle.Italic) <> 0, "italic", "normal") & ";" & vbCrLf & _
            "  text-decoration: " & decoration.Trim() & ";" & vbCrLf & _
            "  text-align: " & Alignment & ";" & vbCrLf & _
            "  white-space: pre-wrap;" & vbCrLf & _
            "  color: " & HexColor(Ink) & ";" & vbCrLf & _
            "  background-color: " & HexColor(Paper) & ";" & vbCrLf & "}"
    End Function

    Private Shared Function ValidFamily(name As String) As Boolean
        If String.IsNullOrEmpty(name) OrElse name.Length > 128 OrElse name.Trim().Length = 0 Then Return False
        For Each ch As Char In name
            If Char.IsControl(ch) Then Return False
        Next
        Return True
    End Function

    Private Sub Validate()
        If Not ValidFamily(Family) OrElse Not ValidFamily(Reference) Then Throw New InvalidDataException("Invalid font family.")
        If Not (Size >= 1 AndAlso Size <= 512) Then Throw New InvalidDataException("Size must be between 1 and 512 pt.")
        If CInt(Style) < 0 OrElse CInt(Style) > 15 Then Throw New InvalidDataException("Invalid font style.")
        If Ink.A <> 255 OrElse Paper.A <> 255 Then Throw New InvalidDataException("Colours must be opaque.")
        If Alignment <> "left" AndAlso Alignment <> "center" AndAlso Alignment <> "right" Then Throw New InvalidDataException("Invalid alignment.")
        If Mode <> "single" AndAlso Mode <> "compare" AndAlso Mode <> "scale" Then Throw New InvalidDataException("Invalid preview mode.")
    End Sub

    Private Shared Function Normalize(text As String) As String
        If text Is Nothing Then Throw New InvalidDataException("Missing sample text.")
        Dim result As String = text.Replace(vbCrLf, vbLf).Replace(vbCr, vbLf).Replace(vbLf, vbCrLf)
        If result.Length > MaxSampleLength Then Throw New InvalidDataException("Sample text exceeds the 4096 character limit.")
        Return result
    End Function

    Public Sub Save(path As String)
        Validate()
        Dim text As String = Normalize(Sample)
        WriteAtomically(path, Sub(stream) WriteDocument(stream, text))
    End Sub

    Private Sub WriteDocument(stream As Stream, text As String)
        Using writer As XmlWriter = XmlWriter.Create(stream)
            writer.WriteStartElement("fontlab")
            writer.WriteAttributeString("version", "1")
            writer.WriteAttributeString("family", Family)
            writer.WriteAttributeString("reference", Reference)
            writer.WriteAttributeString("size", Points())
            writer.WriteAttributeString("style", CInt(Style).ToString(CultureInfo.InvariantCulture))
            writer.WriteAttributeString("ink", HexColor(Ink))
            writer.WriteAttributeString("paper", HexColor(Paper))
            writer.WriteAttributeString("alignment", Alignment)
            writer.WriteAttributeString("mode", Mode)
            writer.WriteString(text)
            writer.WriteEndElement()
        End Using
    End Sub

    Friend Shared Sub WriteAtomically(path As String, write As Action(Of Stream))
        Dim destination As String = IO.Path.GetFullPath(path)
        Dim temporary As String = IO.Path.Combine(IO.Path.GetDirectoryName(destination), IO.Path.GetRandomFileName())
        ' Write beside the destination so a failure never truncates an existing document.
        Dim stream As New FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None)
        Try
            Using stream
                write(stream)
            End Using
            If File.Exists(destination) Then
                File.Replace(temporary, destination, Nothing)
            Else
                File.Move(temporary, destination)
            End If
        Catch
            File.Delete(temporary)
            Throw
        End Try
    End Sub

    Public Shared Function Load(path As String) As Specimen
        Dim doc As New Specimen()
        ' XmlReaderSettings prohibits DTDs by default, including on .NET 3.5.
        Dim settings As New XmlReaderSettings() With {.XmlResolver = Nothing}
        Using stream As New FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read)
            If stream.Length > MaxFileLength Then Throw New InvalidDataException("Font Lab files must be at most 64 KiB.")
            Using reader As XmlReader = XmlReader.Create(stream, settings)
                If reader.MoveToContent() <> XmlNodeType.Element OrElse reader.Name <> "fontlab" OrElse _
                    reader.NamespaceURI <> "" OrElse reader.GetAttribute("version") <> "1" OrElse reader.AttributeCount <> 9 Then
                    Throw New InvalidDataException("Expected a version 1 Font Lab document.")
                End If
                doc.Family = reader.GetAttribute("family")
                doc.Reference = reader.GetAttribute("reference")
                Dim flags As Integer
                If Not Single.TryParse(reader.GetAttribute("size"), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, doc.Size) OrElse _
                    Not Integer.TryParse(reader.GetAttribute("style"), NumberStyles.None, CultureInfo.InvariantCulture, flags) Then
                    Throw New InvalidDataException("Invalid point size or style.")
                End If
                doc.Style = CType(flags, FontStyle)
                If Not TryColor(reader.GetAttribute("ink"), doc.Ink) OrElse Not TryColor(reader.GetAttribute("paper"), doc.Paper) Then
                    Throw New InvalidDataException("Invalid colour.")
                End If
                doc.Alignment = reader.GetAttribute("alignment")
                doc.Mode = reader.GetAttribute("mode")
                doc.Validate()
                doc.Sample = Normalize(reader.ReadElementContentAsString())
                If reader.MoveToContent() <> XmlNodeType.None Then Throw New InvalidDataException("Unexpected document content.")
            End Using
        End Using
        Return doc
    End Function
End Class

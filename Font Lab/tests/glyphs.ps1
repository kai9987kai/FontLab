param([string]$AssemblyPath = (Join-Path $PSScriptRoot '..\Font Lab\bin\Release\Font Lab.exe'))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
[void][Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AssemblyPath).Path)

function Assert-Glyph([bool]$Condition, [string]$Message) {
    if (!$Condition) { throw $Message }
}

# Windows Arial has four physical faces. Decorations do not change the cmap.
$faces = foreach ($style in 0, 1, 2, 3) {
    $result = [Font_Lab.GlyphCheck]::Inspect('aRiAl', $style, 'AAAa')
    Assert-Glyph ($result.Available -and $result.Total -eq 2 -and !$result.Missing.Count) 'Arial letters'
    Assert-Glyph (!$result.Details -and $result.Face) 'Unexpected result for a covered sample'
    $decorated = [Font_Lab.GlyphCheck]::Inspect('Arial', ($style -bor 12), '')
    Assert-Glyph ($decorated.Face -eq $result.Face -and !$decorated.Total) 'Decoration changed the face'
    $result.Face
}
Assert-Glyph (@($faces | Sort-Object -Unique).Count -eq 4) 'Arial weight or slant was ignored'

foreach ($family in 'Arial Black', 'Segoe UI Semibold', 'Bahnschrift SemiBold SemiConden') {
    if ([Drawing.FontFamily]::Families.Name -contains $family) {
        $result = [Font_Lab.GlyphCheck]::Inspect($family, 0, 'A')
        Assert-Glyph ($result.Available -and $result.Face.StartsWith($family)) "Wrong physical variant for $family"
    }
}

$ignored = "  `t`r`n" + [char]0 + [char]0x200D + [char]0x180B + [char]0xFE0F + [char]::ConvertFromUtf32(0xE0100)
$outside = [char]::ConvertFromUtf32(0x10FFFD)
$unassigned = [string][char]0x0378
$sample = $ignored + $ignored + 'A' + $outside + $outside + $unassigned
$result = [Font_Lab.GlyphCheck]::Inspect('Arial', 0, $sample)
Assert-Glyph ($result.Available -and $result.Skipped -eq 9 -and $result.Total -eq 3) 'Distinct scalar counts'
Assert-Glyph ($result.Missing.Count -eq 2 -and $result.Missing[0] -eq 0x10FFFD -and
    $result.Missing[1] -eq 0x0378) 'Missing scalars or surrogate handling'
Assert-Glyph ($result.Details -ceq "U+10FFFD    $outside`r`nU+0378    $unassigned") 'Missing code point report'

foreach ($family in '', 'Font Lab Missing Font', 'file:///not-a-font/#Arial', 'Arial, Georgia', 'Global Sans Serif') {
    $result = [Font_Lab.GlyphCheck]::Inspect($family, 0, 'A')
    Assert-Glyph (!$result.Available -and $result.Details -and !$result.Total) "Unexpected fallback for $family"
}
$invalid = [Font_Lab.GlyphCheck]::Inspect('Arial', 0, ('A' + [char]0xD800))
Assert-Glyph (!$invalid.Available -and !$invalid.Total) 'Incomplete surrogate should not produce a partial report'
Write-Output 'PASS: physical font selection, Unicode character maps, missing scalars and unavailable faces'

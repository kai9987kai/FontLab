param([string]$AssemblyPath = (Join-Path $PSScriptRoot '..\Font Lab\bin\Release\Font Lab.exe'))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
[void][Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AssemblyPath).Path)

function Assert-Model([bool]$Condition, [string]$Message) {
    if (!$Condition) { throw $Message }
}

function Assert-InvalidDocument([string]$Contents) {
    [IO.File]::WriteAllText($file, $Contents)
    try { [void][Font_Lab.Specimen]::Load($file) }
    catch [IO.InvalidDataException], [Xml.XmlException] { return }
    throw "Accepted an invalid document: $($Contents.Substring(0, [Math]::Min(120, $Contents.Length)))"
}

$temp = (New-Item -ItemType Directory -Path (Join-Path $env:TEMP ([IO.Path]::GetRandomFileName()))).FullName
$file = Join-Path $temp 'example.fontlab'
$culture = [Threading.Thread]::CurrentThread.CurrentCulture
try {
    [Threading.Thread]::CurrentThread.CurrentCulture = [Globalization.CultureInfo]::GetCultureInfo('de-DE')
    $doc = [Font_Lab.Specimen]::new()
    foreach ($example in Get-ChildItem -LiteralPath "$PSScriptRoot\..\examples" -Filter '*.fontlab') {
        $specimen = [Font_Lab.Specimen]::Load($example.FullName)
        $specimen.Save($file)
        Assert-Model ($specimen.SameAs([Font_Lab.Specimen]::Load($file))) "Example failed to round-trip: $example"
    }
    $copy = $doc.Copy()
    Assert-Model ($doc.SameAs($copy)) 'Copy should retain every field'
    $copy.Family = 'Arial'
    Assert-Model (!$doc.SameAs($copy)) 'Copies should be independent'

    $color = [Drawing.Color]::Empty
    foreach ($text in '#aB0', '  ab0 ', 'AABB00', '#aAbB00') {
        Assert-Model ([Font_Lab.Specimen]::TryColor($text, [ref]$color)) "Rejected $text"
        Assert-Model ([Font_Lab.Specimen]::HexColor($color) -ceq '#AABB00') "Wrong RGB for $text"
    }
    foreach ($text in '', '#', '##ABC', 'x34', '#1234', 'FFFFFF00', '1 2') {
        Assert-Model (![Font_Lab.Specimen]::TryColor($text, [ref]$color)) "Accepted $text"
        Assert-Model ([Font_Lab.Specimen]::HexColor($color) -ceq '#AABB00') 'Failed parse altered the colour'
    }
    $doc.Ink = $doc.Paper = [Drawing.Color]::Black
    Assert-Model ($doc.Contrast() -eq 1) 'Equal colours'
    $doc.Ink = [Drawing.Color]::White
    Assert-Model ($doc.Contrast() -eq 21) 'White on black'
    $doc.Paper = [Drawing.Color]::FromArgb(119,119,119)
    Assert-Model ([Math]::Abs($doc.Contrast() - 4.47809) -lt 0.00001) 'Incorrect sRGB transfer'

    $doc.Family = 'A\B"</style>'
    $doc.Reference = 'Test & Co'
    $doc.Size = 17.5
    $doc.Style = 15
    $doc.Alignment = 'right'
    $doc.Mode = 'compare'
    $css = $doc.Css()
    foreach ($rule in 'font-family: "A\\B\"\3C /style>"', 'font-size: 17.5pt', 'text-align: right',
        'font-weight: bold', 'font-style: italic', 'text-decoration: underline line-through',
        'color: #FFFFFF', 'background-color: #777777') {
        Assert-Model ($css.Contains($rule)) "Missing CSS rule $rule"
    }

    foreach ($text in '', "   `r`n`t", ('&' * 4096), ("<&>`r`n" + [char]::ConvertFromUtf32(0x1F4DA))) {
        $doc.Sample = $text
        $doc.Save($file)
        Assert-Model ($doc.SameAs([Font_Lab.Specimen]::Load($file))) 'Round trip changed the specimen'
    }
    $doc.Sample = "a`nb`rc"
    $doc.Save($file)
    Assert-Model ([Font_Lab.Specimen]::Load($file).Sample -ceq "a`r`nb`r`nc") 'Line endings'
    $xml = [IO.File]::ReadAllText($file)
    $doc.Sample = [string][char]0
    try { $doc.Save($file); throw 'Invalid XML characters were saved' }
    catch [ArgumentException] {}
    Assert-Model ([IO.File]::ReadAllText($file) -ceq $xml) 'Failed save replaced the original'
    Assert-Model (@(Get-ChildItem -LiteralPath $temp -Force).Count -eq 1) 'Temporary file left behind'

    Assert-InvalidDocument ($xml.Replace('<fontlab', '<!DOCTYPE fontlab><fontlab'))
    Assert-InvalidDocument ($xml.Replace('version="1"', 'version="2"'))
    Assert-InvalidDocument ($xml.Replace('compare', 'unknown'))
    Assert-InvalidDocument ($xml.Replace('right', 'unknown'))
    Assert-InvalidDocument ($xml.Replace('#777777', '#xyz'))
    Assert-InvalidDocument ($xml.Replace('style="15"', 'style="16"'))
    foreach ($size in '0', '513', 'NaN', '1,5') { Assert-InvalidDocument ($xml.Replace('17.5', $size)) }
    Assert-InvalidDocument ($xml.Replace('</fontlab>', '<extra/></fontlab>'))
    Assert-InvalidDocument ($xml.Replace('</fontlab>', ('a' * 4097) + '</fontlab>'))
    Assert-InvalidDocument ($xml + '<more/>')
    Assert-InvalidDocument ($xml + (' ' * 65536))
    Write-Output 'PASS: Font Lab model, contrast, CSS, document round trips and invalid input'
}
finally {
    [Threading.Thread]::CurrentThread.CurrentCulture = $culture
    if (Test-Path -LiteralPath $file) { Remove-Item -LiteralPath $file }
    Remove-Item -LiteralPath $temp
}

param([string]$AssemblyPath = (Join-Path $PSScriptRoot '..\Font Lab\bin\Release\Font Lab.exe'))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
[void][Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AssemblyPath).Path)

function Assert-Advanced([bool]$Condition, [string]$Message) {
    if (!$Condition) { throw $Message }
}

function Assert-Rejected([string]$xml) {
    [IO.File]::WriteAllText($file, $xml)
    try { [void][Font_Lab.Specimen]::Load($file) }
    catch [IO.InvalidDataException], [Xml.XmlException] { return }
    throw 'Invalid layout was accepted'
}

function New-Candidate([string]$Name, [int[]]$Gaps, [bool]$Available = $true) {
    $report = [Font_Lab.GlyphCheck]::new()
    $report.Available = $Available
    $report.Total = 5
    foreach ($code in $Gaps) { $report.Missing.Add($code) }
    return [Font_Lab.FontMatch]::new($Name,$report)
}

$file = [IO.Path]::GetTempFileName()
$culture = [Threading.Thread]::CurrentThread.CurrentCulture
try {
    [Threading.Thread]::CurrentThread.CurrentCulture = [Globalization.CultureInfo]::GetCultureInfo('de-DE')
    $doc = [Font_Lab.Specimen]::new()
    $doc.Save($file)
    Assert-Advanced ([IO.File]::ReadAllText($file).Contains('version="1"')) 'Stock specimens must remain v1'
    Assert-Advanced (($doc.ScalePoints() -join ',') -ceq '12,16,24,32,46,48') 'Default type scale changed'
    $canonical = ''
    Assert-Advanced ([Font_Lab.Specimen]::TryScale(' 36, 24,12 24 ',[ref]$canonical) -and $canonical -ceq '12 24 36') 'Scale cleanup'
    foreach ($bad in '12','12 12','x 4','0 1','1 513','1 2 3 4 5 6 7 8 9','14.5 15') {
        Assert-Advanced (![Font_Lab.Specimen]::TryScale($bad,[ref]$canonical)) "Accepted scale $bad"
    }
    $doc.LineHeight = 152
    $doc.ColumnWidth = 27
    $doc.ScaleSteps = [Font_Lab.Specimen]::ModularScale(12,1.25)
    $doc.Mode = 'scale'
    $doc.Size = 15
    Assert-Advanced ($doc.ScaleSteps -ceq '12 15 19 23 29 37' -and $doc.ScalePoints().Length -eq 6) 'Scale rounding or duplicates'
    $doc.Save($file)
    $xml = [IO.File]::ReadAllText($file)
    Assert-Advanced ($xml.Contains('version="2"') -and $doc.SameAs([Font_Lab.Specimen]::Load($file))) 'Layout round trip'
    foreach ($change in @(
        @('version="2"','version="3"'),@('version="2"','version="1"'),@('column="27"','column="121"'),
        @('column="27"','column="2"'),@('lineHeight="152"','lineHeight="74"'),@('lineHeight="152"','lineHeight="301"'),
        @('lineHeight="152"','lineHeight=""'),@('lineHeight="152"','other="152"'),@('scale="12 15 19 23 29 37"','scale="12 6"')
    )) { Assert-Rejected ($xml.Replace($change[0],$change[1])) }
    $css=$doc.CssForFamilies([string[]]@('Gill Sans','Arial','Times New Roman'))
    Assert-Advanced ($css.Contains('line-height: 1.52;') -and $css.Contains('max-width: 27em;') -and $css.Contains('"Gill Sans", "Arial", "Times New Roman"')) 'CSS layout and fallback order'
    $doc.Family='abc</style><script>alert(1)</script>'
    $doc.Reference='test" & <a>'
    $doc.Sample='<b>Text & "more"</b>' + [char]::ConvertFromUtf32(0x1F680)
    foreach ($mode in 'single','compare','scale') {
        $doc.Mode=$mode
        $html=[Font_Lab.WebProof]::Render($doc)
        Assert-Advanced (!$html.Contains('<script') -and !$html.Contains('<b>') -and $html.Contains('&lt;b&gt;Text &amp;') -and $html.Contains("default-src 'none'")) 'Unsafe HTML output'
        $count = @{single=1;compare=2;scale=6}[$mode]
        Assert-Advanced (([regex]::Matches($html,'<section>')).Count -eq $count) "Missing rows for $mode"
        [Font_Lab.WebProof]::Save($file,$html)
        Assert-Advanced ([IO.File]::ReadAllText($file) -ceq $html) 'HTML export changed Unicode or contents'
    }
    Write-Output 'PASS: v1 compatibility, v2 validation, generated scales, CSS stacks, HTML escaping and proof modes'

    $first = New-Candidate 'First' @(2,3,4,5)
    $options = [Font_Lab.FontMatch[]]@(
        $first
        (New-Candidate 'Unavailable' @() $false)
        (New-Candidate 'Zed' @(4,5))
        (New-Candidate 'Alpha' @(4,5))
        (New-Candidate 'Delta' @(1,2,5))
    )
    $stack = [Font_Lab.FontStack]::new($first,$options)
    Assert-Advanced (($stack.Families -join '/') -ceq 'First/Alpha/Delta' -and ($stack.Contributions -join '/') -ceq '1/2/1' -and ($stack.Missing -join '/') -ceq '5') 'Fallback coverage, tie breaking, unavailable or unfillable gap'
    Assert-Advanced (($stack.FallbackCodes['Alpha'] -join '/') -ceq '2/3' -and ($stack.FallbackCodes['Delta'] -join '/') -ceq '4') 'Fallback assignments'
    $doc = [Font_Lab.Specimen]::Load((Join-Path $PSScriptRoot '..\examples\Multilingual.fontlab'))
    $families = [string[]][Drawing.FontFamily]::Families.Name
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $ranked = [Font_Lab.FontMatcher]::Scan($doc, $families)
    $watch.Stop()
    $last = [int]::MaxValue
    $available = 0
    foreach ($item in $ranked) {
        if (!$item.Check.Available) { continue }
        Assert-Advanced ($last -ge $item.Mapped) 'Unsorted results'
        Assert-Advanced ($item.Mapped + $item.Gaps.Count -eq $item.Check.Total) 'Match accounting'
        $last = $item.Mapped
        $available++
    }
    Assert-Advanced ($available -gt 0 -and $ranked.Count -eq @($families | Sort-Object -Unique).Count) 'Incomplete inventory'
    $arial = $ranked | Where-Object Family -eq 'Arial' | Select-Object -First 1
    $realStack = [Font_Lab.FontStack]::new($arial,$ranked)
    $remaining = $null
    for ($i=0; $i -lt $realStack.Families.Count; $i++) {
        $check = [Font_Lab.GlyphCheck]::Inspect($realStack.Families[$i], $doc.Style, $doc.Sample)
        if ($i -eq 0) {
            $remaining = [Collections.Generic.HashSet[int]]::new($check.Missing)
            $added = $check.Total - $remaining.Count
        } else {
            $before = $remaining.Count
            $contribution = [Collections.Generic.HashSet[int]]::new($remaining)
            $contribution.ExceptWith($check.Missing)
            Assert-Advanced ($contribution.SetEquals($realStack.FallbackCodes[$realStack.Families[$i]])) 'Incorrect character assignments'
            $remaining.IntersectWith($check.Missing)
            $added = $before - $remaining.Count
        }
        Assert-Advanced ($added -eq $realStack.Contributions[$i]) 'Stack does not match independent per-face inspection'
    }
    Assert-Advanced ($remaining.SetEquals($realStack.Missing)) 'Incorrect unmatched code points'
    $report = [Font_Lab.WebProof]::MatchReport($doc,$ranked,$realStack)
    Assert-Advanced (([regex]::Matches($report,'<tr>')).Count -eq $ranked.Count + 1) 'Missing rows in HTML coverage report'
    foreach ($code in $arial.Gaps) {
        $marker = '</bdi>U+' + $code.ToString('X4') + '</span>'
        Assert-Advanced (([regex]::Matches($report,[regex]::Escape($marker))).Count -eq 1) 'Missing or duplicated character in the report'
    }
    Write-Output "PASS: $available/$($ranked.Count) physical faces inspected in $($watch.ElapsedMilliseconds) ms, $($realStack.Families.Count) fonts suggested, $($realStack.Missing.Count) unmapped in the multilingual sample"

    $a = [Font_Lab.GlyphAtlas]::new('Georgia',0)
    $b = [Font_Lab.GlyphAtlas]::new('Arial',0)
    Assert-Advanced ($a.Available -and $b.Available -and $a.Contains(103)) 'Standard physical faces'
    foreach ($cp in 65,103,32,0x1F680,0x10FFFD) {
        $path = $a.Outline($cp)
        try {
            if ($cp -in 65,103) {
                Assert-Advanced ($path.PointCount -gt 2 -and $path.GetBounds().Top -lt 0) 'Missing outline'
                if ($cp -eq 103) { Assert-Advanced ($path.GetBounds().Bottom -gt 0) 'Descender should be below baseline' }
            }
            if ($cp -in 32,0x10FFFD) { Assert-Advanced ($path.PointCount -eq 0) 'Invented space or absent outline' }
        } finally { $path.Dispose() }
    }
    $glyph = [uint16]0
    $advance = [single]0
    Assert-Advanced ($a.Measure(65,[ref]$glyph,[ref]$advance) -and $advance -gt 0 -and $glyph -gt 0) 'Advance width'
    Assert-Advanced (!$a.Measure(0x10FFFD,[ref]$glyph,[ref]$advance) -and $advance -eq 0 -and $glyph -eq 0) 'Missing metrics'
    $code = 0
    foreach ($entry in @(@('U+0041',65),@('0x1F600',0x1F600),@('1F680',0x1F680),@('A',65),@('字',0x5B57),@([char]::ConvertFromUtf32(0x1F600),0x1F600))) {
        Assert-Advanced ([Font_Lab.GlyphAtlas]::TryCode($entry[0],[ref]$code) -and $code -eq $entry[1]) "Bad code point for $($entry[0])"
    }
    foreach ($text in 'U+110000','0xD800','U+DFFF','-14','abcxyz','') { Assert-Advanced (![Font_Lab.GlyphAtlas]::TryCode($text,[ref]$code)) "Accepted invalid code point $text" }
    Assert-Advanced (![Font_Lab.GlyphAtlas]::CanInsert(0) -and ![Font_Lab.GlyphAtlas]::CanInsert(0xFFFF)) 'Unsafe character insertion'
    Write-Output 'PASS: real outlines, empty glyphs, baseline and advance, code point parsing and supplementary characters'

    $rand=[Random]::new(583)
    for ($i=0; $i -lt 24; $i++) {
        $doc.Ink=[Drawing.Color]::FromArgb(255,$rand.Next(256),$rand.Next(256),$rand.Next(256))
        $doc.Paper=[Drawing.Color]::FromArgb(255,$rand.Next(256),$rand.Next(256),$rand.Next(256))
        $before=$doc.Copy()
        foreach ($target in 3,4.5,7) {
            foreach ($part in 'ink','paper','both') {
                $choice=[Font_Lab.ContrastTool]::Suggest($doc,$target,$part,$true)
                if ($null -eq $choice) {
                    Assert-Advanced ($part -ne 'both') 'A black and white pair is always possible'
                    foreach ($extreme in [Drawing.Color]::Black,[Drawing.Color]::White) {
                        $test=$before.Copy()
                        $test.$part=$extreme
                        Assert-Advanced ($test.Contrast() -lt $target) 'An achievable fixed-colour target was refused'
                    }
                    continue
                }
                Assert-Advanced ($choice.Contrast() -ge $target) 'Rounded contrast below target'
                if ($before.Contrast() -ge $target) { Assert-Advanced ($choice.Contrast() -le $before.Contrast()) 'Soften increased contrast' }
                if ($part -eq 'paper') { Assert-Advanced ($choice.Ink -eq $before.Ink) 'Ink moved unexpectedly' }
                if ($part -eq 'ink') { Assert-Advanced ($choice.Paper -eq $before.Paper) 'Paper moved unexpectedly' }
            }
        }
        Assert-Advanced ($doc.SameAs($before)) 'Suggestions mutated the document'
    }
    Write-Output 'PASS: 216 deterministic contrast cases, including locked colours and target precision'
} finally {
    [Threading.Thread]::CurrentThread.CurrentCulture = $culture
    if (Test-Path -LiteralPath $file) { Remove-Item -LiteralPath $file }
}

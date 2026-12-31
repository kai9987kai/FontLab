# Create a portable local archive from the same Release build used by the tests.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
& "$PSScriptRoot\tests\run.ps1" -Configuration Release
$bin = Join-Path $PSScriptRoot 'Font Lab\bin'
$zip = Join-Path $bin 'Font-Lab-Windows.zip'
$files = @("$bin\Release\Font Lab.exe", "$PSScriptRoot\..\LICENSE", "$PSScriptRoot\Guide.md")
$files += (Get-ChildItem -LiteralPath "$PSScriptRoot\examples" -Filter '*.fontlab' -File).FullName
Compress-Archive -LiteralPath $files -DestinationPath $zip -Force
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead($zip)
try {
    if ($archive.Entries.Count -ne $files.Count) { throw 'Unexpected file count in the archive.' }
    foreach ($path in $files) {
        $item = $archive.GetEntry([IO.Path]::GetFileName($path))
        if (!$item) { throw "Missing archive entry for $path" }
        $stream = $item.Open()
        try {
            if ((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash -LiteralPath $path).Hash) {
                throw "Archive verification failed for $path"
            }
        } finally { $stream.Dispose() }
    }
} finally { $archive.Dispose() }
Write-Output "Verified $($files.Count) entries in $zip"

param([ValidateSet('Release','Debug')][string] $Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
& "$root\build.ps1" -Configuration $Configuration
$bin = Join-Path $root "Font Lab\bin\$Configuration"
$app = Join-Path $bin 'Font Lab.exe'
# Use .NET Framework in both test processes, even if invoked from PowerShell 7.
foreach ($suite in 'model', 'glyphs', 'advanced') {
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\$suite.ps1" -AssemblyPath $app
    if ($LASTEXITCODE) { throw "$suite suite failed." }
}
$compiler = Join-Path $env:windir 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
$test = Join-Path $bin 'Workbench.Tests.exe'
& $compiler /nologo /target:exe /codepage:65001 "/out:$test" "/reference:$app" "/win32manifest:$root\Font Lab\My Project\app.manifest" "$PSScriptRoot\Workbench.cs" "$PSScriptRoot\AdvancedWorkbench.cs"
if ($LASTEXITCODE) { throw 'Could not compile the workbench tests.' }
& $test
if ($LASTEXITCODE) { throw 'Workbench checks failed.' }

# Build without Visual Studio or a separate .NET targeting pack on Windows.
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string] $Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (-not (Test-Path -LiteralPath "$framework\MSBuild.exe")) {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
}
if (-not (Test-Path -LiteralPath "$framework\MSBuild.exe")) {
    throw 'Font Lab requires Windows with .NET Framework 4.8 for this build.'
}

# Use the installed runtime assemblies for this build only. Keep intermediate
# files separate from Visual Studio's original .NET Framework 3.5 target.
& "$framework\MSBuild.exe" "$PSScriptRoot\Font Lab.sln" /nologo /v:minimal /tv:4.0 `
    "/p:Configuration=$Configuration" /p:TargetFrameworkVersion=v4.8 /p:Prefer32Bit=false `
    '/p:BaseIntermediateOutputPath=obj\Framework48\' `
    "/p:_TargetFrameworkDirectories=$framework" "/p:_FullFrameworkReferenceAssemblyPaths=$framework"
if ($LASTEXITCODE -ne 0) {
    throw "Font Lab build failed with exit code $LASTEXITCODE."
}

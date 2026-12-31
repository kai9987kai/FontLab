# Font Lab

Font Lab is an offline Windows workbench for trying installed fonts on your own text. Compare two faces at the same size, check which characters each font contains, and export a full PNG proof or CSS.

![Font Lab with the font browser, live specimen, colour controls and sample editor](Font%20Lab/examples/Workspace.png)

## Try it

[Download Font Lab for Windows](https://github.com/kai9987kai/FontLab/raw/refs/heads/master/downloads/Font-Lab-Windows.zip). Extract the ZIP and open **Font Lab.exe** on Windows with .NET Framework 4.8 or 4.8.1.

Drop **Compare.fontlab** onto the window and try **Fit text**. Open **Multilingual.fontlab** and use **Check glyphs** to see which characters may be appearing through Windows font fallback.

See the [user guide](Font%20Lab/Guide.md) for controls, storage, shortcuts and limits. The [examples](Font%20Lab/examples) include the original **Test Font** specimen.

## Build on Windows

From the repository root, run these PowerShell commands on a Windows desktop with .NET Framework 4.8 or 4.8.1. The scripts use the framework tools installed with Windows. They require no package downloads or Telerik licence.

```powershell
Set-Location '.\Font Lab'
.\build.ps1
& '.\Font Lab\bin\Release\Font Lab.exe'
```

The Visual Studio solution retains the original .NET Framework 3.5 target. That build requires the 3.5 development tools. The PowerShell script overrides the target for the local build and uses separate intermediate files. With runtime assemblies in place of a developer pack, MSBuild can emit MSB3270 for PresentationCore. The executable is AnyCPU and loads Windows' installed WPF assembly for the process architecture.

## Test and package

Run these from the solution directory. The tests need a Windows desktop session and the standard Windows Arial family.

```powershell
.\tests\run.ps1
.\tests\run.ps1 -Configuration Debug
.\package.ps1
```

The suites exercise document validation and round trips, CSS, contrast, glyph maps, font search, undo and redo, compact layout, comparison and fitting, large glyphs, and pixel matching between a scrolled preview and a full PNG. The package script rebuilds and tests Release, then verifies each archive entry against its source. The local output is `Font Lab\bin\Font-Lab-Windows.zip`.

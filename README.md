# Font Lab

Try your text in the fonts installed on your Windows PC. Font Lab can find a set of fonts for a multilingual paragraph, overlay the outlines of two letters, and turn your layout into a PNG, a web proof or CSS. Everything runs locally.

[![Download the standalone EXE for Windows](assets/download-exe.svg)](https://github.com/kai9987kai/FontLab/releases/latest/download/Font-Lab.exe)
[![Download the portable ZIP for Windows](assets/download-zip.svg)](https://github.com/kai9987kai/FontLab/releases/latest/download/Font-Lab-Windows.zip)

Run the **EXE** directly or extract the **portable ZIP** and open **Font Lab.exe**. The ZIP includes seven example specimens, the user guide and the licence. Both downloads require Windows with .NET Framework 4.8 or 4.8.1. [View the latest release](https://github.com/kai9987kai/FontLab/releases/latest)

![Font Lab with the font browser, live specimen, colour controls and sample editor](Font%20Lab/examples/Workspace.png)

## Find fonts for your text

Drop **Multilingual.fontlab** onto the window and press **Ctrl+M**. **Match fonts** ranks installed families by the number of distinct characters they map. Try **Fill gaps** to find a second face, or select a starting font and copy the suggested CSS stack. The HTML report lists which characters each fallback adds and which are still missing.

![Font matches for a multilingual sample with three fonts in the suggested stack](Font%20Lab/examples/Font-matches.png)

## Compare a single letter

Open **Outlines.fontlab** and press **Ctrl+Shift+G**. The **Glyph map** shows the two lowercase g outlines at a common em size and baseline. Jump to a character or a code like `U+0041`, filter by characters unique to either font, or insert a selection into your text. **Check glyphs** still gives a quick report for the current sample.

![Georgia and Arial outlines for lowercase g with their respective advance widths](Font%20Lab/examples/Glyph-map.png)

## Refine and export a proof

| Try this | What to look for |
| --- | --- |
| **Reading.fontlab** → **Typesetting** | Adjust line height and column width in the live preview. |
| **Modular-scale.fontlab** → **Typesetting** | Generate a scale from a base size and ratio, or enter your own sizes. |
| **Compare.fontlab** → **Fit text** | Fit both faces at one point size, then turn on baseline guides. |
| **Contrast** | Adjust ink, paper or both to meet a chosen ratio. Soften a high-contrast pair while keeping that minimum. |
| **Export PNG** → **▾** | Save the complete proof at 1×, 2× or 3× with paper or transparency. Export HTML for a browser or print preview. |

Font coverage measures character mappings. Windows or a browser can use fallback fonts, and shaping can vary. Font files are never bundled in proofs. Existing version 1 documents open as before. Custom layouts save as version 2 and require Font Lab 1.1 or later.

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

Run these from the solution directory. The tests need a Windows desktop session with Arial and Georgia installed.

```powershell
.\tests\run.ps1
.\tests\run.ps1 -Configuration Debug
.\package.ps1
```

The suites exercise both document formats, CSS and HTML, contrast targets, real glyph outlines, font matching, fallback assignments, editing, undo and redo, compact layout and exports. They compare optimised fitting with full layouts and check the scrolled preview against the exported PNG pixel by pixel.

The package script rebuilds and tests Release, verifies each archive entry and the standalone executable, then prints both SHA-256 checksums. The outputs are `Font Lab\bin\Font-Lab.exe` and `Font Lab\bin\Font-Lab-Windows.zip`.

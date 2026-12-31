# Using Font Lab

Open **Font Lab.exe** on Windows with .NET Framework 4.8 or 4.8.1. The app uses fonts already installed on your computer. Everything runs locally.

## Try a font

1. Type into **Sample text**, choose a preset under **Samples**, or double-click the proof to select the text for editing.
2. Search the typeface list. Press Enter for the first match, then use the arrow keys to try different families. Click a star or press Space on a selected family to mark a favourite. The star beside the search field filters the list.
3. Click the family name above the proof for the Windows Font dialog. Type a point size from 1 to 512 and press Enter. Use the style and alignment buttons to adjust the proof.
4. Click an ink or paper swatch for the Windows Colour dialog. You can also type three or six hex digits, with or without a leading #. Press Enter to apply or Escape to cancel. The arrows swap the colours. **Palettes** supplies seven pairs. Contrast is the relative luminance ratio of the two solid sRGB colours.

Choose **Samples → Original Test Font** to restore the earlier Microsoft YaHei 36 pt sample. **Reset** restores the new Georgia starting specimen. Both actions can be undone.

## Compare and inspect

- **Specimen** shows one font. **Compare** uses a shared sample, size, style and colour pair. Change the second family with **Compare with**. **Swap fonts** makes it the primary face.
- **Fit text** tries whole point sizes to fit the current window. In Compare it uses one size for both fonts. A long sample may still need scrolling at 1 pt.
- **Type scale** stacks 12, 16, 24, 32 and 48 pt rows plus the chosen size, omitting duplicates. Scroll over the proof or focus it and use the arrow keys, Page Up, Page Down, Home or End.
- **Guides** marks the font baselines. This view setting is included in the PNG when enabled.
- **Check glyphs** examines each physical font's Unicode character map. It counts each code point once and skips whitespace, controls, formatting characters and variation selectors. The report names the physical face used, including the nearest available weight or slant. A mapping alone cannot confirm shaping, ligatures or correct display of combined characters. Windows can supply missing glyphs from another font in the preview. **Preview missing characters** isolates the missing set and Ctrl+Z restores the text.

## Keep and share a proof

Use **File → Save** to write a versioned XML document with a `.fontlab` extension. A document records both families, point size, style, alignment, colours, sample and view mode. Open a single file through **File → Open**, by dragging it onto the window, or by passing the path to the executable. An asterisk in the title marks edits. The app prompts before replacing an edited specimen or closing it.

Samples are limited to 4,096 UTF-16 units, including line endings. Documents are limited to 64 KiB. Fonts are referenced by name. The recipient needs the same fonts for the same appearance. Favourites are separate, in `%LOCALAPPDATA%\Font Lab\favourites.txt`. Search, guides, window size and undo history stay in the current session.

**Export PNG** writes the full proof, including scrolled content, at the current window width and display density. A very wide glyph can expand the output width. Exports over 16,384 pixels high or 25 million pixels are refused before allocation. **Copy CSS** puts a `.specimen` rule for the primary font and colours on the clipboard. Browser rendering and line breaks can differ from the Windows preview.

## Shortcuts

| Keys | Action |
| --- | --- |
| Ctrl+F / Ctrl+T | Find fonts / edit sample |
| Ctrl+1 / Ctrl+2 / Ctrl+3 | Specimen / Compare / Type scale |
| Ctrl+0 / Ctrl+G / Ctrl+L | Fit text / guides / check glyphs |
| Ctrl+D / Ctrl+K | Font / Colour |
| Ctrl+B / Ctrl+I / Ctrl+U | Bold / italic / underline |
| Ctrl+plus / Ctrl+minus | Increase / decrease point size |
| Ctrl+Z / Ctrl+Y | Undo / redo specimen changes |
| Ctrl+R | Reset specimen |
| Ctrl+N / Ctrl+O | New / open |
| Ctrl+S / Ctrl+Shift+S | Save / save as |
| Ctrl+E / Ctrl+Shift+C | Export PNG / copy CSS |
| Alt+F4 | Close, also available under File |

# Using Font Lab

Run **Font-Lab.exe** on Windows with .NET Framework 4.8 or 4.8.1, or extract the portable ZIP and open **Font Lab.exe**. The app uses fonts already installed on your computer. Everything runs locally.

## Try a font

1. Type into **Sample text**, choose a preset under **Samples**, or double-click the proof to select the text for editing.
2. Search the typeface list. Press Enter for the first match, then use the arrow keys to try different families. Click a star or press Space on a selected family to mark a favourite. The star beside the search field filters the list.
3. Click the family name above the proof for the Windows Font dialog. Type a point size from 1 to 512 and press Enter. Use the style and alignment buttons to adjust the proof.
4. Click an ink or paper swatch for the Windows Colour dialog. You can also type three or six hex digits, with or without a leading #. Press Enter to apply or Escape to cancel. The arrows swap the colours. **Palettes** supplies seven pairs. Contrast is the relative luminance ratio of the two solid sRGB colours.

Choose **Samples → Original Test Font** to restore the earlier Microsoft YaHei 36 pt sample. **Reset** restores the new Georgia starting specimen. Both actions can be undone.

## Compare and inspect

- **Specimen** shows one font. **Compare** uses a shared sample, size, style and colour pair. Change the second family with **Compare with**. **Swap fonts** makes it the primary face.
- **Fit text** tries whole point sizes to fit the current window. In Compare it uses one size for both fonts. A long sample may still need scrolling at 1 pt.
- **Type scale** starts with 12, 16, 24, 32 and 48 pt rows plus the chosen size, omitting duplicates. Scroll over the proof or focus it and use the arrow keys, Page Up, Page Down, Home or End.
- **Guides** marks the font baselines. This view setting is included in the PNG when enabled.
- **Check glyphs** examines each physical font's Unicode character map. It counts each code point once and skips whitespace, controls, formatting characters and variation selectors. The report names the physical face used, including the nearest available weight or slant. A mapping alone cannot confirm shaping, ligatures or correct display of combined characters. Windows can supply missing glyphs from another font in the preview. **Preview missing characters** isolates the missing set and Ctrl+Z restores the text.

## Find fonts that cover a sample

1. Open **Multilingual.fontlab** or paste your text. Choose **Match fonts** to scan all installed families in the background. Closing the window stops an unfinished scan.
2. Search by family name or filter by **Full coverage**, **Fill gaps** or **Favourites**. **Fill gaps** ranks faces by how many of the current font's missing characters they map. Select a row for a live preview, a list of missing code points and a suggested stack.
3. **Use font** changes the primary face. **Compare** keeps the primary face and sets the selected family as its reference. Both actions can be undone.
4. **Copy stack CSS** starts with the selected family. At each step Font Lab takes the face covering the most remaining characters, breaking ties by overall coverage and then family name. It stops when all checked characters are mapped, no font helps, or six families are in the stack. The result can be longer than the smallest possible stack.

Each **+** count is the number of newly covered characters. **Save HTML report** lists them by fallback font, together with any remaining gaps. The file contains the sample and the names of **all scanned families**, even when the visible list is filtered. Check its contents before sharing it.

## Explore outlines

Open **Outlines.fontlab** and choose **Glyph map**. Type a character or a hexadecimal code such as `U+0067` in the search field and press Enter. Use Ctrl+F to return to that field. The grid supports the arrow keys, Home, End, Page Up, Page Down and the mouse wheel.

- **All mapped** shows the primary face's character map. **Sample characters** uses the same counting rules as **Check glyphs**. Compare mode adds filters for characters unique to each available face.
- **Overlay** aligns the two physical outlines at a common size and baseline. Green shows the primary and blue the reference. Solid lines mark the origin and baseline. Dashed lines mark the advance, the distance to the next glyph origin before any pair adjustment. Each glyph ID belongs to its own font.
- A dot in the grid indicates a mapped character without a visible vector outline, such as a space. A dash means neither displayed face maps it. Colour layers and bitmap artwork may be absent.
- **Copy** puts the character on the clipboard. **Insert in sample** or double-clicking a cell replaces the current selection or inserts at the caret. Ctrl+Z undoes the change. Select some text first if the sample is full.

## Set a paragraph or a type scale

Open **Reading.fontlab** and choose **Typesetting**. Clear **Auto** to set line height from 75% to 300% of the type size. Tight spacing can make lines overlap. Clear **Full** to cap the centred text column at 4–120 em. One em equals the current type size. The preview and main window reflow independently to their available widths.

Open **Modular-scale.fontlab** to explore the type scale. Choose a ratio and a 6–40 pt base to generate six steps, or enter 2–8 distinct whole sizes from 1 to 512 pt separated by spaces or commas. **Type scale** sorts the steps and adds the main point size if needed. Switch the preview back to **Specimen** or **Compare** before applying to keep that view. **Reset layout** restores native line spacing, full width and the default scale.

**Apply** commits the settings as one undoable change. Cancel leaves the document alone. On compact screens, **File** also lists the tools represented by icons.

## Adjust contrast

Click the ratio beside **Palettes**. Choose a minimum of 3:1, 4.5:1 or 7:1. The three previews show changes to ink, paper or both. An option is disabled when the fixed colour makes the target unreachable, or no change is needed. If the current pair already passes, **Soften to target** can bring the colours closer while preserving the minimum.

The tool tests the resulting 8-bit sRGB colours before rounding the displayed ratio. The ratio describes the two solid colours. Small type, fine strokes, antialiasing and an eventual background under a transparent image can all affect readability.

## Keep and share a proof

Use **File → Save** to write a versioned XML document with a `.fontlab` extension. A document records both families, point size, style, alignment, colours, sample and view mode. Open a single file through **File → Open**, by dragging it onto the window, or by passing the path to the executable. An asterisk in the title marks edits. The app prompts before replacing an edited specimen or closing it.

Version 1 specimens remain readable. Custom line height, column width or scale steps are saved in version 2, which needs Font Lab 1.1 or later. To make a version 1 copy, use **Typesetting → Reset layout → Apply** and **File → Save as**.

Samples are limited to 4,096 UTF-16 units, including line endings. Documents are limited to 64 KiB. Fonts are referenced by name. The recipient needs the same fonts for the same appearance. Favourites are separate, in `%LOCALAPPDATA%\Font Lab\favourites.txt`. Search, guides, window size and undo history stay in the current session.

**Export PNG** writes the full proof, including scrolled content, at the current window width and display density. A very wide glyph can expand the output width. Use the arrow beside the button to see output dimensions and choose 1×, 2× or 3× with paper or transparency. Higher resolutions redraw the same line breaks. Turn off guides first if you do not want them in the image. Exports over 16,384 pixels high, 32,767 pixels wide or 25 million pixels are refused before allocation.

**Export HTML** saves a standalone, script-free page with the current proof mode and an expandable CSS block. Open it in a browser to print or save to PDF. **Copy CSS** puts a `.specimen` rule for the primary font, layout and colours on the clipboard. Browser rendering and line breaks can differ from the Windows preview. Neither export embeds font files.

## Shortcuts

| Keys | Action |
| --- | --- |
| Ctrl+F / Ctrl+T | Find fonts / edit sample |
| Ctrl+1 / Ctrl+2 / Ctrl+3 | Specimen / Compare / Type scale |
| Ctrl+0 / Ctrl+G / Ctrl+L | Fit text / guides / check glyphs |
| Ctrl+M / Ctrl+Shift+G | Match fonts / glyph map |
| Ctrl+Shift+T / Ctrl+Shift+K | Typesetting / contrast |
| Ctrl+D / Ctrl+K | Font / Colour |
| Ctrl+B / Ctrl+I / Ctrl+U | Bold / italic / underline |
| Ctrl+plus / Ctrl+minus | Increase / decrease point size |
| Ctrl+Z / Ctrl+Y | Undo / redo specimen changes |
| Ctrl+R | Reset specimen |
| Ctrl+N / Ctrl+O | New / open |
| Ctrl+S / Ctrl+Shift+S | Save / save as |
| Ctrl+E / Ctrl+Shift+C | Export PNG / copy CSS |
| Ctrl+Shift+E / Ctrl+Shift+H | Export options / export HTML |
| Alt+F4 | Close, also available under File |

// Native, in-process integration tests for the dialogs, layout and exports.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Font_Lab;

static class AdvancedWorkbench
{
    internal static void Capture(Form form, string path)
    {
        using (var image = new Bitmap(form.ClientSize.Width, form.ClientSize.Height))
        {
            using (var context = Graphics.FromImage(image)) context.Clear(form.BackColor);
            foreach (Control child in form.Controls)
                if (child.Visible) child.DrawToBitmap(image, child.Bounds);
            image.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
    }

    static Form Open(Form owner, string name, Specimen doc, params object[] extra)
    {
        var type = typeof(Form1).Assembly.GetType("Font_Lab." + name, true);
        var form = (Form)Activator.CreateInstance(type, new object[] { owner, doc }.Concat(extra).ToArray());
        form.Opacity = 0;
        form.Show(owner);
        Application.DoEvents();
        Workbench.CheckBounds(form);
        return form;
    }

    static T Read<T>(Control control, string key)
    {
        return (T)control.GetType().GetProperty(key).GetValue(control, null);
    }

    static Button Action(Form form, string key)
    {
        return Workbench.Find<Button>(form, key);
    }

    internal static void CheckTools(Form owner, string[] families, string previewPath)
    {
        var doc = new Specimen { Mode = "compare", Sample = "gQjÁ \U0001F680" };
        var source = doc.Copy();
        using (var map = Open(owner, "AtlasDialog", doc, 1))
        {
            var query = Workbench.Find<TextBox>(map, "lookup");
            var filter = Workbench.Find<ComboBox>(map, "scope");
            var overlay = Workbench.Find<CheckBox>(map, "overlay");
            var grid = Workbench.Find<Control>(map, "grid");
            Workbench.Require(overlay.Checked && filter.Items.Count == 4, "Compare glyph controls");
            Workbench.Require(Read<string>(map, "Character") == "g", "Initial sample selection");
            if (previewPath != null) Capture(map, Path.Combine(Path.GetDirectoryName(previewPath), "Glyph-map.png"));
            int start = Read<int>(grid, "PageStart");
            Action(map, "next").PerformClick();
            Workbench.Require(Read<int>(grid, "PageStart") > start, "Next page");
            Action(map, "previous").PerformClick();
            Workbench.Require(Read<int>(grid, "PageStart") == start, "Previous page");
            overlay.Checked = false;
            filter.SelectedIndex = 2;
            int onlyFirst = Read<int>(grid, "Count");
            filter.SelectedIndex = 3;
            Workbench.Require(onlyFirst + Read<int>(grid, "Count") > 0, "Compare differences");
            query.Text = "U+0067";
            Action(map, "go").PerformClick();
            Workbench.Require(Read<string>(map, "Character") == "g" && filter.SelectedIndex == 0, "Jump from filtered view");
            filter.SelectedIndex = 1;
            Workbench.Require(Read<int>(grid, "Count") == 5, "Distinct sample glyphs");
            query.Text = "U+1F680";
            Action(map, "go").PerformClick();
            Workbench.Require(Read<string>(map, "Character") == "\U0001F680" &&
                !Action(map, "insert").Enabled && Action(map, "copy").Enabled, "Surrogate insertion boundary");
            query.Text = "U+D800";
            Action(map, "go").PerformClick();
            Workbench.Require(Read<string>(map, "Character") == "\U0001F680", "Invalid jump changed selection");
            map.Close();
        }
        using (var map = Open(owner, "AtlasDialog", new Specimen { Family = "Font Lab Missing Family", Sample = "A" }, 1))
        {
            Workbench.Require(Read<string>(map, "Character") == "A" && Action(map, "insert").Enabled,
                "Uninstalled family should still expose the sample");
            map.Close();
        }
        using (var type = Open(owner, "TypesetDialog", doc, true))
        {
            Workbench.Find<CheckBox>(type, "natural").Checked = false;
            Workbench.Find<CheckBox>(type, "fullWidth").Checked = false;
            Workbench.Find<NumericUpDown>(type, "leading").Value = 155;
            Workbench.Find<NumericUpDown>(type, "measure").Value = 24;
            Workbench.Find<ComboBox>(type, "preset").SelectedIndex = 2;
            Workbench.Find<NumericUpDown>(type, "baseSize").Value = 14;
            var sample = Read<Specimen>(type, "Result");
            Workbench.Require(sample.LineHeight == 155 && sample.ColumnWidth == 24 &&
                sample.Mode == "scale" && sample.ScaleSteps == Specimen.ModularScale(14, 1.25), "Preset and layout");
            var steps = Workbench.Find<TextBox>(type, "steps");
            steps.Text = "12 12";
            Workbench.Require(!Action(type, "apply").Enabled, "Rejected steps");
            steps.Text = "21, 10, 12";
            Workbench.Require(Action(type, "apply").Enabled && sample.ScaleSteps == "10 12 21", "Custom steps");
            Action(type, "defaults").PerformClick();
            Workbench.Require(!sample.HasCustomLayout(), "Reset layout");
            type.Close();
        }
        using (var contrast = Open(owner, "ContrastDialog", doc))
        {
            Workbench.Require(!Action(contrast, "ink").Enabled, "Already passes");
            Workbench.Find<CheckBox>(contrast, "soften").Checked = true;
            Action(contrast, "ink").PerformClick();
            var result = Read<Specimen>(contrast, "Result");
            Workbench.Require(result.Contrast() >= 4.5 && result.Contrast() < doc.Contrast() &&
                result.Paper.ToArgb() == doc.Paper.ToArgb(), "Soften only the ink");
            contrast.Close();
        }
        using (var contrast = Open(owner, "ContrastDialog", new Specimen { Ink = Color.Gray, Paper = Color.Gray }))
        {
            Workbench.Find<ComboBox>(contrast, "target").SelectedIndex = 2;
            Workbench.Require(!Action(contrast, "ink").Enabled && !Action(contrast, "paper").Enabled &&
                Action(contrast, "both").Enabled, "Unreachable locked colours");
            Action(contrast, "both").PerformClick();
            Workbench.Require(Read<Specimen>(contrast, "Result").Contrast() >= 7, "Two-colour adjustment");
            contrast.Close();
        }
        Workbench.Require(source.SameAs(doc), "A tool modified its input document");
        Console.WriteLine("PASS: page navigation, scope, jump, insertion limit, live typesetting and contrast controls");

        var stars = new HashSet<string> { "Georgia" };
        var multi = new Specimen { Family = "Arial", Size = 21, Sample = "Café • Αθήνα • Привет • مرحبا\r\n你好 • こんにちは • 안녕하세요" };
        using (var match = Open(owner, "MatchDialog", multi, families, stars))
        {
            var rows = Workbench.Find<ListBox>(match, "matches");
            var limit = Stopwatch.StartNew();
            while (rows.Items.Count == 0 && limit.Elapsed.TotalSeconds < 30)
            {
                Thread.Sleep(10);
                Application.DoEvents();
            }
            Workbench.Require(rows.Items.Count == families.Length && ((FontMatch)rows.SelectedItem).Family == "Arial",
                "Background scan and selected primary");
            var gapList = Workbench.Find<TextBox>(match, "gaps").Text;
            foreach (int code in ((FontMatch)rows.SelectedItem).Gaps)
                Workbench.Require(gapList.Contains("U+" + code.ToString("X4")), "Missing code point label");
            if (previewPath != null) Capture(match, Path.Combine(Path.GetDirectoryName(previewPath), "Font-matches.png"));
            var filter = Workbench.Find<ComboBox>(match, "filter");
            filter.SelectedIndex = 1;
            Workbench.Require(rows.Items.Cast<FontMatch>().All(row => row.Gaps.Count == 0), "Full coverage filter");
            filter.SelectedIndex = 2;
            var primary = GlyphCheck.Inspect("Arial", multi.Style, multi.Sample);
            Workbench.Require(rows.Items.Cast<FontMatch>().All(row => row.AddsTo(primary.Missing) > 0), "Fill gaps filter");
            filter.SelectedIndex = 3;
            Workbench.Require(rows.Items.Count == 1 && ((FontMatch)rows.SelectedItem).Family == "Georgia", "Favourites filter");
            var query = Workbench.Find<TextBox>(match, "query");
            query.Text = "Unknown FontLab 110";
            Workbench.Require(rows.Items.Count == 0 && !Action(match, "use").Enabled &&
                !Action(match, "copyStack").Enabled && !Action(match, "report").Enabled, "Empty match state");
            query.Text = "GeOrg";
            Action(match, "pair").PerformClick();
            var comparison = Read<Specimen>(match, "Result");
            Workbench.Require(comparison.Mode == "compare" && comparison.Family == "Arial" &&
                comparison.Reference == "Georgia" && multi.Mode == "single", "Compare from scan");
            match.Close();
        }
        using (var match = Open(owner, "MatchDialog", multi, families, stars))
            match.Close();
        Application.DoEvents();
        Console.WriteLine("PASS: background scan, all filters, empty states, comparison and early close");
    }

    internal static void CheckDocument(Form owner)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".fontlab");
        try
        {
            var doc = new Specimen { Family = "aRIaL", Reference = "gEOrgIA", Mode = "compare",
                LineHeight = 153, ColumnWidth = 23, ScaleSteps = "14 21 32", Sample = "Reading type" };
            doc.Save(path);
            var data = new DataObject(DataFormats.FileDrop, new[] { path });
            var drag = new DragEventArgs(data, 0, 0, 0, DragDropEffects.Copy, DragDropEffects.Copy);
            typeof(Control).GetMethod("OnDragDrop", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(owner, new object[] { drag });
            var library = Workbench.Find<TypefaceList>(owner, "families");
            var reference = Workbench.Find<ComboBox>(owner, "reference");
            Workbench.Require((string)library.SelectedItem == "Arial" && reference.Text == "Georgia" &&
                !Action(owner, "font").Text.Contains("missing"), "Installed family case on drag and drop");
            Workbench.Require(Workbench.Find<TextBox>(owner, "sample").Text == doc.Sample, "Loading custom layout");
            owner.MinimumSize = Size.Empty;
            using (var context = owner.CreateGraphics())
                owner.ClientSize = new Size((int)(900 * context.DpiX / 96), (int)(448 * context.DpiY / 96));
            Workbench.CheckBounds(owner);
            var proof = Workbench.Find<ProofCanvas>(owner, "Proof");
            Workbench.Require(proof.Height >= 40 && Action(owner, "contrast").Text.EndsWith(":1"), "Short viewport");
            var sheet = proof.OutputSize(1);
            Action(owner, "reset").PerformClick();
            Workbench.Require(owner.Text.StartsWith("*"), "Layout reset should mark a saved document dirty");
            Action(owner, "undo").PerformClick();
            Workbench.Require(!owner.Text.StartsWith("*") && proof.OutputSize(1) == sheet && reference.Visible,
                "Undo lost the saved layout");
            Console.WriteLine("PASS: v2 drag and drop, mixed-case family names, short screens and undoable saved layout");
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    static Rectangle InkBounds(Bitmap image, Color paper)
    {
        int left = image.Width, top = image.Height, right = -1, bottom = -1;
        int background = paper.ToArgb();
        var data = image.LockBits(new Rectangle(Point.Empty, image.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            int[] row = new int[image.Width];
            for (int y = 0; y < image.Height; ++y)
            {
                Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), row, 0, row.Length);
                for (int x = 0; x < row.Length; ++x)
                {
                    if (((uint)row[x] >> 24) < 64 || row[x] == background) continue;
                    left = Math.Min(left, x);
                    right = Math.Max(right, x);
                    top = Math.Min(top, y);
                    bottom = Math.Max(bottom, y);
                }
            }
        }
        finally { image.UnlockBits(data); }
        Workbench.Require(right > left && bottom > top, "No ink");
        return Rectangle.FromLTRB(left, top, right + 1, bottom + 1);
    }

    static void CheckFit(ProofCanvas proof)
    {
        proof.Size = new Size(850, 520);
        string[] samples = { "High contrast", new Specimen().Sample, "Longer line\r\n\r\nOne more", "W",
            string.Concat(Enumerable.Repeat("AVATAR café αβγ 你好 ", 173)), new string('W', Specimen.MaxSampleLength) };
        foreach (var text in samples)
        foreach (var mode in new[] { "single", "compare" })
        foreach (var custom in new[] { false, true })
        {
            var trial = new Specimen { Sample = text, Mode = mode, Size = 14,
                LineHeight = custom ? 145 : 0, ColumnWidth = custom ? 22 : 0 };
            proof.UpdateProof(trial, true);
            var before = proof.OutputSize(1);
            var chosen = proof.FitSize();
            Workbench.Require(before == proof.OutputSize(1), "Fitting changed the displayed sheet");
            // Use complete, displayed layouts as the reference for early termination.
            int low = 1, high = 512;
            while (low < high)
            {
                int points = (low + high + 1) / 2;
                trial.Size = points;
                proof.UpdateProof(trial, true);
                if (proof.AutoScrollMinSize.IsEmpty) low = points;
                else high = points - 1;
            }
            Workbench.Require(low == chosen, "Optimised fit differed from full layout: " + low + " vs " + chosen);
        }
        Console.WriteLine("PASS: 24 fits matched full layouts, including long mixed scripts and 4096 characters");
    }

    internal static void CheckExports(string path)
    {
        using (var proof = new ProofCanvas { Size = new Size(408, 245) })
        {
            proof.CreateControl();
            var doc = new Specimen { Size = 18, Family = "Arial", Sample = "HI\r\nHI",
                ColumnWidth = 6, LineHeight = 125, Alignment = "center" };
            proof.UpdateProof(doc, false);
            var native = proof.OutputSize(1);
            float dpi;
            using (var context = proof.CreateGraphics()) dpi = context.DpiY;
            proof.ExportPng(path);
            Rectangle original;
            using (var output = new Bitmap(path))
            {
                Workbench.Require(output.GetPixel(0, 0).ToArgb() == doc.Paper.ToArgb(), "Opaque corner");
                original = InkBounds(output, doc.Paper);
            }
            for (int scale = 1; scale <= 3; ++scale)
            {
                proof.ExportPng(path, scale, true);
                using (var output = new Bitmap(path))
                {
                    Workbench.Require(output.Size == new Size(native.Width * scale, native.Height * scale) &&
                        Math.Abs(output.HorizontalResolution - dpi * scale) < 0.1, "Export size or density");
                    Workbench.Require(output.GetPixel(0, 0).A == 0, "Transparent corner");
                    var ink = InkBounds(output, doc.Paper);
                    Workbench.Require(Math.Abs(ink.Left / (double)scale - original.Left) < 3 &&
                        Math.Abs(ink.Top / (double)scale - original.Top) < 3 &&
                        Math.Abs(ink.Right / (double)scale - original.Right) < 3 &&
                        Math.Abs(ink.Bottom / (double)scale - original.Bottom) < 3, "Scaled glyph bounds " + ink + " vs " + original);
                }
            }
            doc.LineHeight = 200;
            proof.UpdateProof(doc, false);
            proof.ExportPng(path, 1, true);
            using (var output = new Bitmap(path))
            {
                var ink = InkBounds(output, doc.Paper);
                Workbench.Require(Math.Abs(ink.Height - original.Height - 0.75 * doc.Size * dpi / 72) < 3,
                    "Custom baseline advance");
            }
            doc.Sample = "Sentence for a multi-line column. More text to force line wrapping.";
            proof.UpdateProof(doc, false);
            int narrow = proof.OutputSize(1).Height;
            doc.ColumnWidth = 0;
            proof.UpdateProof(doc, false);
            Workbench.Require(proof.OutputSize(1).Height < narrow, "Column width did not change line wrapping");
            doc.Size = proof.FitSize();
            proof.UpdateProof(doc, false);
            Workbench.Require(!proof.VerticalScroll.Visible && !proof.HorizontalScroll.Visible, "Fit with custom leading");
            var previous = File.ReadAllBytes(path);
            doc.Sample = new string('\n', 140);
            doc.Size = 32;
            proof.UpdateProof(doc, false);
            bool refused = false;
            try { proof.ExportPng(path, 3, true); }
            catch (InvalidOperationException) { refused = true; }
            Workbench.Require(refused && File.ReadAllBytes(path).SequenceEqual(previous), "Oversized output changed the file");
            Console.WriteLine("PASS: 1x/2x/3x transparency, dimensions, density, ink bounds, custom columns, baseline advance and fit");
            CheckFit(proof);
        }
    }
}

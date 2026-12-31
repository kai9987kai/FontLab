// In-process regression tests against the built VB application. No input injection.
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Font_Lab;

static class Workbench
{
    static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    static T Find<T>(Control host, string key) where T : Control
    {
        return (T)host.Controls.Find(key, true).Single();
    }

    static void CheckBounds(Control root)
    {
        foreach (Control child in root.Controls)
        {
            if (!child.Visible) continue;
            Require(root.ClientRectangle.Contains(child.Bounds), "Out of bounds: " + child.Name + " " + child.Bounds);
            CheckBounds(child);
        }
    }

    static void CheckEditor(string previewPath)
    {
        using (var form = new Form1 { ShowInTaskbar = false, Opacity = 0 })
        {
            form.Show();
            Action<string> click = key => Find<Button>(form, key).PerformClick();
            var search = Find<TextBox>(form, "search");
            var sample = Find<TextBox>(form, "sample");
            var library = Find<TypefaceList>(form, "families");
            var face = Find<Button>(form, "font");
            var size = Find<TextBox>(form, "size");
            var reference = Find<ComboBox>(form, "reference");
            var proof = Find<ProofCanvas>(form, "Proof");
            var initial = new Specimen();
            Require(form.Text == "Font Lab" && form.Icon != null && sample.Text == initial.Sample, "Startup");
            Require(library.Items.Count > 0 && face.Text == initial.Family, "Installed font list");
            CheckBounds(form);
            if (previewPath != null)
            {
                using (var image = new Bitmap(form.ClientSize.Width, form.ClientSize.Height))
                {
                    using (var context = Graphics.FromImage(image)) context.Clear(form.BackColor);
                    foreach (Control child in form.Controls)
                        if (child.Visible) child.DrawToBitmap(image, child.Bounds);
                    image.Save(previewPath, System.Drawing.Imaging.ImageFormat.Png);
                }
            }
            search.Text = "font-lab-nonexistent-family-xyz";
            Require(library.Items.Count == 0 && face.Text == initial.Family, "Empty search mutated the font");
            search.Text = "aRiAl";
            library.SelectedItem = "Arial";
            Require(face.Text == "Arial", "Selecting filtered face");
            click("clear");
            sample.Text = "Test Font";
            click("undo");
            Require(sample.Text == initial.Sample && face.Text == "Arial", "Undo");
            click("redo");
            Require(sample.Text == "Test Font", "Redo");
            click("compare");
            reference.SelectedItem = "Georgia";
            click("swapFaces");
            Require(face.Text == "Georgia" && reference.Text == "Arial", "Swap comparison");
            var original = Find<TextBox>(form, "inkCode").Text;
            click("swap");
            Require(Find<TextBox>(form, "paperCode").Text == original, "Swap colours");
            click("bold");
            click("italic");
            click("underline");
            click("strike");
            click("center");
            click("right");
            click("guides");
            click("fit");
            Require(!proof.VerticalScroll.Visible && !proof.HorizontalScroll.Visible,
                "Fit both at " + size.Text + " pt. Proof " + proof.Size + " client " + proof.ClientSize + " sheet " + proof.AutoScrollMinSize);
            form.Size = form.MinimumSize;
            CheckBounds(form);
            click("scale");
            Require(!reference.Visible && proof.VerticalScroll.Visible, "Scale view");
            CheckBounds(form);
            click("single");
            click("reset");
            Require(form.Text == "Font Lab" && size.Text == initial.Size.ToString(), "Reset");
            click("undo");
            Require(form.Text.StartsWith("*"), "Undoable reset");
            click("redo");
            Require(form.Text == "Font Lab", "Clear dirty marker");
            form.Close();
            Require(form.IsDisposed, "Clean close");
            Console.WriteLine("PASS: startup, search, editing, history, modes, styles, swap, fit, minimum layout, close");
        }
    }

    static void CheckProof(string path)
    {
        using (var proof = new ProofCanvas { Size = new Size(720, 310) })
        {
            proof.CreateControl();
            var doc = new Specimen { Mode = "scale", Alignment = "center" };
            proof.UpdateProof(doc, true);
            proof.AutoScrollPosition = new Point(0, 230);
            proof.ExportPng(path);
            using (var output = new Bitmap(path))
            using (var view = new Bitmap(proof.Width, proof.Height))
            {
                proof.DrawToBitmap(view, proof.ClientRectangle);
                var offset = -proof.AutoScrollPosition.Y;
                Require(offset > 0 && output.Height >= offset + proof.ClientSize.Height, "Full PNG height");
                int nonBlank = 0;
                for (int y = 0; y < proof.ClientSize.Height; ++y)
                for (int x = 0; x < proof.ClientSize.Width; ++x)
                {
                    int actual = view.GetPixel(x,y).ToArgb();
                    if (actual != doc.Paper.ToArgb()) ++nonBlank;
                    Require(actual == output.GetPixel(x,y+offset).ToArgb(), "Scrolled proof differs from PNG");
                }
                Require(nonBlank > 300, "Blank export");
                Console.WriteLine("PASS: {0} scrolled preview pixels match the full PNG", proof.ClientSize.Width * proof.ClientSize.Height);
            }

            doc.Mode = "single";
            doc.Sample = "W";
            doc.Size = 512;
            proof.Size = new Size(300, 250);
            proof.UpdateProof(doc, false);
            proof.ExportPng(path);
            using (var output = new Bitmap(path))
            {
                Require(output.Width > proof.Width && proof.HorizontalScroll.Visible, "Oversized glyph width");
                for (int y = 0; y < output.Height; ++y)
                    Require(output.GetPixel(output.Width-1, y).ToArgb() == doc.Paper.ToArgb(), "Right edge clipped");
            }

            doc.Sample = new string('W', Specimen.MaxSampleLength);
            proof.UpdateProof(doc, false);
            bool refused = false;
            try { proof.ExportPng(path); }
            catch (InvalidOperationException) { refused = true; }
            Require(refused, "Oversized export must be refused");
            doc.Mode = "compare";
            doc.Sample = "A\tB\r\n\r\nCafé Ελληνικά 漢字 \U0001F680";
            doc.Size = 22;
            doc.Reference = "Font Lab Nonexistent";
            proof.UpdateProof(doc, true);
            proof.ExportPng(path);
            Console.WriteLine("PASS: oversized glyphs, export limit, Unicode, missing family fallback");
        }
    }

    [STAThread]
    static int Main(string[] args)
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".png");
        try
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            CheckEditor(args.Length == 2 && args[0] == "--preview" ? args[1] : null);
            CheckProof(path);
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}

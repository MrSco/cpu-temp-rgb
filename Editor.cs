using System.Runtime.InteropServices;
using System.Drawing.Drawing2D;
class Strip : Control
{
    public Strip() { DoubleBuffered = true; Cursor = Cursors.Hand; }
}
class Editor : Form
{
    readonly App app;
    Profile p => app.P;
    static readonly Color bg = Color.FromArgb(17, 21, 30), card = Color.FromArgb(34, 41, 55), muted = Color.FromArgb(161, 177, 201), mint = Color.FromArgb(98, 235, 195);
    Label status, temp, reading, position;
    Button edit, remove, add;
    Strip bar, slider;
    NumericUpDown low, high, at;
    int selected = 1;
    bool busy, drag;
    double? test;
    T Put<T>(T c, int x, int y, int w, int h) where T : Control
    {
        c.SetBounds(x, y, w, h); Controls.Add(c); return c;
    }
    Label TextAt(string s, int x, int y, int w, int size = 10, Color? ink = null, int h = 28) =>
        Put(new Label { Text = s, Font = new Font("Segoe UI", size, size >= 13 ? FontStyle.Bold : FontStyle.Regular), ForeColor = ink ?? muted, TextAlign = ContentAlignment.MiddleLeft }, x, y, w, h);
    Button Btn(string s, int x, int y, int w, Action click)
    {
        var b = Put(new Button { Text = s, FlatStyle = FlatStyle.Flat, BackColor = card, Cursor = Cursors.Hand }, x, y, w, 36);
        b.FlatAppearance.BorderSize = 0; b.Click += (_, _) => click(); return b;
    }
    NumericUpDown Num(int x, int y, int min, int max, int val, Action<int> change, int step = 1)
    {
        var n = Put(new NumericUpDown { Minimum = min, Maximum = max, Value = val, Increment = step, BackColor = card, ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 12) }, x, y, 115, 32);
        n.ValueChanged += (_, _) => { if (!busy) { change((int)n.Value); app.Changed(); } }; return n;
    }
    public Editor(App a)
    {
        app = a; Text = "CPU Temp RGB"; BackColor = bg; ForeColor = Color.White;
        Font = new Font("Segoe UI", 10); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen; AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(600, 632);
        TextAt("CPU Temp RGB", 28, 16, 350, 19, Color.White, 42);
        status = TextAt("", 30, 58, 365);
        temp = TextAt("", 400, 14, 170, 24, mint, 62); temp.TextAlign = ContentAlignment.MiddleRight;
        TextAt("Min  °C", 30, 101, 115); TextAt("Max  °C", 170, 101, 115);
        TextAt("Smoothing  %", 310, 101, 130); TextAt("Update  ms", 450, 101, 125);
        low = Num(30, 132, 0, p.Max - 1, p.Min, v => { p.Min = v; high.Minimum = v + 1; });
        high = Num(170, 132, p.Min + 1, 125, p.Max, v => { p.Max = v; low.Maximum = v - 1; });
        Num(310, 132, 0, 95, p.Smooth, v => p.Smooth = v, 5);
        Num(450, 132, 250, 10000, p.Interval, v => p.Interval = v, 250);
        TextAt("Gradient", 30, 194, 135, 14, Color.White, 36);
        string[] names = ["Green → Red", "Blue → Green → Red", "Cool → Hot"];
        int[] xs = [166, 289, 457, 578];
        for (int i = 0; i < 3; i++) { int j = i; Btn(names[i], xs[i], 194, xs[i + 1] - xs[i] - 8, () => { p.Stops = Profile.Preset(j); SelectStop(1); app.Changed(); }); }
        bar = Put(new Strip(), 18, 242, 564, 68);
        bar.Paint += (_, e) => DrawBar(e.Graphics);
        bar.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            int i = p.Stops.FindIndex(s => Math.Abs(X(s.At / 100d) - e.X) <= S(11));
            if (i >= 0) { SelectStop(i); drag = true; }
        };
        bar.MouseMove += (_, e) => { if (drag && at.Enabled) at.Value = Math.Clamp((decimal)Math.Round(F(e.X) * 100), at.Minimum, at.Maximum); };
        bar.MouseUp += (_, _) => drag = false; bar.MouseCaptureChanged += (_, _) => drag = false;
        bar.DoubleClick += (_, _) => Pick();
        edit = Btn("", 30, 318, 130, Pick);
        at = Num(177, 321, 0, 100, 50, v => { p.Stops[selected] = p.Stops[selected] with { At = v }; SelectStop(selected); });
        position = TextAt("", 299, 320, 96);
        add = Btn("+ Stop", 396, 318, 78, () =>
        {
            var pair = p.Stops.Zip(p.Stops.Skip(1)).MaxBy(z => z.Second.At - z.First.At);
            int mid = (pair.First.At + pair.Second.At) / 2, i = p.Stops.IndexOf(pair.Second);
            p.Stops.Insert(i, new Stop(mid, p.Shade(mid / 100d).ToArgb() & 0xffffff)); SelectStop(i); app.Changed();
        });
        remove = Btn("Remove", 482, 318, 88, () => { p.Stops.RemoveAt(selected); SelectStop(selected - 1); app.Changed(); });
        TextAt("Drag a stop to move it. Click the color swatch to change its color.", 30, 360, 540);
        TextAt("Preview", 30, 402, 185, 14, Color.White, 37);
        reading = TextAt("", 218, 402, 352, 12, mint, 37); reading.TextAlign = ContentAlignment.MiddleRight;
        slider = Put(new Strip(), 18, 440, 564, 42);
        slider.Paint += (_, e) =>
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            float x = X(p.Fraction(app.Value ?? p.Min));
            using var pen = new Pen(card, S(7)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(pen, X(0), S(21), X(1), S(21)); pen.Color = mint;
            g.DrawLine(pen, X(0), S(21), x, S(21));
            g.FillEllipse(Brushes.White, x - S(10), S(11), S(20), S(20));
        };
        slider.MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) { slider.Capture = true; Preview(e.X); } };
        slider.MouseMove += (_, e) => { if (test != null) Preview(e.X); };
        slider.MouseUp += (_, _) => End(); slider.MouseCaptureChanged += (_, _) => End();
        Deactivate += (_, _) => End(); FormClosing += (_, _) => End();
        TextAt("Hold and drag to test the lights. Release to follow the CPU again.", 30, 483, 545);
        var logitech = Put(new CheckBox { Text = "Logitech keyboard && mouse", Checked = p.Logitech }, 30, 514, 270, 30);
        var msi = Put(new CheckBox { Text = "MSI motherboard && case", Checked = p.Msi, Enabled = app.Supported }, 310, 514, 265, 30);
        logitech.CheckedChanged += (_, _) => { p.Logitech = logitech.Checked; app.OutputsChanged(); };
        msi.CheckedChanged += (_, _) => { p.Msi = msi.Checked; app.OutputsChanged(); };
        TextAt(app.Supported ? "Stop MSI Center services before enabling MSI." : "MSI output requires a supported motherboard.", 30, 544, 550, 9);
        TextAt("Changes save automatically", 30, 586, 435, 9, mint);
        Btn("Done", 484, 580, 86, Close);
        if (DeviceDpi != 96) Scale(new SizeF(DeviceDpi / 96f, DeviceDpi / 96f));
        SelectStop(1); Sync();
    }
    [DllImport("dwmapi")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int len);
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); int one = 1; DwmSetWindowAttribute(Handle, 20, ref one, 4); }
    float S(float n) => n * bar.Width / 564;
    float X(double f) => S(12 + 540 * (float)f);
    double F(float x) => Math.Clamp((x - S(12)) / S(540), 0, 1);
    void Preview(float x) { test = p.Min + F(x) * (p.Max - p.Min); app.Preview(test); }
    void End() { test = null; app.Preview(null); }
    void Pick()
    {
        using var dlg = new ColorDialog { Color = p.Stops[selected].Ink, FullOpen = true };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        p.Stops[selected] = p.Stops[selected] with { Rgb = dlg.Color.ToArgb() & 0xffffff }; SelectStop(selected); app.Changed();
    }
    void SelectStop(int i)
    {
        selected = i; busy = true; var s = p.Stops[i];
        edit.BackColor = s.Ink; edit.ForeColor = s.Ink.GetBrightness() > .6 || s.Ink.G > 150 ? Color.Black : Color.White;
        edit.Text = $"#{s.Rgb:X6}   ▾";
        remove.Enabled = at.Enabled = i > 0 && i < p.Stops.Count - 1; add.Enabled = p.Stops.Count < 12;
        at.Minimum = 0; at.Maximum = 100; at.Value = s.At;
        if (at.Enabled) { at.Minimum = p.Stops[i - 1].At + 1; at.Maximum = p.Stops[i + 1].At - 1; }
        busy = false; bar.Invalidate(); Sync();
    }
    public void Sync()
    {
        var t = app.Value;
        temp.Text = t.HasValue ? $"{t:F1} °C" : "— °C";
        status.Text = app.Status;
        reading.Text = (test == null ? "Live" : "Testing") + (t.HasValue ? $"   ·   #{p.Shade(p.Fraction(t.Value)).ToArgb() & 0xffffff:X6}" : "");
        position.Text = $"%   {p.Min + (p.Max - p.Min) * p.Stops[selected].At / 100d:F1}°";
        bar.Invalidate(); slider.Invalidate();
    }
    void DrawBar(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new RectangleF(X(0), S(15), S(540), S(25));
        using var b = new LinearGradientBrush(r, Color.Black, Color.White, 0f);
        b.InterpolationColors = new ColorBlend { Colors = p.Stops.Select(s => s.Ink).ToArray(), Positions = p.Stops.Select(s => s.At / 100f).ToArray() };
        g.FillRectangle(b, r);
        if (app.Value is double v)
        {
            float x = X(p.Fraction(v));
            using var pen = new Pen(Color.Black, S(5)); g.DrawLine(pen, x, S(10), x, S(42));
            pen.Width = S(2); pen.Color = Color.White; g.DrawLine(pen, x, S(9), x, S(42));
        }
        foreach (var s in p.Stops)
        {
            var x = X(s.At / 100d); using var brush = new SolidBrush(s.Ink);
            g.FillEllipse(s == p.Stops[selected] ? Brushes.White : Brushes.DimGray, x - S(10), S(43), S(20), S(20));
            g.FillEllipse(brush, x - S(7), S(46), S(14), S(14));
        }
    }
}


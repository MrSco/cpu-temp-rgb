using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using LibreHardwareMonitor.Hardware;
using Timer = System.Windows.Forms.Timer;

record Stop(int At, int Rgb)
{
    public Color Ink => Color.FromArgb(Rgb | unchecked((int)0xff000000));
}
class Profile
{
    public bool Logitech { get; set; } = true;
    public bool Msi { get; set; } = false;
    public int Min { get; set; } = 40;
    public int Max { get; set; } = 95;
    public int Interval { get; set; } = 1000;
    public int Smooth { get; set; } = 70;
    public List<Stop> Stops { get; set; } = Preset(0);
    public static List<Stop> Preset(int i) => i switch
    {
        1 => [new(0, 0x0066ff), new(50, 0x00ff00), new(100, 0xff0000)],
        2 => [new(0, 0x00eaff), new(35, 0x495aff), new(65, 0xe11aff), new(85, 0xff5733), new(100, 0xff1500)],
        _ => [new(0, 0x00ff00), new(50, 0xffff00), new(100, 0xff0000)]
    };
    public double Fraction(double t) => Math.Clamp((t - Min) / (Max - Min), 0, 1);
    public Color Shade(double f)
    {
        var a = Stops[0];
        foreach (var b in Stops.Skip(1))
        {
            if (f * 100 <= b.At)
            {
                double k = (100 * f - a.At) / (b.At - a.At);
                int Mix(int x, int y) => (int)Math.Round(x + (y - x) * k);
                return Color.FromArgb(Mix(a.Ink.R, b.Ink.R), Mix(a.Ink.G, b.Ink.G), Mix(a.Ink.B, b.Ink.B));
            }
            a = b;
        }
        return a.Ink;
    }
    const string FileName = "settings.json";
    public static Profile Load()
    {
        if (File.Exists(FileName)) try
            {
                var p = JsonSerializer.Deserialize<Profile>(File.ReadAllText(FileName));
                if (p.Min >= 0 && p.Max <= 125 && p.Min < p.Max && p.Interval is >= 250 and <= 10000 &&
                   p.Smooth is >= 0 and <= 95 && p.Stops.Count is >= 2 and <= 12 && p.Stops[0].At == 0 &&
                   p.Stops[^1].At == 100 && p.Stops.Zip(p.Stops.Skip(1)).All(x => x.First.At < x.Second.At))
                {
                    App.Log($"Loaded {p.Min}-{p.Max} C, {p.Stops.Count} stops, {p.Interval} ms");
                    return p;
                }
                throw new InvalidDataException();
            }
            catch (Exception e) { App.Log("Invalid settings " + e.Message); File.Copy(FileName, FileName + ".bad", true); }
        var defaults = new Profile(); defaults.Save(); return defaults;
    }
    public void Save()
    {
        File.WriteAllText(FileName + ".tmp", JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true, IgnoreReadOnlyProperties = true }));
        File.Move(FileName + ".tmp", FileName, true);
    }
}
static class Startup
{
    static dynamic Folder()
    {
        dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
        s.Connect(); return s.GetFolder(@"\");
    }
    const string Name = "CpuTempRgb";
    public static bool Enabled()
    {
        try { return Folder().GetTask(Name).Enabled; } catch (FileNotFoundException) { return false; }
    }
    public static void Set(bool enable)
    {
        dynamic folder = Folder();
        if (!enable) { folder.DeleteTask(Name, 0); return; }

        dynamic svc = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
        svc.Connect(); dynamic t = svc.NewTask(0);
        string user = System.Security.Principal.WindowsIdentity.GetCurrent().Name;
        t.Principal.UserId = user; t.Principal.LogonType = 3; t.Principal.RunLevel = 1;
        t.Triggers.Create(9).UserId = user;
        t.Settings.ExecutionTimeLimit = "PT0S"; t.Settings.DisallowStartIfOnBatteries = false;
        t.Settings.StopIfGoingOnBatteries = false; t.Settings.MultipleInstances = 2;
        dynamic a = t.Actions.Create(0); a.Path = Environment.ProcessPath; a.WorkingDirectory = AppContext.BaseDirectory;
        folder.RegisterTaskDefinition(Name, t, 6, user, null, 3, null);
    }
}
static class Led
{
    const string Dll = @"C:\Program Files\LGHUB\sdks\sdk_legacy_led_x64.dll";
    [DllImport(Dll, CharSet = CharSet.Unicode, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool LogiLedInitWithName(string name);
    [DllImport(Dll)]
    [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool LogiLedSetTargetDevice(int d);
    [DllImport(Dll)]
    [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool LogiLedSetLighting(int r, int g, int b);
    [DllImport(Dll)] public static extern void LogiLedShutdown();
}
static class GHub
{
    const string TrayExe = @"C:\Program Files\LGHUB\system_tray\lghub_system_tray.exe";
    public static bool Installed => File.Exists(TrayExe);
    // Runs the same command G HUB registers for logon; its tray starts and supervises the agent.
    // This app is elevated, so ask the desktop shell to launch it with the user's normal rights.
    public static void Start()
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
        int hwnd = 0;
        dynamic desktop = shell.Windows().FindWindowSW(0, 0, 8, ref hwnd, 1);
        if (desktop == null) throw new InvalidOperationException("Desktop shell unavailable");
        desktop.Document.Application.ShellExecute(TrayExe, "--minimized");
    }
}
class App : ApplicationContext
{
    [STAThread]
    static void Main()
    {
        Directory.SetCurrentDirectory(AppContext.BaseDirectory);
        using var mutex = new Mutex(true, @"Local\CpuTempRgb.Tray", out bool first);
        if (!first) return;
        ApplicationConfiguration.Initialize();
        Application.ThreadException += (_, e) => Log(e.Exception.ToString());
        try { using var app = new App(); Application.Run(app); }
        catch (Exception e) { Log(e.ToString()); Environment.ExitCode = 1; }
    }
    static readonly object logLock = new();
    public static void Log(string msg)
    {
        lock (logLock)
            try
            {
                const string path = "tray.log";
                if (File.Exists(path) && new FileInfo(path).Length > 262144) File.Move(path, path + ".1", true);
                File.AppendAllText(path, $"{DateTime.Now:s} {msg}\r\n");
            }
            catch { }
    }
    public readonly Profile P = Profile.Load();
    Computer pc; IHardware cpu; Process agent;
    readonly NotifyIcon tray = new() { Icon = SystemIcons.Application, Text = "CPU RGB · Starting" };
    readonly Timer poll = new(), save = new() { Interval = 300 }, warm = new() { Interval = 1050 };
    Editor editor;
    bool paused, ready, initialized;
    double? raw, filtered, preview;
    Color? sent;
    long retry, readAfter, restartAfter, missingSince, startedAt;
    int initFailures, starts;
    string badge;
    Icon icon;
    public double? Value => preview ?? filtered;
    readonly BoardOutput board = new();
    public readonly bool Supported = BoardOutput.Supported;
    public string Status
    {
        get
        {
            string logitech = !P.Logitech ? "off" : paused ? "paused" : ready ? "ready" : "waiting";
            string msi = !P.Msi ? "off" : !Supported ? "unsupported" : paused ? "paused" : board.Status;
            return $"Logitech {logitech}   ·   MSI {msi}";
        }
    }
    public void OutputsChanged()
    {
        if (!P.Logitech) Release();
        retry = missingSince = starts = 0;
        Changed();
        if (!paused) Tick();
    }
    public App()
    {
        Log($"Starting tray 1.1.4 · Logitech {P.Logitech} · MSI {P.Msi}");
        var menu = new ContextMenuStrip();
        menu.Items.Add("Settings", null, (_, _) => Open());
        var pause = menu.Items.Add("Pause");
        pause.Click += (_, _) =>
        {
            paused = !paused; pause.Text = paused ? "Resume" : "Pause";
            if (paused) { poll.Stop(); Release(); } else { retry = missingSince = starts = 0; poll.Start(); Tick(); }
            PaintState();
        };
        var startup = new ToolStripMenuItem("Start with Windows");
        menu.Items.Add(startup);
        menu.Opening += (_, _) => { try { startup.Checked = Startup.Enabled(); } catch (Exception e) { Log(e.Message); } };
        startup.Click += (_, _) => { try { Startup.Set(!startup.Checked); } catch (Exception e) { MessageBox.Show(e.Message, "Startup task"); } };
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());
        tray.ContextMenuStrip = menu; tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) Open(); };
        tray.Visible = true;
        save.Tick += (_, _) => Persist();
        warm.Tick += (_, _) =>
        {
            warm.Stop();
            try
            {
                if (!Led.LogiLedSetTargetDevice(65535)) throw new Exception("Target failed");
                ready = true; Log("Connected to G HUB"); PaintState();
            }
            catch (Exception e) { Fail(e); }
        };
        ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        Microsoft.Win32.SystemEvents.PowerModeChanged += PowerChanged;
        poll.Interval = P.Interval; poll.Tick += (_, _) => Tick(); poll.Start(); Tick();
    }
    SynchronizationContext ui;
    // After sleep, G HUB and the MSI controller drop our lighting while still accepting writes,
    // so nothing fails and nothing is re-sent. Reconnect both once the system is back.
    void PowerChanged(object sender, Microsoft.Win32.PowerModeChangedEventArgs e)
    {
        if (e.Mode != Microsoft.Win32.PowerModes.Resume) return;
        ui.Post(_ =>
        {
            Log("Resumed from sleep");
            Release(); retry = Environment.TickCount64 + 5000; missingSince = starts = 0;
            board.Reopen();
            PaintState();
        }, null);
    }
    void Open()
    {
        if (editor == null || editor.IsDisposed) editor = new Editor(this);
        editor.Show(); editor.WindowState = FormWindowState.Normal; editor.Activate(); editor.Sync();
    }
    public void Changed() { poll.Interval = P.Interval; save.Stop(); save.Start(); PaintState(); }
    void Persist()
    {
        save.Stop(); try { P.Save(); } catch (Exception e) { Log(e.Message); tray.ShowBalloonTip(4000, "Save failed", e.Message, ToolTipIcon.Warning); }
    }
    public void Preview(double? t)
    {
        if (preview == t) return;
        if (!preview.HasValue || !t.HasValue) Log(t.HasValue ? "Preview started" : "Preview ended");
        preview = t; PaintState();
    }
    void CloseSensor() { try { pc?.Close(); } catch { } pc = null; cpu = null; raw = filtered = null; }
    void Tick()
    {
        long now = Environment.TickCount64;
        if (now >= readAfter) try
            {
                if (cpu == null)
                {
                    pc = new Computer { IsCpuEnabled = true }; pc.Open();
                    cpu = pc.Hardware.First(x => x.HardwareType == HardwareType.Cpu);
                }
                cpu.Update();
                var sensors = cpu.Sensors.Where(s => s.SensorType == SensorType.Temperature && s.Value is > 0 and < 150);
                var sensor = sensors.FirstOrDefault(s => s.Name == "Core (Tctl/Tdie)") ?? sensors.First();
                raw = sensor.Value.Value;
                if (filtered == null) Log($"{cpu.Name} | {sensor.Name} {raw:F1} C");
                filtered = filtered == null ? raw : filtered + (raw - filtered) * (100 - P.Smooth) / 100;
            }
            catch (Exception e) { Log("Sensor " + e); CloseSensor(); readAfter = now + 5000; }
        try
        {
            if (agent != null && agent.HasExited) { Release(); Log("G HUB stopped"); }
            // Connected and 10 minutes past the last start: G HUB is healthy, so allow new starts.
            if (ready && starts > 0 && now - startedAt >= 600000) starts = 0;
            if (P.Logitech && !initialized && now >= retry)
            {
                retry = now + 5000;
                foreach (var process in Process.GetProcessesByName("lghub_agent"))
                {
                    if (agent == null) agent = process; else process.Dispose();
                }
                if (agent == null)
                {
                    // G HUB starts itself at logon and replaces a lost agent within seconds.
                    // If none appears for 30 s, G HUB itself is gone, so start it. Stop after three
                    // starts so a G HUB that keeps crashing is not relaunched forever.
                    if (missingSince == 0) missingSince = now;
                    else if (now - missingSince >= 30000 && starts == 3)
                    {
                        starts++;
                        Log("G HUB keeps stopping, not starting it again");
                        tray.ShowBalloonTip(8000, "G HUB keeps stopping", "CPU Temp RGB tried to start it 3 times. Open G HUB yourself, or pause and resume to try again.", ToolTipIcon.Warning);
                    }
                    else if (now - missingSince >= 30000 && starts < 3 && GHub.Installed)
                    {
                        missingSince = startedAt = now; starts++;
                        Log($"G HUB is not running, starting it ({starts} of 3)");
                        try { GHub.Start(); } catch (Exception e) { Log("G HUB start failed " + e.Message); }
                    }
                }
                else
                {
                    missingSince = 0;
                    // A freshly launched G HUB rejects SDK clients until it finishes starting,
                    // so wait for the agent to settle before connecting.
                    double age = 60;
                    try { age = (DateTime.Now - agent.StartTime).TotalSeconds; } catch { }
                    if (age < 8) retry = now + 1000;
                    else
                    {
                        initialized = Led.LogiLedInitWithName("CPU Temp RGB");
                        if (initialized) { initFailures = 0; warm.Start(); }
                        else
                        {
                            // A failed init leaves the SDK half-open and every later init fails,
                            // so reset it and rediscover the agent before the next attempt.
                            if (initFailures++ == 0) Log("G HUB init failed, retrying every 5 s");
                            try { Led.LogiLedShutdown(); } catch (Exception e) { Log(e.Message); }
                            // After sleep the agent can refuse every SDK client until it restarts,
                            // so restart a settled agent that keeps refusing. G HUB relaunches it.
                            if (initFailures >= 6 && age >= 60 && now >= restartAfter)
                            {
                                Log($"G HUB refused {initFailures} connections, restarting its agent");
                                initFailures = 0; restartAfter = now + 600000;
                                try { agent.Kill(); } catch (Exception e) { Log("Agent restart failed " + e.Message); }
                            }
                            agent.Dispose(); agent = null;
                        }
                    }
                }
            }
        }
        catch (Exception e) { Fail(e); }
        PaintState();
    }
    void Fail(Exception e) { Log(e.Message); Release(); retry = Environment.TickCount64 + 5000; }
    void Release()
    {
        warm.Stop(); ready = false; sent = null;
        if (initialized) { initialized = false; try { Led.LogiLedShutdown(); Log("LED shutdown"); } catch (Exception e) { Log(e.Message); } }
        agent?.Dispose(); agent = null;
    }
    void PaintState()
    {
        var c = Value is double v ? P.Shade(P.Fraction(v)) : Color.Gray;
        board.Set(!paused && P.Msi && Supported && Value != null ? c : null);
        if (P.Logitech && ready && Value != null && sent != c) try
            {
                int Scale(int n) => (n * 100 + 127) / 255;
                if (!Led.LogiLedSetLighting(Scale(c.R), Scale(c.G), Scale(c.B))) throw new Exception("SetLighting failed");
                if (sent == null) Log($"SetLighting OK #{c.ToArgb() & 0xffffff:X6}");
                sent = c;
            }
            catch (Exception e) { Fail(e); }
        string n = paused ? "Ⅱ" : raw?.ToString("F0") ?? "?";
        string tip = (raw == null ? "Waiting for CPU" : $"CPU {raw:F1}°C") + $" · {Status}" + (preview != null ? $" · Preview {preview:F0}°C" : "");
        if (tray.Text != tip) tray.Text = tip;
        if (badge != n)
        {
            badge = n;
            using var b = new Bitmap(32, 32);
            using (var g = Graphics.FromImage(b))
            {
                g.Clear(Color.FromArgb(21, 24, 32));
                using var f = new Font("Segoe UI", n.Length > 2 ? 16 : 22, FontStyle.Bold, GraphicsUnit.Pixel);
                using var ink = new SolidBrush(paused ? Color.Silver : Color.FromArgb(Math.Max(95, (int)c.R), Math.Max(95, (int)c.G), Math.Max(95, (int)c.B)));
                g.DrawString(n, f, ink, new RectangleF(-3, -2, 38, 36), new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
            }
            var h = b.GetHicon(); var next = (Icon)Icon.FromHandle(h).Clone(); DestroyIcon(h);
            tray.Icon = next; icon?.Dispose(); icon = next;
        }
        if (editor?.Visible == true) editor.Sync();
    }
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
    protected override void ExitThreadCore()
    {
        Microsoft.Win32.SystemEvents.PowerModeChanged -= PowerChanged;
        poll.Stop(); if (save.Enabled) Persist(); Release(); board.Dispose(); CloseSensor(); tray.Visible = false; tray.Dispose(); icon?.Dispose(); base.ExitThreadCore();
    }
}



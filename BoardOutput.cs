// SPDX-License-Identifier: GPL-2.0-or-later
using Microsoft.Win32;
using System.Diagnostics;

sealed class BoardOutput : IDisposable
{
    readonly AutoResetEvent changed = new(false);
    Thread worker;
    volatile bool closing;
    volatile string status = "waiting";
    volatile int desired;
    volatile bool reopen;
    public string Status => status;

    // Multiple models share the USB ID. Only this board has been tested.
    public static bool Supported
    {
        get
        {
            try
            {
                return Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\BIOS", "BaseBoardProduct", null)
                is string name && name.Equals("PRO X870E-P WIFI (MS-7E70)", StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }
    }

    // Sleep resets the controller out of direct mode while the old handle still accepts writes,
    // so drop the handle and run the direct-mode setup again.
    public void Reopen() { reopen = true; changed.Set(); }

    public void Set(Color? c)
    {
        int next = c?.ToArgb() ?? 0;
        if (desired == next) return;
        desired = next;
        if (worker == null)
        {
            worker = new Thread(Run) { IsBackground = true, Name = "MSI lighting" };
            worker.Start();
        }
        changed.Set();
    }

    static void CheckConflicts()
    {
        foreach (string name in new[] { "MSI_Central_Service", "MSI.CentralServer", "LEDKeeper2", "Mystic_Light_Service", "MSI_Case_Service", "LightKeeperService" })
        {
            var processes = Process.GetProcessesByName(name);
            foreach (var p in processes) p.Dispose();
            if (processes.Length > 0) throw new InvalidOperationException("Stop MSI Center services");
        }
    }

    void Run()
    {
        Board board = null;
        int sent = 0, delay = 5;
        long next = 0, check = 0;
        string previousError = null;
        try
        {
            while (!closing)
            {
                if (reopen)
                {
                    reopen = false;
                    if (board != null) App.Log("MSI reconnecting after resume");
                    board?.Dispose(); board = null; sent = 0; delay = 5; previousError = null;
                    next = Environment.TickCount64 + 3000;
                }
                int latest = desired;
                if (latest == 0)
                {
                    board?.Dispose(); board = null; sent = 0; status = "waiting"; delay = 5; next = 0;
                    changed.WaitOne(); continue;
                }
                long now = Environment.TickCount64;
                if (now < next) { changed.WaitOne((int)(next - now)); continue; }
                try
                {
                    if (board == null || now >= check)
                    {
                        CheckConflicts(); check = now + 15000;
                        if (board != null && !HidSharp.DeviceList.Local.GetHidDevices(0x0db0, 0x0076).Any())
                            throw new IOException("Controller disconnected");
                    }
                    if (board == null)
                    {
                        status = "connecting";
                        board = new Board(); board.Open(); continue;
                    }
                    if (sent == latest) { changed.WaitOne(15000); continue; }
                    board.Send(Color.FromArgb(latest));
                    if (sent == 0) App.Log($"MSI direct mode OK, four zones #{latest & 0xffffff:X6}");
                    status = "ready"; sent = latest; delay = 5; previousError = null;
                    next = Environment.TickCount64 + 100;
                }
                catch (Exception e)
                {
                    board?.Dispose(); board = null; sent = 0;
                    status = e is InvalidOperationException ? "check MSI Center" : "retrying";
                    string error = e is IOException or InvalidOperationException ? e.Message : e.GetType().Name;
                    if (error != previousError) { App.Log("MSI " + error); previousError = error; }
                    next = Environment.TickCount64 + delay * 1000; delay = Math.Min(120, delay * 2);
                }
            }
        }
        finally { board?.Dispose(); }
    }
    public void Dispose()
    {
        closing = true; changed.Set();
        if (worker == null || worker.Join(1500)) changed.Dispose();
    }
}

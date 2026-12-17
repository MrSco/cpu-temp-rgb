// SPDX-License-Identifier: GPL-2.0-or-later
// Port of OpenRGB's MSI 761 direct mode (rom4ster and contributors). See NOTICE.md.
using HidSharp;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;
using System.ComponentModel;
using System.Drawing;

sealed class Board : IDisposable
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFile(string path, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);
    [DllImport("hid.dll", SetLastError = true)]
    static extern bool HidD_SetFeature(SafeFileHandle handle, byte[] data, int size);
    SafeFileHandle handle;
    readonly byte[] frame = new byte[727];
    void Feature(byte[] data)
    {
        if (!HidD_SetFeature(handle, data, data.Length))
        {
            int code = Marshal.GetLastWin32Error();
            throw new IOException($"HidD_SetFeature 0x{data[0]:X2} ({data.Length} bytes), Win32 {code}: {new Win32Exception(code).Message}");
        }
    }
    public void Open()
    {
        var device = DeviceList.Local.GetHidDevices(0x0db0, 0x0076).SingleOrDefault() ?? throw new IOException("MSI controller absent");
        handle = CreateFile(device.DevicePath, 0xc0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
        if (handle.IsInvalid) throw new Win32Exception(Marshal.GetLastWin32Error());
        byte[] probe = new byte[761]; probe[0] = 0x51; Feature(probe);
        // OpenRGB zone_set1. Inactive rows retain their length. Never set the save flag.
        byte[] setup = new byte[290]; setup[0] = 0x50;
        byte[] row = [9, 255, 0, 0, 0, 255, 0, 0, 0, 255, 255, 255, 255, 3, 0x15, 120];
        for (int i = 0; i < 4; i++) row.CopyTo(setup, 1 + 16 * i);
        for (int i = 4; i < 17; i++) setup[16 * i + 16] = 30;
        row[14] = 0x95; row[15] = 30; row.CopyTo(setup, 273);
        Feature(setup);
        using var io = device.Open();
        io.ReadTimeout = 50; io.WriteTimeout = 500;
        byte[] Command(byte op, byte value)
        {
            byte[] data = new byte[Math.Max(64, device.GetMaxOutputReportLength())];
            data[0] = 1; data[1] = op; data[6] = value; io.Write(data);
            byte[] reply = new byte[Math.Max(64, device.GetMaxInputReportLength())];
            try { io.Read(reply); } catch (TimeoutException) { }
            return reply;
        }
        var state = Command(0xba, 0);
        if (state[1] == 0x5a && state[6] == 0) Command(0xbb, 1);
        for (byte i = 0; i < 4; i++) Command(0x84, i);
        Feature(setup); Thread.Sleep(20);
    }
    public void Send(Color color)
    {
        frame[0] = 0x51; frame[1] = 9; frame[6] = 240;
        for (int i = 7; i < frame.Length; i += 3) { frame[i] = color.R; frame[i + 1] = color.G; frame[i + 2] = color.B; }
        for (int zone = 0; zone < 4; zone++)
        {
            frame[2] = (byte)(zone == 0 ? 8 : 4); frame[3] = (byte)Math.Max(0, zone - 1);
            Feature(frame);
        }
    }
    public void Dispose() => handle?.Dispose();
}

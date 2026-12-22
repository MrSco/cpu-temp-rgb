![CPU Temp RGB — one gradient for keys, mouse and case](docs/hero.png)

# CPU Temp RGB

[![License GPL-2.0-or-later](https://img.shields.io/badge/license-GPL--2.0--or--later-65edbd)](LICENSE)
[**Download for Windows x64 ↓**](https://github.com/MrSco/cpu-temp-rgb/releases/latest/download/cpu-temp-rgb-win-x64.zip) · [Try the gradient online](https://mrsco.github.io/cpu-temp-rgb/) · [Release notes](https://github.com/MrSco/cpu-temp-rgb/releases)

A quiet Windows tray app that turns CPU temperature into a live color across Logitech G HUB devices and the MSI PRO X870E-P WIFI motherboard and case headers. Enable either output or use both. Dial in the look with a slider while your CPU stays idle.

**One app, one gradient, every light.** It replaces MSI Mystic Light's CPU-temperature mode and adds it to Logitech gear that G HUB can't do on its own. No MSI Center, no Aurora, no OpenRGB running in the background.

| At a glance | In the editor |
| --- | --- |
| ![Tray menu](docs/tray.png) | ![Settings with Logitech and MSI toggles, gradient stops and a hardware preview slider](docs/settings.png) |
| Click the tray temperature to open settings. Right-click for quick controls. | Move a stop, pick a color, or hold the preview slider to test the lights. |

## Supported hardware

| Output | Hardware | How it talks | Needs |
| --- | --- | --- | --- |
| 🖮 Keyboard & mouse | Logitech G HUB devices with LIGHTSYNC (tested: G316 keyboard, G502 LIGHTSPEED mouse) | G HUB legacy LED SDK, loaded from your G HUB install | G HUB running, app lighting control allowed |
| 🖥️ Motherboard | MSI PRO X870E-P WIFI (MS-7E70) | Direct USB HID to the onboard RGB controller (`0DB0:0076`) | Nothing. No MSI software |
| 🌀 Case fans & strips | Anything on the board's JARGB 1–3 and JAF headers | Same controller as the motherboard | Plugged into the motherboard, not a separate hub |
| 🌡️ Temperature | Any CPU LibreHardwareMonitor can read (tested: Ryzen 7 9850X3D, `Core (Tctl/Tdie)`) | LibreHardwareMonitorLib | Administrator rights and [PawnIO](https://pawnio.eu/) |

## Motherboard and case lighting: ditch Mystic Light

CPU Temp RGB drives the MSI board's RGB controller **directly over USB** using the HID driver built into Windows. It doesn't need MSI Center, Mystic Light, the MSI Center SDK, or OpenRGB. MSI's software sends its own commands to the same controller, so the two fight if both run. Pick one:

1. **Uninstall MSI Center (recommended).** Remove *MSI Center* and *MSI Center SDK* in **Settings → Apps**. Then clean up the drivers it leaves behind (below). This is the tested setup.
2. **Keep MSI Center but switch its lighting off.** Exit MSI Center. In `services.msc`, stop **MSI Center Service**, **Mystic_Light_Service**, **MSI_Case_Service** and **LightKeeperService**, and set them to *Manual* or *Disabled*. Opening MSI Center starts them again and takes the lights back.

Close other RGB clients too (OpenRGB, SignalRGB and similar). The tray app never stops or removes services for you.

### Clean up after uninstalling MSI Center

The uninstaller can leave MSI's low-level `NTIOLib_X64.sys` kernel drivers loaded and registered, because Windows locks them while they run. This driver family appears on Microsoft's vulnerable driver blocklist, and CPU Temp RGB doesn't use it, so remove it. In an **administrator** terminal:

```powershell
# List MSI leftovers (driver services pointing into the old MSI Center folder)
Get-CimInstance Win32_SystemDriver | ? PathName -match 'MSI Center' | Select Name, State, PathName

# Stop and remove them, plus the orphaned service, then delete the folder
foreach ($s in 'NTIOLib_MysticLight','NTIOLib_CC_COMM','MSI_Center_Service') { sc.exe stop $s; sc.exe delete $s }
Remove-Item "${env:ProgramFiles(x86)}\MSI\MSI Center" -Recurse -Force
```

Names vary by MSI Center version, so trust the first command's output. If the folder is still locked, reboot and delete it then.

### Turn it on

In Settings, select **MSI motherboard & case**. The option defaults to off. Support is limited to **MSI PRO X870E-P WIFI (MS-7E70)**. The controller ID is shared with other boards, so the model is checked before accessing USB. The tested profile covers JAF and JARGB 1–3. Fans or strips must be on the motherboard headers. No separate OpenRGB installation is required.

During boot, before the app starts, the board shows whatever effect is stored in its own firmware. Once the tray app is running, it takes over.

The tray tooltip and editor show each output's status. Preview drives both enabled outputs. Board updates run on a separate worker that sends the newest color, skips duplicates and backs off after errors. A full board update may take a fraction of a second.

Pause, Exit or disabling MSI leaves the last board color in place. Restarting MSI Center or rebooting can reset it. To return control, uncheck MSI before restarting MSI Center. If services come back at login, stop them again and toggle MSI off and on.

## Make it yours

- **Pick a palette.** Start with Green → Red, Blue → Green → Red, or Cool → Hot. Customize up to twelve stops.
- **Set the range.** The defaults are green at 40°C, yellow at 67.5°C and red at 95°C. Values outside the range hold the nearest endpoint.
- **Tune the response.** The default one-second timer keeps 70% of the previous reading and adds 30% of the new one. Set smoothing to zero for instant changes.
- **Preview on the hardware.** Press and drag while connected. Release or switch windows to return to live readings.
- **Stay in control.** Pause releases Logitech lighting to G HUB. Resume reconnects. Settings save automatically beside the executable.

## Install

1. Use Windows 11 x64 with the [.NET 10 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/10.0), [PawnIO](https://pawnio.eu/) and a supported CPU.
2. For keyboard and mouse lighting, install and run [G HUB](https://www.logitechg.com/ghub). Enable **Allow games & applications to control illumination**. Close other lighting SDK clients. Devices must support the legacy LED SDK.
3. [Download the ZIP](https://github.com/MrSco/cpu-temp-rgb/releases/latest/download/cpu-temp-rgb-win-x64.zip) and extract **all files** into a dedicated folder such as `%LOCALAPPDATA%\CpuTempRgb`. Keep the folder private to your account. The app runs elevated, so only use files you trust.
4. Run `CpuTempRgb.exe` and approve the administrator prompt for sensor access. Look in the tray overflow if the temperature is hidden.
5. Optionally right-click → **Start with Windows**. This registers a highest-privilege task for your interactive logon. Disable it before moving the folder.

## Fine-tune the gradient

**+ Stop** splits the widest gap. Drag a dot or type its percentage. Select the swatch to edit the color. Endpoints stay at 0% and 100%. To delete an interior stop, select it and click **Remove**. Choosing a preset replaces the current colors.

The tray shows the latest CPU reading. The editor shows the smoothed temperature driving the lights and its RGB hex value. During preview the editor shows the simulated value.

## Under the hood

A .NET 10 WinForms timer reads only CPU hardware through LibreHardwareMonitor. It prefers Core (Tctl/Tdie) and falls back to the first valid temperature. The app interpolates RGB between adjacent stops, scales channels to 0–100 and sends changed colors to all supported targets. For Logitech output, G HUB supplies the proprietary LED library at runtime from its standard Program Files installation. No vendor SDK files are redistributed.

The app retries missing sensors and watches for G HUB restarts. While Logitech output is on and not paused, it starts G HUB if it has been closed for 30 seconds. After three starts without G HUB staying up, it stops trying and shows a notification. Waking the PC, or pausing and resuming, allows three more. To keep G HUB closed, pause the app or uncheck Logitech. If lighting stalls, check permissions and competing SDK clients, then pause and resume. Local diagnostics rotate at 256 KiB. Review `tray.log` before sharing it because it can contain CPU names and local paths. To reset, exit and rename `settings.json`.

## Build from source

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) on Windows. From the project directory run

```powershell
dotnet publish -c Release -r win-x64 --no-self-contained -p:DebugType=None -p:DebugSymbols=false
```

Run `bin\Release\net10.0-windows\win-x64\publish\CpuTempRgb.exe`. NuGet restores the sensor libraries. The application connects to real lighting hardware when started.

## Uninstall

Uncheck **Start with Windows**, then select **Exit** to hand lighting back to G HUB. Delete the extracted folder. If the app was already removed, delete the **CpuTempRgb** task in Task Scheduler. To hand the board back to MSI, reinstall MSI Center, or restart the MSI services you stopped. Shared prerequisites can remain installed.

## License and credits

CPU Temp RGB is free software under the [GNU General Public License, version 2 or any later version](LICENSE) (GPL-2.0-or-later), without warranty. The MSI driver is ported from [OpenRGB](https://gitlab.com/CalcProgrammer1/OpenRGB). See the [port and source credits](NOTICE.md). [LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) is MPL-2.0. [HidSharp](https://www.nuget.org/packages/HidSharp/) is Apache-2.0. Dependencies retain their own licenses. See [third-party notices](NOTICE.md).

Independent project. Not affiliated with or endorsed by Logitech or MSI.

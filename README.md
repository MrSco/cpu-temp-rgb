![CPU Temp RGB — one gradient for keys, mouse and case](docs/hero.png)

# CPU Temp RGB

[![License GPL-2.0-or-later](https://img.shields.io/badge/license-GPL--2.0--or--later-65edbd)](LICENSE)
[**Download for Windows x64 ↓**](https://github.com/MrSco/cpu-temp-rgb/releases/latest/download/cpu-temp-rgb-win-x64.zip) · [Try the gradient online](https://mrsco.github.io/cpu-temp-rgb/) · [Release notes](https://github.com/MrSco/cpu-temp-rgb/releases)

A quiet Windows tray app that turns CPU temperature into a live color across Logitech G HUB devices and the MSI PRO X870E-P WIFI motherboard and case headers. Enable either output or use both. Dial in the look with a slider while your CPU stays idle.

| At a glance | In the editor |
| --- | --- |
| ![Tray menu](docs/tray.png) | ![Settings with Logitech and MSI toggles, gradient stops and a hardware preview slider](docs/settings.png) |
| Click the tray temperature to open settings. Right-click for quick controls. | Move a stop, pick a color, or hold the preview slider to test the lights. |

## Motherboard and case lighting

**Stop MSI Center services before enabling MSI output.** Exit MSI Center and Mystic Light. In Windows Services, stop MSI Center Service, Mystic Light Service, MSI Case Service and LightKeeperService if present. Check that MSI Central Server and LEDKeeper have exited. Close other RGB clients including OpenRGB. The tray app does not stop services for you.

In Settings, select **MSI motherboard & case**. The option defaults to off. Support is limited to **MSI PRO X870E-P WIFI (MS-7E70)**. The controller ID is shared with other boards, so the model is checked before accessing USB. The tested profile covers JAF and JARGB 1–3. Fans or strips must follow the motherboard headers. No separate OpenRGB installation is required.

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

The app retries missing sensors and watches for G HUB restarts. If lighting stalls, check permissions and competing SDK clients, then pause and resume. Local diagnostics rotate at 256 KiB. Review `tray.log` before sharing it because it can contain CPU names and local paths. To reset, exit and rename `settings.json`.

## Build from source

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) on Windows. From the project directory run

```powershell
dotnet publish -c Release -r win-x64 --no-self-contained -p:DebugType=None -p:DebugSymbols=false
```

Run `bin\Release\net10.0-windows\win-x64\publish\CpuTempRgb.exe`. NuGet restores the sensor libraries. The application connects to real lighting hardware when started.

## Uninstall

Uncheck **Start with Windows**, then select **Exit** to hand lighting back to G HUB. Delete the extracted folder. If the app was already removed, delete the **CpuTempRgb** task in Task Scheduler. Restart any MSI services you stopped if you want MSI Center back. Shared prerequisites can remain installed.

## License and credits

CPU Temp RGB is free software under the [GNU General Public License, version 2 or any later version](LICENSE) (GPL-2.0-or-later), without warranty. The MSI driver is ported from [OpenRGB](https://gitlab.com/CalcProgrammer1/OpenRGB). See the [port and source credits](NOTICE.md). [LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) is MPL-2.0. [HidSharp](https://www.nuget.org/packages/HidSharp/) is Apache-2.0. Dependencies retain their own licenses. See [third-party notices](NOTICE.md).

Independent project. Not affiliated with or endorsed by Logitech or MSI.

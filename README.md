![CPU Temp RGB — see CPU heat on your keyboard and mouse](docs/hero.png)

# CPU Temp RGB

[**Download for Windows x64 ↓**](https://github.com/MrSco/cpu-temp-rgb/releases/latest/download/cpu-temp-rgb-win-x64.zip) · [Try the gradient online](https://mrsco.github.io/cpu-temp-rgb/) · [Release notes](https://github.com/MrSco/cpu-temp-rgb/releases)

A quiet Windows tray app that turns CPU temperature into a live color across compatible Logitech G HUB devices. Dial in the look with a slider while your CPU stays idle.

| At a glance | In the editor |
| --- | --- |
| ![Tray menu](docs/tray.png) | ![Settings with gradient stops and a live hardware preview slider](docs/settings.png) |
| Click the tray temperature to open settings. Right-click for quick controls. | Move a stop, pick a color, or hold the preview slider to test the lights. |

## Make it yours

- **Pick a palette.** Start with Green → Red, Blue → Green → Red, or Cool → Hot. Customize up to twelve stops.
- **Set the range.** The defaults are green at 40°C, yellow at 67.5°C and red at 95°C. Values outside the range hold the nearest endpoint.
- **Tune the response.** The default one-second timer keeps 70% of the previous reading and adds 30% of the new one. Set smoothing to zero for instant changes.
- **Preview on the hardware.** Press and drag while connected. Release or switch windows to return to live readings.
- **Stay in control.** Pause releases lighting to G HUB. Resume reconnects. Settings save automatically beside the executable.

## Install

1. Use Windows 11 x64 with the [.NET 10 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/10.0), [PawnIO](https://pawnio.eu/) and a supported CPU.
2. Install and run [G HUB](https://www.logitechg.com/ghub). Enable **Allow games & applications to control illumination**. Close other lighting SDK clients. Devices must support the legacy LED SDK.
3. [Download the ZIP](https://github.com/MrSco/cpu-temp-rgb/releases/latest/download/cpu-temp-rgb-win-x64.zip) and extract **all files** into a dedicated folder such as `%LOCALAPPDATA%\CpuTempRgb`. Keep the folder private to your account. The app runs elevated, so only use files you trust.
4. Run `CpuTempRgb.exe` and approve the administrator prompt for sensor access. Look in the tray overflow if the temperature is hidden.
5. Optionally right-click → **Start with Windows**. This registers a highest-privilege task for your interactive logon. Disable it before moving the folder.

## Fine-tune the gradient

**+ Stop** splits the widest gap. Drag a dot or type its percentage. Select the swatch to edit the color. Endpoints stay at 0% and 100%. To delete an interior stop, select it and click **Remove**. Choosing a preset replaces the current colors.

The tray shows the latest CPU reading. The editor shows the smoothed temperature driving the lights and its RGB hex value. During preview the editor shows the simulated value.

## Under the hood

A .NET 10 WinForms timer reads only CPU hardware through LibreHardwareMonitor. It prefers Core (Tctl/Tdie) and falls back to the first valid temperature. The app interpolates RGB between adjacent stops, scales channels to 0–100 and sends changed colors to all supported targets. G HUB supplies the proprietary LED library at runtime from its standard Program Files installation. No vendor SDK files are redistributed.

The app retries missing sensors and watches for G HUB restarts. If lighting stalls, check permissions and competing SDK clients, then pause and resume. Local diagnostics rotate at 256 KiB. Review `tray.log` before sharing it because it can contain CPU names and local paths. To reset, exit and rename `settings.json`.

## Build from source

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) on Windows. From the project directory run

```powershell
dotnet publish -c Release -r win-x64 --no-self-contained -p:DebugType=None -p:DebugSymbols=false
```

Run `bin\Release\net10.0-windows\win-x64\publish\CpuTempRgb.exe`. NuGet restores the sensor libraries. The application connects to real lighting hardware when started.

## Uninstall

Uncheck **Start with Windows**, then select **Exit** to hand lighting back to G HUB. Delete the extracted folder. If the app was already removed, delete the **CpuTempRgb** task in Task Scheduler. Shared prerequisites can remain installed.

## License and credits

[MIT](LICENSE) for the app. [LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) is MPL-2.0. [HidSharp](https://www.nuget.org/packages/HidSharp/) is Apache-2.0. Dependencies retain their own licenses. See [third-party notices](NOTICE.md).

Independent project. Not affiliated with or endorsed by Logitech.

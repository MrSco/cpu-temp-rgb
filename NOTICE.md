# Third-party notices

## MSI direct mode

[Board.cs](Board.cs) is a C# adaptation of the [OpenRGB](https://gitlab.com/CalcProgrammer1/OpenRGB) MSI 761 driver, copyright rom4ster and the OpenRGB contributors, GPL-2.0-or-later. Changes made December 2026 for CPU Temp RGB include limiting the implementation to the tested four-zone profile, using Windows HID APIs and sending a uniform color. OpenRGB credits SignalRGB for the original direct-mode work.

Upstream files at revision 0589517

- [Detection](https://gitlab.com/CalcProgrammer1/OpenRGB/-/blob/0589517/Controllers/MSIMotherboardController/MSIMotherboardControllerDetect.cpp)
- [Report structures](https://gitlab.com/CalcProgrammer1/OpenRGB/-/blob/0589517/Controllers/MSIMotherboardController/MSIMotherboardCommon.h)
- [MSI 761 direct-mode implementation](https://gitlab.com/CalcProgrammer1/OpenRGB/-/blob/0589517/Controllers/MSIMotherboardController/MSIMotherboard761Controller/MSIMotherboard761Controller.cpp)

CPU Temp RGB is distributed under GPL-2.0-or-later without warranty. See [LICENSE](LICENSE). Corresponding application source and build instructions are in the [release tag](https://github.com/MrSco/cpu-temp-rgb/tree/v1.1.1).

## NuGet components

The release includes unmodified NuGet dependencies. The following MPL-2.0 projects provide their source at the linked repositories. The repository revision for each version is recorded in its NuGet package metadata.

- [LibreHardwareMonitorLib 0.9.7-pre642](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor)
- [BlackSharp.Core 1.0.7](https://github.com/Blacktempel/BlackSharp)
- [DiskInfoToolkit 1.1.2](https://github.com/Blacktempel/DiskInfoToolkit)
- [RAMSPDToolkit-NDD 1.4.2](https://github.com/Blacktempel/RAMSPDToolkit)

[MPL 2.0 terms](https://www.mozilla.org/MPL/2.0/). The app makes no changes to these libraries.

[HidSharp 2.6.4](https://www.nuget.org/packages/HidSharp/2.6.4) is distributed under the Apache License 2.0. The release includes its copyright notice and license.

System.Management and System.IO.Ports are Microsoft .NET components distributed under the MIT license. Mono.Posix.NETStandard and native helpers are from the Mono project. See the license files in the distribution.

The Logitech LED library is supplied by the user's G HUB installation and is excluded from this distribution.

# BudsConnect

**A minimalist Windows companion for Samsung Galaxy Buds3.**

Check your earbud batteries beside the Windows clock, switch noise cancellation, and adjust volume from a clean desktop interface. Switch to **Mini mode** when you only need the essentials.

Built with **C# · .NET 10 · WPF**. Available in **English and Czech**.

## Download

Download [BudsConnect 0.3.3 for Windows x64](https://github.com/Duchic/BudsConnect/releases/download/v0.3.3/BudsConnect-0.3.3-win-x64.zip), extract the ZIP, and run `BudsConnect.exe`. The .NET runtime is included.

Version 0.3.3 adapts the main view to the available window height and uses matching icons in the main window and Mini mode. Charging components are highlighted with a lightning badge. Charging decoding has been validated with synthetic status messages; physical charging transitions still need testing. See the [release notes](https://github.com/Duchic/BudsConnect/releases/tag/v0.3.3).

## Screenshots

Actual application views rendered with sample battery and connection data.

<table>
  <tr><th>Light theme</th><th>Dark theme</th></tr>
  <tr>
    <td><img src="docs/screenshots/main-light.png" alt="BudsConnect light theme with individual battery levels, ANC and volume controls" width="320"></td>
    <td><img src="docs/screenshots/main-dark.png" alt="BudsConnect dark theme with individual battery levels, ANC and volume controls" width="320"></td>
  </tr>
  <tr><th>Mini mode</th><th>Settings</th></tr>
  <tr>
    <td valign="top"><img src="docs/screenshots/mini-dark.png" alt="Compact Mini mode showing earbud and case batteries, ANC switch and volume slider" width="270"></td>
    <td><img src="docs/screenshots/settings-light.png" alt="Settings with a local device name, startup options, appearance and language selection" width="320"></td>
  </tr>
</table>

## Features

| Feature | What it does |
| --- | --- |
| Battery overview | Shows separate battery levels for the left earbud, right earbud, and charging case when available. |
| Charging indicators | Highlights each charging earbud and the case with a lightning badge in the main window and Mini mode when reported by the earbuds. |
| Battery beside the clock | Displays the lower available earbud battery level as a number in the Windows system tray. Hover for details or click for quick controls. |
| Noise cancellation | Switches ANC on or off and updates the interface when the earbuds confirm the change. |
| Volume control | Adjusts the Windows audio output when Galaxy Buds3 are the default playback device. |
| Mini mode | Shrinks the main window to battery icons, an ANC switch, a volume slider, and an **Expand** button. |
| Light and dark themes | Choose a theme or follow the Windows appearance setting. |
| English and Czech | Change the language in Settings without restarting the app. English is the default. |
| Background operation | Keep the app running in the system tray and optionally start it with Windows. |
| Low-battery alerts | Choose a notification threshold from 1–99% in Settings (20% by default). A new alert is enabled after recovery to five percentage points above the threshold, capped at 100%. |
| Last-known batteries | After disconnection, the main window, Mini mode and quick panel retain the latest battery report for the current app session. Muted values and a timestamp identify older readings. |

No account, cloud service, or application telemetry is required. Settings and error logs stay on your PC.

## Compatibility

- **Earbuds:** Samsung Galaxy Buds3 (**SM-R530**).
- **Windows:** Windows 11 or Windows 10 version 2004 and later.
- **Bluetooth:** Earbuds must already be paired with Windows.
- **Runtime:** .NET 10 Desktop Runtime for the framework-dependent build.
- **Development:** .NET 10 SDK on Windows.

Galaxy Buds3 Pro and Galaxy Buds3 FE are not supported by this version. BudsConnect uses a community-documented Bluetooth protocol rather than an official Samsung SDK.

## Build and run

Clone the repository and run these commands from its root directory on Windows:

```powershell
git clone https://github.com/Duchic/BudsConnect.git
cd BudsConnect
dotnet restore BudsConnect.csproj
dotnet build BudsConnect.csproj -c Release --no-restore
dotnet run --project tests/BudsConnect.Tests.csproj -c Release -- --render
```

The test harness covers Bluetooth framing and checksums, captured ANC acknowledgements, battery values, connection state, UI synchronization, Mini mode, themes, and language switching. The `--render` option also creates window previews under `TestResults/` without opening them on the desktop.

Further hardware checks should cover battery readings against Galaxy Wearable, one-earbud use, charging-case transitions, low-battery alerts, Bluetooth reconnection, sleep/resume, and multiple monitors with different DPI settings.

## Acknowledgements

- Bluetooth protocol research: [GalaxyBudsClient](https://github.com/timschneeb/GalaxyBudsClient). Implementation references and captured frame details are recorded in [protocol notes](docs/protocol.md).
- Audio integration: [NAudio](https://github.com/naudio/NAudio), distributed under the MIT license. Dependency license terms are included in their NuGet packages.

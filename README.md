# Monitor de Ventoinhas (Fan Monitor)

**Version 1.1.8** - free and open-source (MIT) fan control utility for Windows.

Monitor de Ventoinhas reads temperatures from the CPU, motherboard and GPU, shows fan speeds,
and controls case, CPU and GPU fans with an editable temperature curve. It uses
[LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) for
sensor access and [PawnIO](https://namazso.eu/) for low-level hardware access.

![Overview](docs/screenshot-overview.png)

![Curve](docs/screenshot-curve.png)

## Features

- CPU (package and hottest core), motherboard and GPU (chip and hotspot) temperature readings.
- Fan RPM, applied percentage, control mode and source sensor for every detected fan.
- Editable temperature curve: drag points, double-click to add, right-click to remove,
  restore the default curve and apply the same curve to all fans.
- Profiles: Silence, Balanced and Performance, with export and import.
- Thermal protection with hysteresis to stop fans from oscillating near the threshold.
- GPU fan control, including the minimum duty cycle accepted by the GPU.
- Light and dark themes with a modernized WinForms interface.
- Dashboard cards with sparklines, plus one card per RAM slot.
- Complete sensor tree with minimum and maximum values recorded per sensor.
- SMBIOS Information tab with system, board, CPU and memory details.
- History chart and a dedicated chart for the selected sensor.
- Per-sensor alerts and timestamped CSV logging.
- Fan response check to confirm that a fan actually reacts to commands.
- System tray integration, "Start with Windows" and an update checker.
- Read-only mode for monitoring without writing to any fan.

## Requirements

- Windows 10 or Windows 11, 64-bit (x64).
- Administrator rights are needed to control fans; without elevation the app opens read-only.
- PawnIO driver. The setup installs it automatically if it is not already running; it can
  also be downloaded from [namazso.eu](https://namazso.eu/).
- Hardware that exposes sensors and fan headers to LibreHardwareMonitorLib. GPU fan control
  depends on the GPU driver and on what the library can access.
- No separate .NET runtime installation is needed on Windows 10/11.

## Installation

1. Download `MonitorVentoinhas-Setup-1.1.8.exe` (or a newer release).
2. Double-click the installer and accept the Windows User Account Control prompt.
3. Choose whether to create a desktop shortcut; a Start Menu shortcut is always created.
4. If PawnIO is not already running, the installer starts `PawnIO_setup.exe` from a temporary
   folder. PawnIO is **not** removed when Monitor de Ventoinhas is uninstalled.
5. Optionally, open the app at the end of the installation.

Silent installation, for testing or for several machines:

```
MonitorVentoinhas-Setup-1.1.8.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART
```

Replace `1.1.8` with the version of the setup file you downloaded.

## First run

- The app starts read-only with a red header link. Click it and accept the Windows prompt to
  reopen with full control. The predefined curve and thermal protection are active by default,
  so the fans start reacting to temperature immediately once elevated.
- When the app closes, software control is released and the motherboard BIOS takes the fans
  back. Nothing is left overridden after exit.
- Settings are stored in `%APPDATA%\MonitorVentoinhas\settings.json`.
- Because the installer is not digitally signed by default, Windows SmartScreen may show
  "Windows protected your PC" on the first run. See [Troubleshooting](#troubleshooting).

## How to use

### Temperature curve and fan modes

Select a fan in the fan panel and choose one of three modes:

| Mode | Behavior |
|---|---|
| Automatic | Speed follows the curve of the selected source sensor. |
| Manual | Speed stays at the slider percentage; temperature is ignored. |
| BIOS (default) | Control is returned to the motherboard and the app stops writing to the fan. |

In the curve editor you can drag a point to change temperature (X axis) and speed (Y axis),
double-click to add a point, and right-click a point to remove it. The dashed line marks the
current sensor temperature and the resulting target speed. Use **Default curve** to restore
the original five points and **Apply to all** to copy the curve to every fan.

### Profiles

Switch between **Silence**, **Balanced** and **Performance** to apply a complete set of curve
and fan settings. Export a profile to a file to back it up or share it, and import it later on
the same or another machine.

### Thermal protection and fan response

Thermal protection raises all fans to 100% when the CPU or GPU passes its limit and keeps them
there until the temperature drops. The hysteresis band prevents rapid on/off oscillation.
Use the fan response check when a fan reports no RPM: the app applies a test percentage and
then returns control to the BIOS.

### Sensors, cards, charts and alerts

The overview shows temperature cards with sparklines and a card for each RAM slot. The sensor
tree lists every detected sensor with its current, minimum and maximum value. The history
chart plots readings over time, and the selected-sensor chart gives a closer view of one
sensor. Configure alerts per sensor to be notified when a threshold is crossed. The SMBIOS
tab shows system, board, CPU and memory information.

### CSV log and read-only mode

Enable CSV logging to record timestamped temperatures, RPM values and applied fan percentages
for later analysis in Excel or any spreadsheet tool. Enable **read-only mode** when you only
want to monitor: the app reads sensors and logs data but sends no control commands, so fans
keep following the BIOS or another utility.

### Tray, startup and updates

The app can minimize to the system tray and start automatically with Windows. The update
checker reads a small JSON manifest (see `installer/update.json.example`) and offers a link to
the published setup when a newer version is available.

## Troubleshooting

### Windows SmartScreen blocks the installer

The default build is not digitally signed, so Windows may show "Windows protected your PC".
Click **More info** and then **Run anyway**. To remove the warning, sign the installer with a
Code Signing certificate using `installer/sign.ps1`; the steps are in
[CONTRIBUTING.md](CONTRIBUTING.md).

### PawnIO is missing or not working

Open an elevated Command Prompt and run `sc query PawnIO`. The service must be `RUNNING`.
If it is not, reinstall the driver from [namazso.eu](https://namazso.eu/) or run the app setup
again, then reboot. Some security settings, including enforced driver signature policies, may
block the driver. Always launch Monitor de Ventoinhas as administrator.

### A fan reports no RPM

Some fan headers provide PWM control but no tachometer reading. On the author's machine, for
example, motherboard fans #1 and #4 accept control but report no RPM through the ITE IT8613E
chip. This is a hardware limitation, not a bug: use the fan response check to confirm that
the fan reacts. Fans connected directly to the power supply or to external controllers cannot
be controlled. GPU fans may ignore commands below their hardware minimum (around 36%).

### Sensors or fans are not detected

Run the built-in self-test and inspect the report:

```
app\MonitorVentoinhas.exe --selftest C:\path\to\report.txt
```

The file `%APPDATA%\MonitorVentoinhas\sensores-encontrados.txt` shows how fans were matched to
their sensors. Include both when reporting a hardware detection problem.

## Privacy

All settings, logs and reports stay on the local machine in `%APPDATA%\MonitorVentoinhas`.
The app sends no telemetry and does not upload temperatures, fan speeds or sensor data. The
only outbound request is the optional update check, which reads the configured update manifest
and links to the published installer. PawnIO is a separate component with its own terms.

## License

Released under the MIT License. See [LICENSE](LICENSE). Third-party libraries included in the
build keep their own licenses.

## Building from source

Prerequisites: Windows 10/11 x64, LibreHardwareMonitorLib installed locally (for example via
winget) and Inno Setup 6. If the library is installed elsewhere, update the `$lib` path in
`build.ps1` before building.

```
powershell -ExecutionPolicy Bypass -File build.ps1
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer\MonitorVentoinhas.iss
```

`build.ps1` compiles `src\*.cs` with the .NET Framework x64 compiler into
`app\MonitorVentoinhas.exe` and copies the required libraries into `app`. `ISCC.exe` produces
`installer\dist\MonitorVentoinhas-Setup-<version>.exe`. The icon is generated by
`installer\make-icon.ps1`. To sign the result, see [CONTRIBUTING.md](CONTRIBUTING.md).

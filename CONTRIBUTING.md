# Contributing

Thanks for helping improve Monitor de Ventoinhas. This document explains how to build the
project, what code style to follow, how to test on Windows, how to report problems and how to
sign the installer.

## Building

Prerequisites:

- Windows 10 or 11, 64-bit.
- LibreHardwareMonitorLib installed locally (for example with winget). The path is set in the
  `$lib` variable of `build.ps1`; change it if your copy lives somewhere else.
- Inno Setup 6 to build the installer.

From the project root:

```
powershell -ExecutionPolicy Bypass -File build.ps1
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer\MonitorVentoinhas.iss
```

`build.ps1` uses the x64 C# compiler shipped with the .NET Framework in
`C:\Windows\Microsoft.NET\Framework64\v4.0.30319`, compiles all `src\*.cs` files and copies the
runtime libraries into `app`. The installer is written to `installer\dist`. The icon can be
regenerated with `installer\make-icon.ps1`.

When changing the released version, update the version defines in the Inno Setup script and the
assembly information, then rebuild both the executable and the installer. Do not edit generated
binaries or libraries checked in under `app` by hand.

## Code style

- Target .NET Framework / C# WinForms, x64, with the compiler options already used in
  `build.ps1`. Avoid dependencies that require a newer runtime.
- Use four spaces for indentation and keep braces on their own lines, matching the existing
  files.
- Prefer descriptive names, `var` when the type is obvious from the right-hand side, and small
  methods with a single responsibility.
- Keep the comments and UI text consistent with the surrounding code; many existing comments
  and strings are in Brazilian Portuguese, while documentation is in English.
- Separate hardware access from UI code. Never write to a fan from a UI event handler without
  going through the existing fan control layer.
- Always restore fan control to the BIOS on exit or on error paths. Thermal protection and
  read-only mode must keep working after any UI change.
- Keep changes focused and mention hardware-specific behavior in your pull request.

## Testing on Windows

Testing needs a real machine because sensors and fan headers cannot be simulated reliably.

1. Build with the commands above and run `app\MonitorVentoinhas.exe` as administrator.
2. Confirm CPU, motherboard and GPU temperatures, RPM values, RAM slot cards, the sensor tree
   with min/max, and the SMBIOS tab on your hardware.
3. Exercise each fan mode: Automatic, Manual and BIOS. Verify that closing the app returns
   control to the BIOS.
4. Test the curve editor (drag, add, remove, default, apply to all) and each profile, including
   profile export and import.
5. Force thermal protection to trigger and check that hysteresis prevents oscillation.
6. Check alerts, CSV logging, the history chart, the selected-sensor chart, tray behavior,
   Start with Windows, the update check and read-only mode.
7. Run the self-test and keep the report:

   ```
   app\MonitorVentoinhas.exe --selftest C:\path\to\report.txt
   ```

   The file `%APPDATA%\MonitorVentoinhas\sensores-encontrados.txt` shows fan-to-sensor matching.
8. Install the generated setup on a clean Windows profile, including the SmartScreen prompt
   for an unsigned build, and verify uninstall behavior (PawnIO intentionally remains
   installed).

## Opening issues

Search the existing issues first. Include:

- App version and Windows version/build.
- Motherboard model and chipset, CPU, GPU, RAM and how the fans are connected.
- PawnIO version and whether `sc query PawnIO` reports `RUNNING`.
- Exact steps to reproduce, what you expected and what happened.
- The self-test report and `sensores-encontrados.txt`, with any personal data removed.
- Screenshots only when they add information.

Hardware detection problems are hard to reproduce without the report files, so please attach
them. Do not attach private logs containing paths or identifiers you do not want to share.

## Signing the installer

Unsigned setups trigger a SmartScreen warning. To sign the final setup you need a Code Signing
certificate installed in `Cert:\CurrentUser\My` and the Windows Kits `signtool.exe`.

List available code-signing certificates:

```
powershell -ExecutionPolicy Bypass -File installer\sign.ps1 -ListCertificates
```

Sign the most recent setup in `installer\dist` by thumbprint or by subject:

```
powershell -ExecutionPolicy Bypass -File installer\sign.ps1 -Thumbprint "A1B2C3D4E5F60718293A4B5C6D7E8F9012345678"
powershell -ExecutionPolicy Bypass -File installer\sign.ps1 -Subject "Regis"
```

You can also pass `-SetupPath "C:\path\to\MonitorVentoinhas-Setup-1.1.3.exe"` to sign a specific
file. The script locates `signtool.exe` in the common Windows Kits paths, uses SHA-256, adds an
RFC 3161 timestamp from DigiCert and fails with a clear message if no matching certificate is
found. Sign only the final installer, after `ISCC.exe` has produced it, and do not commit
certificates, private keys, token passwords or signed binaries to source control. This project
ships with an unsigned build for development; signing is a release step.

# Senser — Windows touchscreen and convertible support

Senser detects touchscreen hardware, presents device-specific diagnostics, and safely selects exact matching driver packages.

## User-facing controls

- **Включить сенсор**: requests elevation via UAC, enables touchscreen PnP nodes that are explicitly disabled (Code 22), or restarts the Silead MSSL1680 I2C controller if it is already enabled.
- **Тест касания**: opens a dedicated window registered for Windows WM_TOUCH events. It reports actual touch packets and coordinates; a PnP "OK" status alone is not treated as proof of working touch input.
- **Сканировать** refreshes PnP state; **Сохранить отчёт** exports the diagnostic snapshot.

The recovery operation uses only the detected touchscreen's exact PnP instance IDs. It does not target battery, graphics, keyboard or unrelated HID devices.

## Hardware identified on Ematic EWT117

- Silead I2C touchscreen controller: ACPI\MSSL1680, service SileadTouch.
- HID Digitizer child collection: HID\MSSL1680&COL01.
- Kionix devices: ACPI\KIOX010A and ACPI\KIOX020A.
- Intel DPTF manager: ACPI\INT3400.

The presence of the Silead driver and a PnP "OK" status does not establish that physical touch events are arriving. Use the touch test window after recovery. If no WM_TOUCH events arrive, further work must inspect the Silead firmware/configuration, I2C transport, device logs and possible hardware failure. Do not copy random firmware files or replace the current Silead driver without a verified matching package.

## Driver package policy

- Driver catalog matches exact Hardware IDs / Compatible IDs, Windows version and architecture.
- Windows validates signatures and driver ranking during PnPUtil installation.
- No unsigned or guessed SYS/INF package is installed.
- The driver catalog remains empty until a genuine package is verified for the actual device.

## Tests

GitHub Actions runs core unit tests, publishes a single-file x64 Windows EXE, and launches the EXE self-check to validate WMI, PnP enumeration, catalog parsing and PnPUtil availability.

Real touch events, multitouch accuracy, 360-degree posture switching and sleep/resume still require physical testing on the target Ematic EWT117.

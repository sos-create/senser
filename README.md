# Senser — Windows 10 touchscreen support

This repository is for identifying and implementing support for the laptop's touchscreen hardware.

## Current stage

The repository starts with a **read-only hardware diagnostic**. It does not claim to be a touchscreen driver and does not alter the working battery, graphics, or other drivers.

A correct driver package depends on the exact touchscreen controller and its bus/protocol (commonly USB HID or I²C HID). A generic INF must not be forced onto an unknown controller.

## Collect hardware information

1. On the target Windows 10 laptop, download or clone this repository.
2. Open **Windows PowerShell** (not necessarily as Administrator).
3. If script execution is blocked for this process, run:
   `Set-ExecutionPolicy -Scope Process Bypass`
4. Run:
   `.	ools\Collect-SenserDiagnostics.ps1`
5. The script creates a **Senser-Diagnostics-...** folder on the Desktop.
6. Send `diagnostics.txt` (or `diagnostics.json`) from that folder.

The script is read-only. It collects the laptop model, Windows build, relevant Plug and Play devices, Hardware IDs, services, and installed driver details.

## Implementation plan

- Identify the touch controller and exact Hardware ID.
- Confirm whether Windows enumerates it as HID-over-USB, HID-over-I²C, or a vendor-specific device.
- Check whether the existing Windows inbox HID stack already supports it.
- Only if required, implement/package the matching driver and a signed-driver installation workflow.
- Test touch input, multitouch, sleep/resume, device restart, and clean uninstall without modifying battery or graphics drivers.

## Safety

Do not install an INF intended for a different Hardware ID. Do not disable Secure Boot or driver-signature enforcement to test an unverified package.

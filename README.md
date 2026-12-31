# Senser — Windows touchscreen and convertible support

Senser is a Windows 10 x64 project for detecting touchscreen hardware and safely selecting a matching driver package. The goal is a single setup application backed by a catalog of vendor-specific, signed driver packages.

## Implemented in the repository

- Windows desktop setup application (WinForms, .NET 8).
- PnP inventory using Windows WMI: device names, classes, instance IDs, Hardware IDs, Compatible IDs, status, service and installed driver details.
- Touchscreen classification using device naming and the standard HID Digitizers touch-screen usage identifier.
- Driver catalog matcher with Hardware ID / Compatible ID matching, Windows build and architecture checks, INF/CAT existence and INF ID checks.
- Installation through Windows pnputil. Windows validates the package signature and driver ranking; Senser does not force a lower-ranked driver.
- JSON diagnostics export.
- Self-tests for ID matching, unknown-device rejection, architecture/build mismatch and path traversal.
- GitHub Actions workflow to build a single-file Windows x64 setup application and publish it as an artifact.

## Important current limitation

The catalog at drivers/catalog.json is intentionally empty. No genuine OEM touchscreen driver package has been added because the target controller and its redistribution/signing conditions have not yet been verified. Therefore the current application can scan and identify equipment, but it will not install a new touchscreen driver until an exact, legitimate package is added to the catalog.

This is deliberate: a single generic kernel driver cannot safely support every USB HID, I²C HID and vendor-specific controller. Standard HID devices should continue to use the Windows inbox driver stack where that is already correct.

## Build

Open the solution on Windows with .NET 8 SDK, or run the repository GitHub Actions workflow. It runs the core self-tests and publishes Senser-Setup-win-x64.exe as a workflow artifact.

## Use

1. Download and extract the Senser-Setup-win-x64 workflow artifact.
2. Run Senser-Setup-win-x64.exe as administrator.
3. Review the detected touchscreen and related PnP devices.
4. Save the JSON report and provide it when the catalog has no matching driver.
5. The install button only proceeds when a catalog package matches the selected touchscreen. Windows still decides whether the signed driver package is acceptable.

## Scope and safety

- Do not change battery or graphics drivers; they are outside this project's scope.
- Do not disable Secure Boot or driver-signature enforcement.
- Do not install a package for an unknown Hardware ID.
- Do not disable all HID devices, keyboards, mice or touchpads.
- Keep the original OEM driver available for recovery.
- Touch input, multitouch, rotation, hinge posture, keyboard suppression, sleep/resume and real hardware operation still require validation on the target laptop.

See docs/CONVERTIBLE_SUPPORT.md and docs/DRIVER_CATALOG.md for the hardware architecture and package format.

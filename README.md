# Senser — Windows touchscreen and convertible support

Senser is a Windows 10 x64 project for detecting touchscreen hardware and safely selecting a matching driver package.

## Implemented

- Windows desktop setup application (WinForms, .NET 8).
- PnP inventory using Windows WMI: device names, classes, instance IDs, Hardware IDs, Compatible IDs, status, service and installed driver details.
- Touchscreen classification using device naming and standard HID Digitizers usage identifiers.
- Silead MSSL1680 child-to-parent association, so a working ACPI controller is not incorrectly reported as a missing touchscreen driver.
- Device advice for Kionix KIOX010A/KIOX020A sensors and Intel INT3400 DPTF, with Microsoft Update Catalog references and cautious handling of platform dependencies.
- Driver catalog matcher with Hardware ID / Compatible ID matching, Windows build and architecture checks, INF/CAT existence and INF ID checks.
- Install eligibility policy that blocks non-touch devices and mismatched IDs.
- Package installation via Windows pnputil after explicit user confirmation.
- JSON diagnostics export.
- Automated core self-tests and a Windows EXE smoke test for WMI enumeration, catalog deployment and pnputil availability.

## Important limitation

The catalog at drivers/catalog.json is intentionally empty. No genuine OEM touchscreen driver package has been added because the target controller and its redistribution/signing conditions have not yet been verified. Therefore Senser can scan and identify equipment, but it will not install a new touchscreen driver until an exact, legitimate package is added to the catalog.

The tests use placeholder INF/CAT files only to validate matching logic. They do not prove that a real driver is signed or functional. Windows validates the actual package during installation.

## Build and tests

The GitHub Actions workflow:
1. Builds the core self-tests.
2. Runs the matching and safety tests.
3. Publishes the self-contained Windows x64 EXE.
4. Runs the published EXE with --self-check on a Windows runner, testing WMI PnP enumeration, catalog loading and pnputil availability.
5. Uploads the EXE and driver catalog as an artifact.

## Use

Run Senser-Setup.exe normally to review hardware and save the JSON report. Start it as administrator only when you intend to install a driver package. The installation button proceeds only for devices with a verified catalog match. Windows still decides whether the signed driver package is acceptable.

## Scope and safety

- Battery and graphics drivers are outside this project's scope and are not targeted.
- Do not disable Secure Boot or driver-signature enforcement.
- Do not install a package for an unknown Hardware ID.
- Do not disable all HID devices, keyboards, mice or touchpads.
- Keep the original OEM driver available for recovery.
- Touch input, multitouch, rotation, hinge posture, keyboard suppression, sleep/resume and real hardware operation still require validation on the target laptop.

See docs/CONVERTIBLE_SUPPORT.md, docs/DRIVER_CATALOG.md and docs/DEVICE_ADVISOR.md for hardware architecture, package format and device-specific recommendations.

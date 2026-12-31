# Senser driver catalog

## Current behavior

The Windows application scans Plug and Play devices and identifies touchscreens using device names and the standard HID Digitizers touch-screen usage ID. It compares the detected Hardware IDs / Compatible IDs with drivers/catalog.json.

A package is eligible only when all of the following are true:

- The device is identified as a touchscreen.
- The package is enabled and targets the detected Windows build and architecture.
- A device ID matches an explicitly listed ID (or a deliberately narrow trailing-prefix wildcard).
- The INF file contains the concrete matched ID.
- The INF references the catalog file declared by the package.
- Both files remain inside the local drivers directory.

When the user confirms installation, Senser calls Windows pnputil.exe /add-driver <file.inf> /install. Windows remains responsible for validating the driver package signature, ranking the driver, and deciding whether it is suitable. Senser does not disable signature enforcement or force a lower-ranked driver.

## Package layout

Add each redistributable OEM package under its own folder, preserving the vendor's original INF, CAT, SYS and other required files:

    drivers/
      catalog.json
      vendor-controller/
        touch.inf
        touch.cat
        touch.sys

Then add a package record to catalog.json:

    {
      "id": "vendor-controller-touch",
      "name": "Vendor Controller Touch Driver",
      "provider": "Hardware vendor",
      "version": "1.0.0.0",
      "deviceType": "Touchscreen",
      "architecture": "x64",
      "minWindowsBuild": 10240,
      "maxWindowsBuild": 19045,
      "infPath": "vendor-controller/touch.inf",
      "catalogPath": "vendor-controller/touch.cat",
      "enabled": true,
      "supportedHardwareIds": [
        "HID\\VID_1234&PID_5678"
      ],
      "supportedCompatibleIds": [],
      "notes": "Use only after verifying the vendor's redistribution terms."
    }

The example IDs and file names are placeholders, not real drivers. Do not copy this example record into production without replacing it with verified hardware IDs and a genuine signed driver package.

## Safety rules

- Never use a package whose supported IDs have not been verified against the actual INF.
- Never download a random SYS/INF from an untrusted driver site.
- Do not use wildcard matching broader than a vendor/product prefix.
- Do not alter battery, graphics, keyboard, mouse, or unrelated device drivers from the touchscreen catalog.
- Do not use test-signing, disable Secure Boot, or disable driver-signature enforcement.
- Keep the original OEM driver available for recovery through Windows Device Manager / Driver Roll Back.

## Remaining hardware validation

A successful pnputil exit code confirms that Windows accepted the package command; it does not prove that the panel registers real touches. Validate actual single-touch, multi-touch, edge accuracy, rotation mapping, sleep/resume, and recovery on the target device.

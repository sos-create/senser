# Touchscreen recovery and validation

## Why PnP "OK" is not sufficient

The Ematic EWT117 diagnostic report lists:
- ACPI controller ACPI\MSSL1680 with provider Sileadinc.com, service SileadTouch, version 18.48.49.969, INF oem13.inf and ConfigManagerErrorCode 0.
- HID Digitizer collection HID\MSSL1680&COL01 with the standard Windows HID input driver and ConfigManagerErrorCode 0.

These fields show that Windows enumerates the controller and child device without a Configuration Manager problem. They do not prove that the controller is emitting touch reports.

## Recovery button

The app requests elevation through UAC. It reads the current PnP inventory and plans a narrowly scoped operation:
- If the exact touchscreen controller or its HID child has Code 22 (disabled), run pnputil /enable-device for that exact instance ID.
- If the Silead controller and child are already enabled with Code 0, run pnputil /restart-device on the exact ACPI\MSSL1680 controller.
- For a non-Silead display, restart the detected touchscreen instance only.
- If the device has another PnP problem code, do not force-enable it.

PnPUtil enable/restart operations require an elevated process. The commands /enable-device and /restart-device are available from Windows 10 version 2004. The EWT117 report is Windows 10 build 19045.

## Touch input test

The dedicated test window calls RegisterTouchWindow and reads WM_TOUCH packets with GetTouchInputInfo. It reports received touch points and client-area coordinates. It does not count ordinary mouse clicks as touch input.

If no WM_TOUCH packets are received after restarting the controller, the remaining diagnosis is lower-level: Silead firmware/configuration, I2C transport, device event logs or a physical panel/controller fault. PnP status alone is insufficient to distinguish these causes.

## Scope

Only touchscreen PnP instance IDs are enabled or restarted. Battery, graphics, keyboard and unrelated devices are never selected by the recovery planner.

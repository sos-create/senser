# Device matching and recommendations

## Silead MSSL1680 touchscreen

Some I2C touch devices enumerate both:

- a child HID Digitizer collection such as HID\MSSL1680&COL01, using the Windows HID input stack; and
- the ACPI controller node ACPI\MSSL1680, serviced by the OEM SileadTouch driver.

The HID collection must not be treated as evidence that the controller driver is missing. Senser associates the child collection with the healthy ACPI controller and reports the installed provider, version and INF. It must not prompt the user to replace a working controller driver merely because the child collection has no catalog entry.

## Kionix accelerometers

The ACPI IDs ACPI\KIOX010A and ACPI\KIOX020A identify Kionix 3-axis accelerometer devices; the latter is the keyboard-side accelerometer. Microsoft Update Catalog lists Kionix driver packages for Windows 10, including version 1.1.1.6 for Windows 10 version 1903 and later. Senser can identify these devices and open the Microsoft catalog result, but the package is not bundled or automatically installed until its downloaded CAB, INF and CAT have been validated and included in a tested release.

## Intel DPTF

ACPI\INT3400 identifies the Intel Dynamic Platform and Thermal Framework manager device. Microsoft Update Catalog has an older package candidate for this ID. DPTF is a coordinated platform stack, not an isolated HID/touch driver. Senser therefore reports the missing device and links to the catalog entry but does not install that old manager package independently of the OEM DPTF components.

## Safety

- Only exact Hardware IDs are used for package eligibility.
- A catalog page or an ID match is a recommendation, not proof that a package has been downloaded, signed or tested.
- Windows validates the actual INF/CAT package when installed with PnPUtil.
- Battery and graphics drivers remain outside Senser's scope.

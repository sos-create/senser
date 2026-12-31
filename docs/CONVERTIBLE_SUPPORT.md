# Convertible 2-in-1 support (Windows 10)

## Target behavior

Senser is intended to support the complete convertible input/orientation path, not only touch input:

1. Touch digitizer: single touch, multitouch, correct screen-coordinate mapping.
2. Display orientation: portrait, landscape, portrait-flipped, landscape-flipped (0/90/180/270 degrees), with stable filtering/hysteresis to prevent rotation jitter.
3. Form-factor / hinge state: detect when the display is folded back into tablet posture, using the device's actual ACPI/GPIO/HID/firmware signal.
4. Built-in keyboard and touchpad: suppress accidental input in tablet posture and restore input in laptop posture, while preserving external USB/Bluetooth keyboards and mice.

## Important separation of hardware signals

These are related features, but they are not one generic driver:

- Touch normally uses the Windows HID stack (USB HID or I²C HID) plus the controller's firmware/descriptor and, if needed, a vendor driver.
- Rotation is normally supplied by an integrated accelerometer / Simple Orientation sensor through the Windows sensor platform. A gyroscope is not mandatory for basic four-way screen rotation.
- Hinge / convertible posture may be exposed by an ACPI device, GPIO controller/injection driver, HID switch, embedded controller (EC), or vendor service. A Hall sensor or hinge switch is possible, but must be confirmed from device enumeration.
- Keyboard/touchpad suppression may be handled by firmware/EC itself. Windows' ConvertibleSlateMode mechanism is a separate form-factor hint and is not proof that the built-in keyboard will be electrically disabled.

## Windows 10 integration plan

### A. Touch
- Identify the digitizer's exact Hardware IDs and transport (USB HID, I²C HID, or vendor-specific).
- Prefer the in-box HID/I²C-HID stack when the device descriptor is standards-compliant.
- Add a model-specific INF only when the exact controller and required driver package are known.
- Validate single-touch, multitouch, edge accuracy, sleep/resume, rotation coordinate mapping, and device restart.

### B. Orientation
- Identify the integrated sensor and its Hardware IDs, service, and driver.
- Confirm that Windows exposes a Simple Orientation / accelerometer sensor to the sensor platform.
- Use Windows sensor class support when the hardware reports a supported HID sensor protocol. Do not invent gyroscope hardware or install a generic sensor INF.
- Test all four orientations, face-up/down transitions, rotation lock, and stability. Apply a dead-band / dwell time to avoid rapid flips near thresholds.

### C. Convertible posture and keyboard
- Identify the actual posture signal first: GPIO Laptop or Slate Indicator, ACPI device, HID switch, EC event, or vendor-specific device.
- If the platform provides a documented GPIO/ACPI interface, implement the appropriate supported driver/service integration and report the laptop/slate state through the Windows 10 convertible mechanism.
- Do not disable the entire keyboard class or all HID devices. Only the internal keyboard/touchpad should be affected; external input must remain available.
- Prefer the device's existing firmware/EC safety behavior when it already disables the internal keyboard at the correct hinge angle.
- Add debounce and recovery handling so a transient sensor event cannot leave the keyboard disabled.

## Safety and scope

This repository must not overwrite the working battery or graphics drivers. It must not force a driver onto an unknown Hardware ID, change Secure Boot, disable signature enforcement, or disable all keyboards/touch devices. Any installer must have a clear rollback/uninstall path.

## Current implementation status

- [x] Read-only Windows PnP diagnostic script.
- [x] Design requirements documented.
- [ ] Exact touchscreen Hardware ID and transport confirmed.
- [ ] Exact orientation sensor identified and tested.
- [ ] Hinge/posture source identified.
- [ ] Keyboard/touchpad ownership (firmware vs Windows) confirmed.
- [ ] Model-specific driver/service implementation.
- [ ] Windows 10 build and hardware tests.
- [ ] Signed installer and uninstall verification.

A working driver package cannot be responsibly generated until the diagnostics identify the hardware. This is a hardware dependency, not a cosmetic missing step.

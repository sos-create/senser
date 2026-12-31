# Senser full convertible diagnostics — Windows 10 / PowerShell 5.1
# Read-only. Does not install, remove, disable, or modify any device or setting.
$ErrorActionPreference = "SilentlyContinue"
$stamp = Get-Date -Format "yyyyMMdd-HHmmss"
$outDir = Join-Path ([Environment]::GetFolderPath("Desktop")) "Senser-Full-Diagnostics-$stamp"
New-Item -ItemType Directory -Path $outDir -Force | Out-Null

$computer = Get-CimInstance Win32_ComputerSystem | Select-Object Manufacturer, Model, SystemType
$os = Get-CimInstance Win32_OperatingSystem | Select-Object Caption, Version, BuildNumber, OSArchitecture
$slatePath = "HKLM:\SYSTEM\CurrentControlSet\Control\PriorityControl"
$slateMode = $null
try { $slateMode = (Get-ItemProperty -Path $slatePath -Name ConvertibleSlateMode -ErrorAction Stop).ConvertibleSlateMode } catch {}

$terms = @(
    "touch", "digitizer", "hid", "i2c", "sensor", "accelerometer", "gyroscope",
    "gyro", "orientation", "inclinometer", "gpio", "slate", "tablet", "hinge",
    "hall", "keyboard", "touchpad", "trackpad", "acpi", "embedded controller",
    "goodix", "elan", "focal", "wacom", "silead"
)

$all = @(Get-PnpDevice -PresentOnly)
$devices = foreach ($d in $all) {
    $hay = (@($d.FriendlyName, $d.Class, $d.InstanceId, $d.Status) -join " ").ToLowerInvariant()
    $include = $false
    foreach ($t in $terms) { if ($hay.Contains($t)) { $include = $true; break } }
    if (-not $include -and $d.Class -notin @("HIDClass","Sensor","Keyboard","Mouse","System","USB","SoftwareComponent")) { continue }

    $hw = @(); $compat = @(); $service = $null; $parent = $null; $bus = $null
    try { $hw = @(Get-PnpDeviceProperty -InstanceId $d.InstanceId -KeyName "DEVPKEY_Device_HardwareIds").Data } catch {}
    try { $compat = @(Get-PnpDeviceProperty -InstanceId $d.InstanceId -KeyName "DEVPKEY_Device_CompatibleIds").Data } catch {}
    try { $service = (Get-PnpDeviceProperty -InstanceId $d.InstanceId -KeyName "DEVPKEY_Device_Service").Data } catch {}
    try { $parent = (Get-PnpDeviceProperty -InstanceId $d.InstanceId -KeyName "DEVPKEY_Device_Parent").Data } catch {}
    try { $bus = (Get-PnpDeviceProperty -InstanceId $d.InstanceId -KeyName "DEVPKEY_Device_BusTypeGuid").Data } catch {}
    $drv = Get-CimInstance Win32_PnPSignedDriver | Where-Object { $_.DeviceID -eq $d.InstanceId } | Select-Object -First 1 DeviceName, DriverProviderName, DriverVersion, DriverDate, InfName

    [pscustomobject]@{
        Name = $d.FriendlyName
        Class = $d.Class
        Status = $d.Status
        InstanceId = $d.InstanceId
        HardwareIds = $hw
        CompatibleIds = $compat
        Service = $service
        Parent = $parent
        BusTypeGuid = $bus
        Driver = $drv
    }
}

$report = [pscustomobject]@{
    Created = (Get-Date).ToString("o")
    Computer = $computer
    OperatingSystem = $os
    ConvertibleSlateModeRegistryValue = $slateMode
    PresentPnPDeviceCount = $all.Count
    RelevantDevices = @($devices)
}
$report | ConvertTo-Json -Depth 9 | Set-Content (Join-Path $outDir "diagnostics.json") -Encoding UTF8

$lines = New-Object System.Collections.Generic.List[string]
$lines.Add("SENSER FULL CONVERTIBLE DIAGNOSTICS")
$lines.Add("Created: $(Get-Date -Format o)")
$lines.Add("Computer: $($computer.Manufacturer) $($computer.Model) / $($computer.SystemType)")
$lines.Add("OS: $($os.Caption) $($os.Version), build $($os.BuildNumber), $($os.OSArchitecture)")
$lines.Add("ConvertibleSlateMode registry value: $slateMode (0=slate, 1=laptop; missing means not configured)")
$lines.Add("Present PnP device count: $($all.Count)")
foreach ($d in $devices) {
    $lines.Add("")
    $lines.Add("============================================================")
    $lines.Add("Name: $($d.Name)")
    $lines.Add("Class: $($d.Class) | Status: $($d.Status)")
    $lines.Add("InstanceId: $($d.InstanceId)")
    $lines.Add("HardwareIds: $($d.HardwareIds -join '; ')")
    $lines.Add("CompatibleIds: $($d.CompatibleIds -join '; ')")
    $lines.Add("Service: $($d.Service)")
    $lines.Add("Parent: $($d.Parent)")
    $lines.Add("BusTypeGuid: $($d.BusTypeGuid)")
    if ($d.Driver) { $lines.Add("Driver: $($d.Driver.DriverProviderName) | $($d.Driver.DriverVersion) | $($d.Driver.InfName)") }
}
$lines | Set-Content (Join-Path $outDir "diagnostics.txt") -Encoding UTF8
Write-Host ""
Write-Host "Saved: $outDir" -ForegroundColor Green
Write-Host "Send diagnostics.txt and diagnostics.json."
Write-Host "Read-only: no device or Windows setting was changed."

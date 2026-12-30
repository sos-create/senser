# Senser hardware diagnostics for Windows 10 / PowerShell 5.1
# Read-only: this script does not install, remove, or modify drivers.
$ErrorActionPreference = "SilentlyContinue"

$stamp = Get-Date -Format "yyyyMMdd-HHmmss"
$outDir = Join-Path ([Environment]::GetFolderPath("Desktop")) "Senser-Diagnostics-$stamp"
New-Item -ItemType Directory -Path $outDir -Force | Out-Null

$patterns = @(
    "touch", "digitizer", "pen", "stylus", "hid", "i2c",
    "sensor", "accelerometer", "gyroscope", "gyro",
    "goodix", "elan", "focal", "wacom", "silead", "elan"
)

$devices = @(Get-PnpDevice -PresentOnly | ForEach-Object {
    $d = $_
    $ids = @()
    try {
        $ids = @(Get-PnpDeviceProperty -InstanceId $d.InstanceId -KeyName "DEVPKEY_Device_HardwareIds").Data
    } catch {}
    $compatible = @()
    try {
        $compatible = @(Get-PnpDeviceProperty -InstanceId $d.InstanceId -KeyName "DEVPKEY_Device_CompatibleIds").Data
    } catch {}
    $service = $null
    try {
        $service = (Get-PnpDeviceProperty -InstanceId $d.InstanceId -KeyName "DEVPKEY_Device_Service").Data
    } catch {}
    $driver = $null
    try {
        $driver = Get-CimInstance Win32_PnPSignedDriver -Filter ("DeviceID='" + ($d.InstanceId -replace "\\","\\") + "'") |
            Select-Object -First 1 DeviceName, DriverProviderName, DriverVersion, DriverDate, InfName
    } catch {}

    [pscustomobject]@{
        Name = $d.FriendlyName
        Class = $d.Class
        Status = $d.Status
        InstanceId = $d.InstanceId
        HardwareIds = $ids
        CompatibleIds = $compatible
        Service = $service
        Driver = $driver
    }
})

$selected = @($devices | Where-Object {
    $haystack = (@($_.Name, $_.Class, $_.InstanceId, ($_.HardwareIds -join " "), ($_.CompatibleIds -join " ")) -join " ").ToLowerInvariant()
    $match = $false
    foreach ($p in $patterns) { if ($haystack.Contains($p)) { $match = $true; break } }
    $match -or $_.Class -in @("HIDClass", "Sensor", "System", "Mouse", "USB")
})

$system = Get-CimInstance Win32_ComputerSystem | Select-Object Manufacturer, Model, SystemType
$os = Get-CimInstance Win32_OperatingSystem | Select-Object Caption, Version, BuildNumber, OSArchitecture
$display = Get-CimInstance Win32_DesktopMonitor | Select-Object Name, PNPDeviceID, ScreenWidth, ScreenHeight

[pscustomobject]@{
    Created = (Get-Date).ToString("o")
    Computer = $system
    OperatingSystem = $os
    Display = $display
    RelevantDevices = $selected
} | ConvertTo-Json -Depth 8 | Set-Content -Path (Join-Path $outDir "diagnostics.json") -Encoding UTF8

$lines = New-Object System.Collections.Generic.List[string]
$lines.Add("SENSER DIAGNOSTICS")
$lines.Add("Created: $(Get-Date)")
$lines.Add("Computer: $($system.Manufacturer) $($system.Model)")
$lines.Add("OS: $($os.Caption) $($os.Version) build $($os.BuildNumber) $($os.OSArchitecture)")
$lines.Add("")
$lines.Add("DEVICES (name | class | status | instance ID | hardware IDs | service | driver)")
foreach ($d in $selected) {
    $lines.Add("------------------------------------------------------------")
    $lines.Add("Name: $($d.Name)")
    $lines.Add("Class: $($d.Class) | Status: $($d.Status)")
    $lines.Add("InstanceId: $($d.InstanceId)")
    $lines.Add("HardwareIds: $($d.HardwareIds -join '; ')")
    $lines.Add("CompatibleIds: $($d.CompatibleIds -join '; ')")
    $lines.Add("Service: $($d.Service)")
    if ($d.Driver) {
        $lines.Add("Driver: $($d.Driver.DriverProviderName) | $($d.Driver.DriverVersion) | $($d.Driver.InfName)")
    }
}
$lines | Set-Content -Path (Join-Path $outDir "diagnostics.txt") -Encoding UTF8

Write-Host ""
Write-Host "Diagnostics saved to: $outDir" -ForegroundColor Green
Write-Host "Send diagnostics.txt (or diagnostics.json) from that folder."
Write-Host "No drivers or Windows settings were changed."

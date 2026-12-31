namespace Senser.Core;

public sealed record DeviceAssessment(
    string DisplayName,
    string Recommendation,
    bool PnpStatusOk,
    string? CurrentDriverSummary = null,
    string? CatalogUrl = null);

public static class DeviceAdvisor
{
    private const string KionixCatalogUrl =
        "https://catalog.update.microsoft.com/Search.aspx?q=Kionix%201.1.1.6";

    private const string IntelDptfCatalogUrl =
        "https://www.catalog.update.microsoft.com/ScopedViewInline.aspx?updateid=214a8f22-8c38-47e2-84eb-559005ce409e";

    public static DeviceAssessment Assess(
        HardwareDevice device,
        IReadOnlyCollection<HardwareDevice> inventory)
    {
        if (DeviceClassifier.IsTouchscreen(device))
        {
            var controller = FindInstalledSileadController(device, inventory);
            if (controller is not null)
            {
                return new DeviceAssessment(
                    string.IsNullOrWhiteSpace(device.Name) ? "Silead HID touchscreen" : device.Name,
                    "Windows видит сенсорный экран и установленный драйвер, но это не доказывает, что контроллер передаёт касания. Нужна проверка ввода.",
                    true,
                    FormatDriver(controller));
            }

            if (IsHealthy(device) && !string.IsNullOrWhiteSpace(device.DriverProvider))
            {
                return new DeviceAssessment(
                    device.Name,
                    "Windows сообщает статус PnP OK и установленный драйвер. Физическое получение касаний ещё не проверено.",
                    true,
                    FormatDriver(device));
            }

            return new DeviceAssessment(
                string.IsNullOrWhiteSpace(device.Name) ? "Сенсорный экран" : device.Name,
                device.ConfigManagerErrorCode == 0
                    ? "HID-экран обнаружен; для выбора OEM-драйвера требуется связать его с родительским контроллером."
                    : "Сенсорный экран сообщает об ошибке устройства. Совместимый OEM-пакет пока не определён.",
                false);
        }

        if (HasHardwareId(device, "KIOX010A"))
            return AssessKionix(device, "Kionix 3-осевой акселерометр");

        if (HasHardwareId(device, "KIOX020A"))
            return AssessKionix(device, "Kionix 3-осевой акселерометр клавиатурной части");

        if (HasHardwareId(device, "INT3400"))
        {
            if (IsHealthy(device))
            {
                return new DeviceAssessment(
                    "Intel Dynamic Platform and Thermal Framework (DPTF)",
                    "Устройство DPTF установлено; Windows сообщает статус PnP OK.",
                    true,
                    FormatDriver(device));
            }

            return new DeviceAssessment(
                "Intel Dynamic Platform and Thermal Framework (DPTF)",
                "Отсутствует драйвер узла ACPI INT3400 (код 28). В Microsoft Update Catalog есть пакет DPTF 8.3.10205.4743 для этого ID, но его нельзя ставить изолированно без проверки совместимости всего OEM-набора DPTF.",
                false,
                CatalogUrl: IntelDptfCatalogUrl);
        }

        if (device.ConfigManagerErrorCode != 0)
        {
            return new DeviceAssessment(
                string.IsNullOrWhiteSpace(device.Name) ? device.InstanceId : device.Name,
                "Устройство сообщает код ошибки " + device.ConfigManagerErrorCode +
                ". Автоматический подбор не выполнялся: точный пакет не подтверждён.",
                false);
        }

        return new DeviceAssessment(
            string.IsNullOrWhiteSpace(device.Name) ? device.InstanceId : device.Name,
            "Устройство перечислено для диагностики; менять его драйвер не требуется.",
            IsHealthy(device),
            string.IsNullOrWhiteSpace(device.DriverProvider) ? null : FormatDriver(device));
    }

    private static DeviceAssessment AssessKionix(HardwareDevice device, string displayName)
    {
        if (IsHealthy(device))
        {
            return new DeviceAssessment(
                displayName,
                "Windows сообщает статус PnP OK и установленный драйвер датчика.",
                true,
                FormatDriver(device));
        }

        return new DeviceAssessment(
            displayName,
            "Драйвер Kionix отсутствует (код " + device.ConfigManagerErrorCode +
            "). Microsoft Update Catalog содержит x64-пакет Kionix 1.1.1.6 от 02.10.2019 для Windows 10 версии 1903 и новее. Точный Hardware ID нужно сверить с INF самого скачанного пакета. Пакет пока не встроен в Senser и не устанавливался.",
            false,
            CatalogUrl: KionixCatalogUrl);
    }

    private static HardwareDevice? FindInstalledSileadController(
        HardwareDevice touchscreen,
        IReadOnlyCollection<HardwareDevice> inventory)
    {
        var mentionsSilead =
            touchscreen.InstanceId.Contains("MSSL1680", StringComparison.OrdinalIgnoreCase) ||
            touchscreen.HardwareIds.Any(id =>
                id.Contains("MSSL1680", StringComparison.OrdinalIgnoreCase));

        if (!mentionsSilead)
            return null;

        return inventory.FirstOrDefault(device =>
            device.InstanceId.StartsWith(@"ACPI\MSSL1680\", StringComparison.OrdinalIgnoreCase) &&
            IsHealthy(device) &&
            !string.IsNullOrWhiteSpace(device.DriverProvider));
    }

    private static bool HasHardwareId(HardwareDevice device, string token) =>
        device.InstanceId.Contains(token, StringComparison.OrdinalIgnoreCase) ||
        device.HardwareIds.Any(id => id.Contains(token, StringComparison.OrdinalIgnoreCase)) ||
        device.CompatibleIds.Any(id => id.Contains(token, StringComparison.OrdinalIgnoreCase));

    private static bool IsHealthy(HardwareDevice device) =>
        device.ConfigManagerErrorCode == 0 &&
        device.Status.Equals("OK", StringComparison.OrdinalIgnoreCase);

    private static string FormatDriver(HardwareDevice device)
    {
        var provider = string.IsNullOrWhiteSpace(device.DriverProvider)
            ? "поставщик не указан"
            : device.DriverProvider;
        var version = string.IsNullOrWhiteSpace(device.DriverVersion)
            ? "версия не указана"
            : device.DriverVersion;
        var inf = string.IsNullOrWhiteSpace(device.InfName)
            ? ""
            : ", " + device.InfName;

        return provider + " " + version + inf;
    }
}

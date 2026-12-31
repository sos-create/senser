using System.Diagnostics;
using Senser.Core;

namespace Senser.Setup;

internal sealed record TouchscreenRecoveryResult(
    bool Success,
    string Message,
    IReadOnlyList<string> Log);

internal static class TouchscreenRecovery
{
    public static TouchscreenRecoveryResult Execute()
    {
        var log = new List<string>();

        if (!OperatingSystem.IsWindows())
            return new(false, "Эта операция доступна только в Windows.", log);

        if (!IsAdministrator())
            return new(false, "Для включения или перезапуска сенсорного устройства требуются права администратора.", log);

        var build = Environment.OSVersion.Version.Build;
        if (build < 19041)
        {
            return new(false,
                "Команды включения и перезапуска устройств через PnPUtil доступны начиная с Windows 10 версии 2004. Обнови Windows 10 до поддерживаемой сборки.",
                log);
        }

        HardwareSnapshot snapshot;
        try
        {
            snapshot = HardwareScanner.Scan();
        }
        catch (Exception ex)
        {
            return new(false, "Не удалось прочитать список устройств: " + ex.Message, log);
        }

        var plan = TouchscreenRecoveryPlanner.CreatePlan(snapshot.Devices);
        if (plan.Count == 0)
        {
            var touchDevices = snapshot.Devices
                .Where(DeviceClassifier.IsTouchscreen)
                .ToArray();

            var details = touchDevices.Length == 0
                ? "Windows не перечисляет сенсорный HID-экран. Включать нечего."
                : "Сенсорное устройство сообщает ошибку PnP, отличную от состояния «отключено». Команда включения не поможет; проверь код ошибки и драйвер контроллера.";

            return new(false, details, log);
        }

        foreach (var action in plan)
        {
            var result = RunPnPUtil(action.Command, action.InstanceId);
            log.Add(action.Command + " " + action.InstanceId +
                    " — exit " + result.ExitCode +
                    Environment.NewLine + result.Output);

            if (result.ExitCode != 0)
            {
                return new(false,
                    "Windows отказалась выполнить операцию для " + action.InstanceId +
                    ". Код pnputil: " + result.ExitCode + Environment.NewLine + result.Output,
                    log);
            }
        }

        Thread.Sleep(1500);

        HardwareSnapshot after;
        try
        {
            after = HardwareScanner.Scan();
        }
        catch (Exception ex)
        {
            return new(false, "Команда выполнена, но повторное чтение устройств не удалось: " + ex.Message, log);
        }

        var stillDisabled = after.Devices.FirstOrDefault(device =>
            plan.Any(action => action.InstanceId.Equals(device.InstanceId, StringComparison.OrdinalIgnoreCase)) &&
            device.ConfigManagerErrorCode == 22);

        if (stillDisabled is not null)
        {
            return new(false,
                "Windows выполнила команду, но устройство осталось отключённым: " + stillDisabled.InstanceId,
                log);
        }

        var actionName = plan[0].Command == "enable-device"
            ? "Windows включила отключённое сенсорное устройство."
            : "Windows перезапустила контроллер сенсорного экрана.";

        return new(true,
            actionName + Environment.NewLine +
            "Теперь открой «Тест касания» и проверь, появляются ли точки при прикосновении. Статус PnP сам по себе не подтверждает, что контроллер передаёт координаты касаний.",
            log);
    }

    private static ProcessResult RunPnPUtil(string command, string instanceId)
    {
        var startInfo = new ProcessStartInfo("pnputil.exe")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        startInfo.ArgumentList.Add("/" + command);
        startInfo.ArgumentList.Add(instanceId);

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Не удалось запустить pnputil.exe.");

        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(30000))
        {
            process.Kill(entireProcessTree: true);
            return new ProcessResult(-1, "pnputil превысил лимит ожидания 30 секунд.");
        }

        return new ProcessResult(
            process.ExitCode,
            (stdout.GetAwaiter().GetResult() + Environment.NewLine +
             stderr.GetAwaiter().GetResult()).Trim());
    }

    private static bool IsAdministrator()
    {
        using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
        return new System.Security.Principal.WindowsPrincipal(identity)
            .IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
    }

    private sealed record ProcessResult(int ExitCode, string Output);
}

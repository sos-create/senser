using System.Diagnostics;
using System.Security.Principal;
using System.Text.Json;
using Senser.Core;

namespace Senser.Setup;

internal sealed class MainForm : Form
{
    private readonly DataGridView _grid = new();
    private readonly TextBox _log = new();
    private readonly Label _status = new();
    private readonly Button _scanButton = new() { Text = "Сканировать", AutoSize = true };
    private readonly Button _enableTouchButton = new() { Text = "Включить сенсор", AutoSize = true };
    private readonly Button _touchTestButton = new() { Text = "Тест касания", AutoSize = true };
    private readonly Button _installButton = new() { Text = "Установить драйвер", AutoSize = true };
    private readonly Button _exportButton = new() { Text = "Сохранить отчёт", AutoSize = true };
    private readonly string _driversRoot = Path.Combine(AppContext.BaseDirectory, "drivers");
    private HardwareSnapshot? _snapshot;
    private DriverCatalog _catalog = new();
    private readonly List<DeviceEntry> _entries = [];

    public MainForm()
    {
        Text = "Senser — установка и диагностика сенсорного оборудования";
        Width = 1120;
        Height = 720;
        MinimumSize = new Size(900, 600);
        StartPosition = FormStartPosition.CenterScreen;

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(8, 7, 8, 4),
            WrapContents = false
        };
        toolbar.Controls.AddRange([
            _scanButton, _enableTouchButton, _touchTestButton, _installButton, _exportButton
        ]);

        _status.Dock = DockStyle.Top;
        _status.Height = 36;
        _status.Padding = new Padding(10, 8, 8, 4);
        _status.Text = "Готов к диагностике.";

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.MultiSelect = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        _grid.RowHeadersVisible = false;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Name", HeaderText = "Устройство", Width = 230 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Class", HeaderText = "Класс", Width = 95 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "InstanceId", HeaderText = "Идентификатор устройства", Width = 310 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", HeaderText = "Состояние", Width = 90 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Driver", HeaderText = "Драйвер / результат подбора", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });

        _log.Dock = DockStyle.Bottom;
        _log.Height = 145;
        _log.Multiline = true;
        _log.ReadOnly = true;
        _log.ScrollBars = ScrollBars.Vertical;
        _log.BackColor = SystemColors.Window;
        _log.Font = new Font("Consolas", 9F);

        Controls.Add(_grid);
        Controls.Add(_log);
        Controls.Add(_status);
        Controls.Add(toolbar);

        _scanButton.Click += async (_, _) => await ScanAsync();
        _enableTouchButton.Click += async (_, _) => await RestoreTouchscreenAsync();
        _touchTestButton.Click += (_, _) => new TouchInputTestForm().ShowDialog(this);
        _installButton.Click += async (_, _) => await InstallSelectedAsync();
        _exportButton.Click += (_, _) => ExportReport();
        Shown += async (_, _) => await ScanAsync();

        LoadCatalog();
        AppendLog("Senser запущен. Батарейные и графические драйверы проектом не затрагиваются.");
    }

    private void LoadCatalog()
    {
        var catalogPath = Path.Combine(_driversRoot, "catalog.json");
        try
        {
            if (File.Exists(catalogPath))
            {
                var loaded = JsonSerializer.Deserialize<DriverCatalog>(
                    File.ReadAllText(catalogPath),
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (loaded is not null && loaded.SchemaVersion == 1)
                    _catalog = loaded;
                else
                    AppendLog("Каталог драйверов имеет неподдерживаемую версию схемы.");
            }
            else
            {
                AppendLog("Каталог драйверов не найден. Диагностика доступна, установка пакетов отключена.");
            }
        }
        catch (Exception ex)
        {
            _catalog = new DriverCatalog();
            AppendLog("Ошибка чтения каталога: " + ex.Message);
        }
    }

    private async Task ScanAsync()
    {
        SetBusy(true);
        _status.Text = "Идёт чтение устройств Windows PnP...";
        try
        {
            _snapshot = await Task.Run(HardwareScanner.Scan);
            _entries.Clear();
            _grid.Rows.Clear();

            foreach (var device in _snapshot.Devices)
            {
                var matches = DriverCatalogMatcher.FindMatches(
                    _catalog, device, _snapshot.WindowsBuild, _snapshot.Architecture, _driversRoot);
                var match = matches.FirstOrDefault();
                var assessment = DeviceAdvisor.Assess(device, _snapshot.Devices);

                var recommendation = match is not null
                    ? "Найден пакет: " + match.Package.Name
                    : assessment.Recommendation;

                var entry = new DeviceEntry(device, match, assessment);
                _entries.Add(entry);
                var index = _grid.Rows.Add(
                    assessment.DisplayName,
                    device.PnpClass,
                    device.InstanceId,
                    FormatDeviceStatus(device),
                    recommendation);
                _grid.Rows[index].Tag = entry;
            }

            var touchCount = _entries.Count(entry => DeviceClassifier.IsTouchscreen(entry.Device));
            _status.Text = string.Format(
                "{0} {1} | Windows build {2} | Связанных устройств: {3}, сенсорных экранов: {4} | Пакетов: {5}",
                _snapshot.Manufacturer, _snapshot.Model, _snapshot.WindowsBuild,
                _entries.Count, touchCount, _catalog.Packages.Count);

            AppendLog("Сканирование завершено: " + _entries.Count + " устройств, сенсорных экранов: " + touchCount + ".");
            if (touchCount == 0)
                AppendLog("Сенсорный экран по PnP-имени/стандартному HID-идентификатору не распознан. Сохраните отчёт для анализа.");
            if (_catalog.Packages.Count == 0)
                AppendLog("В каталоге пока нет проверенных OEM-пакетов. Случайный INF не устанавливается.");
        }
        catch (Exception ex)
        {
            _status.Text = "Не удалось выполнить диагностику.";
            AppendLog("Ошибка сканирования: " + ex);
            MessageBox.Show(this, ex.Message, "Ошибка диагностики", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task InstallSelectedAsync()
    {
        if (_grid.CurrentRow?.Tag is not DeviceEntry entry)
        {
            MessageBox.Show(this, "Сначала выберите сенсорный экран в списке.", "Senser",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!DeviceClassifier.IsTouchscreen(entry.Device))
        {
            if (!string.IsNullOrWhiteSpace(entry.Assessment.CatalogUrl))
            {
                var openCatalog = MessageBox.Show(this,
                    entry.Assessment.Recommendation + Environment.NewLine + Environment.NewLine +
                    "Открыть официальный каталог Microsoft? Senser пока не устанавливал этот пакет.",
                    "Найдено описание подходящего пакета", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (openCatalog == DialogResult.Yes)
                {
                    Process.Start(new ProcessStartInfo(entry.Assessment.CatalogUrl)
                    {
                        UseShellExecute = true
                    });
                }
                return;
            }

            MessageBox.Show(this,
                entry.Assessment.Recommendation,
                "Диагностика устройства", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var driverMatch = entry.Match;
        if (driverMatch is null)
        {
            if (entry.Assessment.IsWorking)
            {
                MessageBox.Show(this,
                    entry.Assessment.Recommendation + Environment.NewLine + Environment.NewLine +
                    "Текущий драйвер: " + (entry.Assessment.CurrentDriverSummary ?? "установлен") +
                    Environment.NewLine + "Ничего менять не нужно.",
                    "Сенсорный экран уже работает", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show(this,
                    entry.Assessment.Recommendation + Environment.NewLine +
                    "Установленный драйвер оставлен без изменений.",
                    "Пакет для замены не найден", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            return;
        }

        if (!IsAdministrator())
        {
            MessageBox.Show(this,
                "Для установки драйвера нужны права администратора. Закрой Senser и запусти его через «Запуск от имени администратора». Диагностика и сохранение отчёта доступны без повышения прав.",
                "Требуются права администратора", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!DriverInstallPolicy.IsAllowed(entry.Device, driverMatch))
        {
            MessageBox.Show(this,
                "Установка запрещена: нет точного разрешённого совпадения сенсорного устройства и пакета. Текущий драйвер не изменён.",
                "Пакет не прошёл проверку безопасности", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var confirmation = MessageBox.Show(this,
            "Устройство: " + entry.Device.Name + Environment.NewLine +
            "Совпавший ID: " + driverMatch.MatchedId + Environment.NewLine +
            "Пакет: " + driverMatch.Package.Name + " " + driverMatch.Package.Version + Environment.NewLine +
            "INF: " + driverMatch.InfPath + Environment.NewLine + Environment.NewLine +
            "Windows проверит подпись пакета и рейтинг драйвера. Продолжить?",
            "Подтверждение установки", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

        if (confirmation != DialogResult.Yes)
            return;

        SetBusy(true);
        _status.Text = "Windows устанавливает пакет драйвера...";
        try
        {
            var result = await RunPnPUtilAsync(driverMatch.InfPath);
            AppendLog("pnputil завершился с кодом " + result.ExitCode + ".");
            if (!string.IsNullOrWhiteSpace(result.StandardOutput))
                AppendLog(result.StandardOutput.Trim());
            if (!string.IsNullOrWhiteSpace(result.StandardError))
                AppendLog(result.StandardError.Trim());

            if (result.ExitCode != 0)
            {
                MessageBox.Show(this,
                    "Windows не приняла пакет. Проверьте подпись, совместимость и журнал установки устройств Windows." +
                    Environment.NewLine + result.StandardError,
                    "Установка не выполнена", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            MessageBox.Show(this,
                "Windows приняла команду добавления пакета. Сейчас будет повторное чтение состояния устройства. " +
                "Это ещё не является проверкой физического касания экрана.",
                "Пакет обработан Windows", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            AppendLog("Ошибка запуска pnputil: " + ex);
            MessageBox.Show(this, ex.Message, "Ошибка установки", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            SetBusy(false);
        }

        await ScanAsync();
    }

    private async Task RestoreTouchscreenAsync()
    {
        SetBusy(true);
        try
        {
            if (!IsAdministrator())
            {
                var startInfo = new ProcessStartInfo(Application.ExecutablePath)
                {
                    UseShellExecute = true,
                    Verb = "runas",
                    Arguments = "--restore-touch"
                };

                using var elevated = Process.Start(startInfo);
                if (elevated is null)
                    throw new InvalidOperationException("Не удалось запустить повышенный процесс Senser.");

                await elevated.WaitForExitAsync();
                AppendLog("Команда восстановления сенсора завершилась с кодом " + elevated.ExitCode + ".");
            }
            else
            {
                var result = await Task.Run(TouchscreenRecovery.Execute);
                foreach (var line in result.Log)
                    AppendLog(line);
                MessageBox.Show(this, result.Message,
                    result.Success ? "Senser — сенсор" : "Senser — ошибка восстановления",
                    MessageBoxButtons.OK,
                    result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            }
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            AppendLog("Пользователь отменил запрос UAC. Устройства не изменены.");
        }
        catch (Exception ex)
        {
            AppendLog("Ошибка восстановления сенсора: " + ex);
            MessageBox.Show(this, ex.Message, "Ошибка восстановления сенсора",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            SetBusy(false);
        }

        await ScanAsync();
    }

    private static async Task<ProcessResult> RunPnPUtilAsync(string infPath)
    {
        var startInfo = new ProcessStartInfo("pnputil.exe")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        startInfo.ArgumentList.Add("/add-driver");
        startInfo.ArgumentList.Add(infPath);
        startInfo.ArgumentList.Add("/install");

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Не удалось запустить pnputil.exe.");

        var stdoutTask = process.StandardOutput.ReadToEndAsync();
        var stderrTask = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return new ProcessResult(process.ExitCode, await stdoutTask, await stderrTask);
    }

    private void ExportReport()
    {
        if (_snapshot is null)
        {
            MessageBox.Show(this, "Сначала выполните сканирование.", "Senser",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Сохранить отчёт Senser",
            Filter = "JSON отчёт (*.json)|*.json",
            FileName = "Senser-Diagnostics-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            var json = JsonSerializer.Serialize(_snapshot, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(dialog.FileName, json);
            AppendLog("Отчёт сохранён: " + dialog.FileName);
            MessageBox.Show(this, "Отчёт сохранён.", "Senser", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Не удалось сохранить отчёт", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static string FormatDeviceStatus(HardwareDevice device) =>
        device.ConfigManagerErrorCode == 0 && device.Status.Equals("OK", StringComparison.OrdinalIgnoreCase)
            ? "Работает"
            : device.Status + " (код " + device.ConfigManagerErrorCode + ")";

    private static bool IsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    private void SetBusy(bool busy)
    {
        _scanButton.Enabled = !busy;
        _enableTouchButton.Enabled = !busy;
        _touchTestButton.Enabled = !busy;
        _installButton.Enabled = !busy;
        _exportButton.Enabled = !busy;
        UseWaitCursor = busy;
    }

    private void AppendLog(string message)
    {
        _log.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + message + Environment.NewLine);
    }

    private sealed record DeviceEntry(
        HardwareDevice Device,
        DriverMatch? Match,
        DeviceAssessment Assessment);
    private sealed record ProcessResult(int ExitCode, string StandardOutput, string StandardError);
}

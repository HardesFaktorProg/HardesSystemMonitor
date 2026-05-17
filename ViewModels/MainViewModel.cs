using System.Collections.ObjectModel;
using System.Diagnostics;
using Microsoft.Win32;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using System.Windows.Threading;
using HardesSystemMonitor.Models;
using HardesSystemMonitor.Services;
using HardesSystemMonitor.Utils;

namespace HardesSystemMonitor.ViewModels;

public sealed class MainViewModel : ObservableObject, IDisposable
{
    private readonly HardwareMonitorService _hardware = new();
    private readonly MemoryService _memory = new();
    private readonly DiskService _disk = new();
    private readonly NetworkMonitorService _network = new();
    private readonly ProcessMonitorService _processes = new();
    private readonly DriverEventScannerService _driverScanner = new();
    private readonly CsvExportService _csvExport = new();
    private readonly HistoryLogger _history = new();
    private readonly DispatcherTimer _timer;
    private readonly Stopwatch _uptime = Stopwatch.StartNew();
    private readonly Dictionary<string, DateTime> _alertCooldown = new();

    private bool _isUpdating;
    private DateTime _lastDriverScan = DateTime.MinValue;
    private HardwareSnapshot? _lastHardware;
    private MemorySnapshot? _lastMemory;
    private string _systemStatus = "STARTING";
    private string _healthScoreText = "—";
    private string _lastUpdateText = "ожидание данных";
    private string _appUptimeText = "аптайм: 00:00:00";
    private Brush _statusBrush = Brushes.LightGray;

    public event EventHandler<string>? CriticalAlertRaised;

    public ObservableCollection<MetricCard> OverviewCards { get; } = new();
    public ObservableCollection<SensorMetric> AdditionalSensors { get; } = new();
    public ObservableCollection<DiskMetric> DiskMetrics { get; } = new();
    public ObservableCollection<NetworkMetric> NetworkMetrics { get; } = new();
    public ObservableCollection<ProcessMetric> TopProcesses { get; } = new();
    public ObservableCollection<DriverIssue> DriverIssues { get; } = new();
    public ObservableCollection<AlertItem> Alerts { get; } = new();

    public ObservableCollection<double> CpuLoadHistory { get; } = new();
    public ObservableCollection<double> GpuTempHistory { get; } = new();
    public ObservableCollection<double> RamHistory { get; } = new();

    public RelayCommand StartCommand { get; }
    public RelayCommand StopCommand { get; }
    public RelayCommand OpenLogsCommand { get; }
    public RelayCommand ExportCsvCommand { get; }
    public RelayCommand ExportHistoryCsvCommand { get; }
    public RelayCommand ScanDriversCommand { get; }

    public MainViewModel()
    {
        StartCommand = new RelayCommand(Start);
        StopCommand = new RelayCommand(Stop);
        OpenLogsCommand = new RelayCommand(OpenLogsFolder);
        ExportCsvCommand = new RelayCommand(ExportCurrentCsv);
        ExportHistoryCsvCommand = new RelayCommand(ExportHistoryCsv);
        ScanDriversCommand = new RelayCommand(() => _ = ScanDriverIssuesAsync(manual: true));

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _timer.Tick += async (_, _) => await RefreshAsync();

        CreateCards();
    }

    public string SystemStatus
    {
        get => _systemStatus;
        private set => SetProperty(ref _systemStatus, value);
    }

    public string HealthScoreText
    {
        get => _healthScoreText;
        private set => SetProperty(ref _healthScoreText, value);
    }

    public string LastUpdateText
    {
        get => _lastUpdateText;
        private set => SetProperty(ref _lastUpdateText, value);
    }

    public string AppUptimeText
    {
        get => _appUptimeText;
        private set => SetProperty(ref _appUptimeText, value);
    }

    public Brush StatusBrush
    {
        get => _statusBrush;
        private set => SetProperty(ref _statusBrush, value);
    }

    public void Start()
    {
        if (!_timer.IsEnabled)
            _timer.Start();

        _ = RefreshAsync();
        _ = ScanDriverIssuesAsync(manual: false);
    }

    public void Stop()
    {
        _timer.Stop();
        SystemStatus = "PAUSED";
        StatusBrush = Brushes.LightGray;
    }

    public void OpenLogsFolder() => _history.OpenLogFolder();

    private void CreateCards()
    {
        AddCard("CPU", "—", "температура / загрузка");
        AddCard("GPU", "—", "температура / загрузка");
        AddCard("RAM", "—", "использование памяти");
        AddCard("GPU VRAM", "—", "память видеокарты");
        AddCard("DISK FREE", "—", "минимум свободного места");
        AddCard("DRIVERS", "—", "журнал событий Windows");
        AddCard("CPU POWER", "—", "потребление процессора");
        AddCard("GPU POWER", "—", "потребление видеокарты");
    }

    private void AddCard(string title, string primary, string secondary)
    {
        OverviewCards.Add(new MetricCard
        {
            Title = title,
            Primary = primary,
            Secondary = secondary,
            AccentBrush = Brushes.DimGray
        });
    }

    private async Task RefreshAsync()
    {
        if (_isUpdating)
            return;

        _isUpdating = true;

        try
        {
            var hardwareTask = Task.Run(() => _hardware.GetSnapshot());
            var memoryTask = Task.Run(() => _memory.GetSnapshot());
            var networkTask = Task.Run(() => _network.GetSnapshot());
            var processesTask = Task.Run(() => _processes.GetTopProcesses());

            await Task.WhenAll(hardwareTask, memoryTask, networkTask, processesTask);

            var hardware = hardwareTask.Result;
            var memory = memoryTask.Result;
            var networks = networkTask.Result;
            var processes = processesTask.Result;
            var disks = _disk.GetDisks(hardware.StorageTemperatures);
            var additionalSensors = BuildAdditionalSensors(hardware, memory);

            _lastHardware = hardware;
            _lastMemory = memory;

            UpdateCards(hardware, memory, disks);
            UpdateCollections(disks, networks, processes, additionalSensors);
            UpdateHistory(CpuLoadHistory, hardware.CpuLoad ?? 0);
            UpdateHistory(GpuTempHistory, hardware.GpuTemperature ?? 0);
            UpdateHistory(RamHistory, memory.UsedPercent);

            var health = CalculateHealth(hardware, memory, disks);
            ApplyHealthStatus(health);
            CheckAlerts(hardware, memory, disks);

            _history.WriteHardware(hardware, memory.UsedPercent);

            if (DateTime.Now - _lastDriverScan > TimeSpan.FromMinutes(5))
                _ = ScanDriverIssuesAsync(manual: false);

            LastUpdateText = $"обновлено: {DateTime.Now:HH:mm:ss}";
            AppUptimeText = $"аптайм: {_uptime.Elapsed:hh\\:mm\\:ss}";
        }
        catch (Exception ex)
        {
            AddAlert("Ошибка мониторинга", ex.Message, Brushes.OrangeRed, notify: true);
            SystemStatus = "ERROR";
            StatusBrush = Brushes.OrangeRed;
        }
        finally
        {
            _isUpdating = false;
        }
    }

    private void UpdateCards(HardwareSnapshot hardware, MemorySnapshot memory, IReadOnlyList<DiskMetric> disks)
    {
        SetCard("CPU",
            hardware.CpuTemperature.HasValue ? $"{hardware.CpuTemperature:0}°C" : "—",
            $"load {FormatPercent(hardware.CpuLoad)} • clock {FormatMHz(hardware.CpuClock)}",
            BrushForTemperature(hardware.CpuTemperature, 70, 85));

        SetCard("GPU",
            hardware.GpuTemperature.HasValue ? $"{hardware.GpuTemperature:0}°C" : "—",
            $"load {FormatPercent(hardware.GpuLoad)} • clock {FormatMHz(hardware.GpuCoreClock)}",
            BrushForTemperature(hardware.GpuTemperature, 73, 83));

        SetCard("RAM",
            $"{memory.UsedPercent:0}%",
            $"{FormatBytes(memory.UsedBytes)} / {FormatBytes(memory.TotalBytes)}",
            memory.UsedPercent >= 90 ? Brushes.OrangeRed : memory.UsedPercent >= 75 ? Brushes.Orange : Brushes.LightGreen);

        SetCard("GPU VRAM",
            hardware.GpuMemoryUsed.HasValue
                ? $"{hardware.GpuMemoryUsed:0.##} GB"
                : "—",
            hardware.GpuMemoryTotal.HasValue
                ? $"из {hardware.GpuMemoryTotal:0.##} GB"
                : "датчик может быть недоступен",
            Brushes.MediumPurple);

        if (disks.Count > 0)
        {
            var minFree = disks.Min(d => 100 - d.UsedPercent);
            SetCard("DISK FREE",
                $"{minFree:0}%",
                "минимум среди фиксированных дисков",
                minFree < 10 ? Brushes.OrangeRed : minFree < 20 ? Brushes.Orange : Brushes.LightGreen);
        }

        SetCard("CPU POWER",
            hardware.CpuPower.HasValue ? $"{hardware.CpuPower:0} W" : "—",
            hardware.CpuFanRpm.HasValue ? $"CPU fan {hardware.CpuFanRpm:0} RPM" : "энергопотребление CPU",
            Brushes.DeepSkyBlue);

        SetCard("GPU POWER",
            hardware.GpuPower.HasValue ? $"{hardware.GpuPower:0} W" : "—",
            hardware.GpuFan.HasValue ? $"fan {hardware.GpuFan:0} RPM" : hardware.GpuFanPercent.HasValue ? $"fan {hardware.GpuFanPercent:0}%" : "fan —",
            Brushes.MediumPurple);
    }

    private void SetCard(string title, string primary, string secondary, Brush brush)
    {
        var card = OverviewCards.FirstOrDefault(c => c.Title == title);
        if (card == null)
            return;

        card.Primary = primary;
        card.Secondary = secondary;
        card.AccentBrush = brush;
    }

    private static IReadOnlyList<SensorMetric> BuildAdditionalSensors(HardwareSnapshot hardware, MemorySnapshot memory)
    {
        var result = new List<SensorMetric>();

        AddTemperature(result, "CPU", "Макс. температура ядер", hardware.CpuMaxCoreTemperature, 75, 90);
        AddValue(result, "CPU", "Напряжение", hardware.CpuVoltage, "V");
        AddValue(result, "CPU", "Вентилятор", hardware.CpuFanRpm, "RPM");
        AddTemperature(result, "Motherboard", "Температура платы", hardware.MotherboardTemperature, 45, 60);
        AddValue(result, "Motherboard", "Системный вентилятор", hardware.SystemFanRpm, "RPM");
        AddTemperature(result, "GPU", "Hot Spot", hardware.GpuHotSpotTemperature, 85, 95);
        AddTemperature(result, "GPU", "Температура VRAM", hardware.GpuMemoryTemperature, 82, 94);
        AddValue(result, "GPU", "Загрузка VRAM", hardware.GpuMemoryLoad, "%");
        AddValue(result, "GPU", "Частота памяти", hardware.GpuMemoryClock, "MHz");
        AddValue(result, "GPU", "Вентилятор", hardware.GpuFanPercent, "%");
        AddValue(result, "GPU", "Напряжение", hardware.GpuVoltage, "V");

        result.Add(new SensorMetric
        {
            Category = "RAM",
            Name = "Доступно",
            Value = FormatBytes(memory.AvailableBytes),
            Status = memory.UsedPercent >= 90 ? "WARNING" : "OK",
            StatusBrush = memory.UsedPercent >= 90 ? Brushes.Orange : Brushes.LightGreen
        });

        if (result.Count == 0)
        {
            result.Add(new SensorMetric
            {
                Category = "System",
                Name = "Датчики",
                Value = "—",
                Status = "UNKNOWN",
                StatusBrush = Brushes.DimGray
            });
        }

        return result;
    }

    private static void AddTemperature(List<SensorMetric> target, string category, string name, float? value, double warn, double critical)
    {
        if (!value.HasValue)
            return;

        var status = value >= critical ? "CRITICAL" : value >= warn ? "WARNING" : "OK";
        target.Add(new SensorMetric
        {
            Category = category,
            Name = name,
            Value = $"{value:0}°C",
            Status = status,
            StatusBrush = BrushForTemperature(value, warn, critical)
        });
    }

    private static void AddValue(List<SensorMetric> target, string category, string name, float? value, string suffix)
    {
        if (!value.HasValue)
            return;

        target.Add(new SensorMetric
        {
            Category = category,
            Name = name,
            Value = $"{value:0.##} {suffix}",
            Status = "OK",
            StatusBrush = Brushes.LightGreen
        });
    }

    private static Brush BrushForTemperature(float? temperature, double warn, double critical)
    {
        if (!temperature.HasValue)
            return Brushes.DimGray;

        if (temperature >= critical)
            return Brushes.OrangeRed;

        if (temperature >= warn)
            return Brushes.Orange;

        return Brushes.LightGreen;
    }

    private void UpdateCollections(
        IReadOnlyList<DiskMetric> disks,
        IReadOnlyList<NetworkMetric> networks,
        IReadOnlyList<ProcessMetric> processes,
        IReadOnlyList<SensorMetric> sensors)
    {
        ReplaceCollection(DiskMetrics, disks);
        ReplaceCollection(NetworkMetrics, networks);
        ReplaceCollection(TopProcesses, processes);
        ReplaceCollection(AdditionalSensors, sensors);
    }

    private static void ReplaceCollection<T>(ObservableCollection<T> target, IReadOnlyList<T> source)
    {
        target.Clear();
        foreach (var item in source)
            target.Add(item);
    }

    private static void UpdateHistory(ObservableCollection<double> history, double value)
    {
        history.Add(Math.Round(value, 2));
        while (history.Count > 80)
            history.RemoveAt(0);
    }

    private int CalculateHealth(HardwareSnapshot hardware, MemorySnapshot memory, IReadOnlyList<DiskMetric> disks)
    {
        var score = 100;

        if (hardware.CpuTemperature >= 85) score -= 25;
        else if (hardware.CpuTemperature >= 75) score -= 12;

        if (hardware.GpuTemperature >= 83) score -= 25;
        else if (hardware.GpuTemperature >= 75) score -= 12;

        if (hardware.GpuHotSpotTemperature >= 95) score -= 15;
        else if (hardware.GpuHotSpotTemperature >= 85) score -= 8;

        if (memory.UsedPercent >= 90) score -= 20;
        else if (memory.UsedPercent >= 80) score -= 10;

        foreach (var disk in disks)
        {
            var freePercent = 100 - disk.UsedPercent;
            if (freePercent < 10) score -= 12;
            else if (freePercent < 20) score -= 6;
        }

        var driverErrorCount = DriverIssues.Count(i => i.Level == "ERROR");
        var driverWarningCount = DriverIssues.Count(i => i.Level == "WARNING");
        if (driverErrorCount > 0) score -= Math.Min(15, driverErrorCount * 5);
        if (driverWarningCount > 0) score -= Math.Min(8, driverWarningCount * 2);

        return Math.Clamp(score, 0, 100);
    }

    private void ApplyHealthStatus(int score)
    {
        HealthScoreText = $"{score}%";

        if (score >= 85)
        {
            SystemStatus = "STABLE";
            StatusBrush = Brushes.LightGreen;
        }
        else if (score >= 60)
        {
            SystemStatus = "WARNING";
            StatusBrush = Brushes.Orange;
        }
        else
        {
            SystemStatus = "CRITICAL";
            StatusBrush = Brushes.OrangeRed;
        }
    }

    private void CheckAlerts(HardwareSnapshot hardware, MemorySnapshot memory, IReadOnlyList<DiskMetric> disks)
    {
        if (hardware.CpuTemperature >= 85)
            AddAlertCooldown("CPU_TEMP", "Перегрев CPU", $"Температура процессора {hardware.CpuTemperature:0}°C", Brushes.OrangeRed, true);

        if (hardware.GpuTemperature >= 83)
            AddAlertCooldown("GPU_TEMP", "Перегрев GPU", $"Температура видеокарты {hardware.GpuTemperature:0}°C", Brushes.OrangeRed, true);

        if (hardware.GpuHotSpotTemperature >= 95)
            AddAlertCooldown("GPU_HOTSPOT", "Высокий GPU Hot Spot", $"Hot Spot видеокарты {hardware.GpuHotSpotTemperature:0}°C", Brushes.OrangeRed, true);

        if (memory.UsedPercent >= 90)
            AddAlertCooldown("RAM_HIGH", "Высокая нагрузка RAM", $"Оперативная память занята на {memory.UsedPercent:0}%", Brushes.Orange, true);

        foreach (var disk in disks)
        {
            var freePercent = 100 - disk.UsedPercent;
            if (freePercent < 10)
                AddAlertCooldown($"DISK_{disk.Name}", "Мало места на диске", $"{disk.Name}: свободно меньше 10%", Brushes.Orange, true);
        }
    }

    private async Task ScanDriverIssuesAsync(bool manual)
    {
        try
        {
            var issues = await Task.Run(() => _driverScanner.ScanRecentIssues(days: 7, maxResults: 14));
            ReplaceCollection(DriverIssues, issues);
            _lastDriverScan = DateTime.Now;

            var issueCount = issues.Count(i => i.Level == "ERROR" || i.Level == "WARNING");
            SetCard("DRIVERS",
                issueCount == 0 ? "OK" : issueCount.ToString(),
                issueCount == 0 ? "ошибок за 7 дней не найдено" : "ошибки/предупреждения за 7 дней",
                issueCount == 0 ? Brushes.LightGreen : Brushes.OrangeRed);

            if (issueCount > 0)
                AddAlertCooldown("DRIVER_ISSUES", "События драйверов", $"Найдено событий: {issueCount}. Проверь блок диагностики драйверов.", Brushes.Orange, true);
            else if (manual)
                AddAlert("Скан драйверов", "Явных ошибок драйверов за последние 7 дней не найдено.", Brushes.LightGreen, notify: false);
        }
        catch (Exception ex)
        {
            AddAlert("Ошибка сканера драйверов", ex.Message, Brushes.OrangeRed, notify: true);
        }
    }

    private void ExportCurrentCsv()
    {
        try
        {
            var dialog = new SaveFileDialog
            {
                Title = "Экспорт текущего отчёта Hardes System Monitor",
                FileName = $"hardes_monitor_report_{DateTime.Now:yyyyMMdd_HHmmss}.csv",
                Filter = "CSV file (*.csv)|*.csv|All files (*.*)|*.*",
                AddExtension = true,
                DefaultExt = ".csv"
            };

            if (dialog.ShowDialog() != true)
                return;

            _csvExport.ExportCurrentReport(
                dialog.FileName,
                SystemStatus,
                HealthScoreText,
                _lastHardware,
                _lastMemory,
                OverviewCards,
                AdditionalSensors,
                DiskMetrics,
                NetworkMetrics,
                TopProcesses,
                DriverIssues);

            AddAlert("CSV экспорт", "Текущий отчёт сохранён: " + dialog.FileName, Brushes.LightGreen, notify: false);
        }
        catch (Exception ex)
        {
            AddAlert("Ошибка CSV экспорта", ex.Message, Brushes.OrangeRed, notify: true);
        }
    }

    private void ExportHistoryCsv()
    {
        try
        {
            var dialog = new SaveFileDialog
            {
                Title = "Экспорт истории мониторинга",
                FileName = $"hardes_monitor_history_{DateTime.Now:yyyyMMdd_HHmmss}.csv",
                Filter = "CSV file (*.csv)|*.csv|All files (*.*)|*.*",
                AddExtension = true,
                DefaultExt = ".csv"
            };

            if (dialog.ShowDialog() != true)
                return;

            _csvExport.CopyHistory(_history.CsvPath, dialog.FileName);
            AddAlert("CSV экспорт", "История мониторинга сохранена: " + dialog.FileName, Brushes.LightGreen, notify: false);
        }
        catch (Exception ex)
        {
            AddAlert("Ошибка экспорта истории", ex.Message, Brushes.OrangeRed, notify: true);
        }
    }

    private void AddAlertCooldown(string key, string title, string message, Brush brush, bool notify)
    {
        if (_alertCooldown.TryGetValue(key, out var last) && DateTime.Now - last < TimeSpan.FromSeconds(60))
            return;

        _alertCooldown[key] = DateTime.Now;
        AddAlert(title, message, brush, notify);
    }

    private void AddAlert(string title, string message, Brush brush, bool notify)
    {
        var alert = new AlertItem
        {
            Time = DateTime.Now,
            Title = title,
            Message = message,
            Brush = brush
        };

        Alerts.Insert(0, alert);
        while (Alerts.Count > 8)
            Alerts.RemoveAt(Alerts.Count - 1);

        _history.WriteAlert(alert);

        if (notify)
            CriticalAlertRaised?.Invoke(this, $"{title}: {message}");
    }

    private static string FormatPercent(float? value)
    {
        return value.HasValue ? $"{value:0}%" : "—";
    }

    private static string FormatMHz(float? value)
    {
        return value.HasValue ? $"{value:0} MHz" : "—";
    }

    private static string FormatBytes(double bytes)
    {
        if (bytes <= 0)
            return "—";

        string[] units = ["B", "KB", "MB", "GB", "TB"];
        var i = 0;
        while (bytes >= 1024 && i < units.Length - 1)
        {
            bytes /= 1024;
            i++;
        }

        return $"{bytes:0.##} {units[i]}";
    }

    public void Dispose()
    {
        _timer.Stop();
        _hardware.Dispose();
    }
}

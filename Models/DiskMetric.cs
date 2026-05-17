using Media = System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using HardesSystemMonitor.Utils;

namespace HardesSystemMonitor.Models;

public sealed class DiskMetric : ObservableObject
{
    private string _name = "";
    private string _format = "";
    private string _usageText = "";
    private string _temperatureText = "Температура: —";
    private double _usedPercent;
    private Brush _statusBrush = Brushes.LightGray;

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public string Format
    {
        get => _format;
        set => SetProperty(ref _format, value);
    }

    public string UsageText
    {
        get => _usageText;
        set => SetProperty(ref _usageText, value);
    }

    public string TemperatureText
    {
        get => _temperatureText;
        set => SetProperty(ref _temperatureText, value);
    }

    public double UsedPercent
    {
        get => _usedPercent;
        set => SetProperty(ref _usedPercent, value);
    }

    public Brush StatusBrush
    {
        get => _statusBrush;
        set => SetProperty(ref _statusBrush, value);
    }
}

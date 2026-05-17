using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using HardesSystemMonitor.Utils;

namespace HardesSystemMonitor.Models;

public sealed class SensorMetric : ObservableObject
{
    public string Category { get; init; } = "";
    public string Name { get; init; } = "";
    public string Value { get; init; } = "—";
    public string Status { get; init; } = "OK";
    public Brush StatusBrush { get; init; } = Brushes.LightGreen;
}

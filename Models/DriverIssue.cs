using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using HardesSystemMonitor.Utils;

namespace HardesSystemMonitor.Models;

public sealed class DriverIssue : ObservableObject
{
    public DateTime Time { get; init; } = DateTime.Now;
    public string Source { get; init; } = "";
    public string Level { get; init; } = "INFO";
    public string EventId { get; init; } = "";
    public string Message { get; init; } = "";
    public Brush LevelBrush { get; init; } = Brushes.LightGray;

    public string TimeText => Time.ToString("dd.MM.yyyy HH:mm:ss");
}

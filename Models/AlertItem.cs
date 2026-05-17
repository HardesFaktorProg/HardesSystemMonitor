using Media = System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using HardesSystemMonitor.Utils;

namespace HardesSystemMonitor.Models;

public sealed class AlertItem : ObservableObject
{
    public DateTime Time { get; init; } = DateTime.Now;
    public string Title { get; init; } = "";
    public string Message { get; init; } = "";
    public Brush Brush { get; init; } = Brushes.OrangeRed;

    public string TimeText => Time.ToString("dd.MM.yyyy HH:mm:ss");
}

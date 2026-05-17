using Media = System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using HardesSystemMonitor.Utils;

namespace HardesSystemMonitor.Models;

public sealed class MetricCard : ObservableObject
{
    private string _title = "";
    private string _primary = "—";
    private string _secondary = "";
    private Brush _accentBrush = Brushes.DimGray;

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    public string Primary
    {
        get => _primary;
        set => SetProperty(ref _primary, value);
    }

    public string Secondary
    {
        get => _secondary;
        set => SetProperty(ref _secondary, value);
    }

    public Brush AccentBrush
    {
        get => _accentBrush;
        set => SetProperty(ref _accentBrush, value);
    }
}

using HardesSystemMonitor.Utils;

namespace HardesSystemMonitor.Models;

public sealed class NetworkMetric : ObservableObject
{
    private string _name = "";
    private string _speedText = "";
    private string _totalText = "";

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public string SpeedText
    {
        get => _speedText;
        set => SetProperty(ref _speedText, value);
    }

    public string TotalText
    {
        get => _totalText;
        set => SetProperty(ref _totalText, value);
    }
}

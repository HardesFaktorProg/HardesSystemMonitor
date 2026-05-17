using System.ComponentModel;
using HardesSystemMonitor.ViewModels;

namespace HardesSystemMonitor;

public partial class MainWindow : System.Windows.Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();

        _viewModel = new MainViewModel();
        DataContext = _viewModel;

        _viewModel.CriticalAlertRaised += (_, message) =>
        {
            Title = $"Hardes System Monitor — {message}";
        };

        Loaded += (_, _) => _viewModel.Start();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        _viewModel.Dispose();
        base.OnClosing(e);
    }
}

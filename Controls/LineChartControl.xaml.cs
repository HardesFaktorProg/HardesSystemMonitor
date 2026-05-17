using System.Collections;
using System.Collections.Specialized;
using System.Windows;
using Media = System.Windows.Media;
using Shapes = System.Windows.Shapes;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using PenLineJoin = System.Windows.Media.PenLineJoin;
using Point = System.Windows.Point;

namespace HardesSystemMonitor.Controls;

public partial class LineChartControl : System.Windows.Controls.UserControl
{
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(LineChartControl), new PropertyMetadata("CHART"));

    public static readonly DependencyProperty SuffixProperty =
        DependencyProperty.Register(nameof(Suffix), typeof(string), typeof(LineChartControl), new PropertyMetadata(""));

    public static readonly DependencyProperty MaxYProperty =
        DependencyProperty.Register(nameof(MaxY), typeof(double), typeof(LineChartControl), new PropertyMetadata(100d, OnVisualPropertyChanged));

    public static readonly DependencyProperty StrokeBrushProperty =
        DependencyProperty.Register(nameof(StrokeBrush), typeof(Brush), typeof(LineChartControl), new PropertyMetadata(Brushes.Cyan, OnVisualPropertyChanged));

    public static readonly DependencyProperty ValuesProperty =
        DependencyProperty.Register(nameof(Values), typeof(IEnumerable), typeof(LineChartControl), new PropertyMetadata(null, OnValuesChanged));

    private INotifyCollectionChanged? _currentNotifier;

    public LineChartControl()
    {
        InitializeComponent();
        SizeChanged += (_, _) => Redraw();
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Suffix
    {
        get => (string)GetValue(SuffixProperty);
        set => SetValue(SuffixProperty, value);
    }

    public double MaxY
    {
        get => (double)GetValue(MaxYProperty);
        set => SetValue(MaxYProperty, value);
    }

    public Brush StrokeBrush
    {
        get => (Brush)GetValue(StrokeBrushProperty);
        set => SetValue(StrokeBrushProperty, value);
    }

    public IEnumerable? Values
    {
        get => (IEnumerable?)GetValue(ValuesProperty);
        set => SetValue(ValuesProperty, value);
    }

    private static void OnVisualPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((LineChartControl)d).Redraw();
    }

    private static void OnValuesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (LineChartControl)d;

        if (control._currentNotifier != null)
            control._currentNotifier.CollectionChanged -= control.OnCollectionChanged;

        control._currentNotifier = e.NewValue as INotifyCollectionChanged;

        if (control._currentNotifier != null)
            control._currentNotifier.CollectionChanged += control.OnCollectionChanged;

        control.Redraw();
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        Dispatcher.Invoke(Redraw);
    }

    private void Redraw()
    {
        if (ChartCanvas == null)
            return;

        ChartCanvas.Children.Clear();

        var values = Values?.Cast<object>()
            .Select(v => Convert.ToDouble(v))
            .Where(v => !double.IsNaN(v) && !double.IsInfinity(v))
            .ToList() ?? [];

        if (values.Count == 0)
        {
            LatestText.Text = "—";
            return;
        }

        LatestText.Text = $"{values[^1]:0.##}{Suffix}";

        var width = Math.Max(ChartCanvas.ActualWidth, 1);
        var height = Math.Max(ChartCanvas.ActualHeight, 1);

        for (int i = 0; i <= 4; i++)
        {
            var y = height / 4 * i;
            ChartCanvas.Children.Add(new Shapes.Line
            {
                X1 = 0,
                X2 = width,
                Y1 = y,
                Y2 = y,
                Stroke = new Media.SolidColorBrush(Color.FromRgb(37, 43, 66)),
                StrokeThickness = 1
            });
        }

        var max = Math.Max(MaxY, values.Max());
        if (max <= 0) max = 1;

        var polyline = new Shapes.Polyline
        {
            Stroke = StrokeBrush,
            StrokeThickness = 2.5,
            StrokeLineJoin = PenLineJoin.Round
        };

        var step = values.Count <= 1 ? width : width / (values.Count - 1);

        for (var i = 0; i < values.Count; i++)
        {
            var x = i * step;
            var normalized = Math.Clamp(values[i] / max, 0, 1);
            var y = height - normalized * height;
            polyline.Points.Add(new Point(x, y));
        }

        ChartCanvas.Children.Add(polyline);
    }
}

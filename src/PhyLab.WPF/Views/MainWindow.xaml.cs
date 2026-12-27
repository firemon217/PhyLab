using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using PhyLab.Core.Models;
using PhyLab.WPF.ViewModels;

namespace PhyLab.WPF.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    private readonly List<double> _times = [];
    private readonly List<double> _values = [];
    private readonly Stopwatch _timer = new();
    private TimeSpan _lastFrame;
    private TimeSpan _lastPlot;

    public MainWindow(MainViewModel vm)
    {
        InitializeComponent();
        DataContext = _vm = vm;
        var plot = Chart.Plot;
        plot.FigureBackground.Color = ScottPlot.Color.FromHex("#162437");
        plot.DataBackground.Color = ScottPlot.Color.FromHex("#162437");
        plot.Axes.Color(ScottPlot.Color.FromHex("#ADC0D6"));
        plot.Grid.MajorLineColor = ScottPlot.Color.FromHex("#30465C");
        var series = plot.Add.Scatter(_times, _values);
        series.Color = ScottPlot.Color.FromHex("#63E4CC");
        series.MarkerSize = 0;
        series.LineWidth = 2;
        _vm.PropertyChanged += OnViewModelChanged;
        Closed += (_, _) =>
        {
            CompositionTarget.Rendering -= OnFrame;
            _vm.PropertyChanged -= OnViewModelChanged;
        };
        RefreshGraph();
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(MainViewModel.Engine)) return;
        CompositionTarget.Rendering -= OnFrame;
        if (_vm.IsRunning)
        {
            _lastFrame = _lastPlot = TimeSpan.Zero;
            _timer.Restart();
            CompositionTarget.Rendering += OnFrame;
        }
        else _timer.Stop();
        Scene.InvalidateVisual();
        RefreshGraph();
    }

    private void OnFrame(object? sender, EventArgs args)
    {
        var now = _timer.Elapsed;
        var elapsed = now - _lastFrame;
        _lastFrame = now;
        _vm.Advance(elapsed);
        Scene.InvalidateVisual();
        if (_vm.IsRunning && (now - _lastPlot).TotalMilliseconds >= 33)
        {
            _lastPlot = now;
            RefreshGraph();
        }
    }

    private void RefreshGraph()
    {
        var history = _vm.Engine.History;
        _times.Clear();
        _values.Clear();
        // График маятника показывает последние 20 с. В CSV попадает вся история.
        int first = _vm.Model is Core.Physics.PendulumModel ? Math.Max(0, history.Count - 2001) : 0;
        int stride = Math.Max(1, (history.Count - first) / 2000);
        for (int i = first; i < history.Count - 1; i += stride)
            Append(history[i]);
        Append(_vm.Engine.CurrentState);

        double min = _values.Min(), max = _values.Max();
        double margin = Math.Max(0.1, (max - min) * 0.1);
        Chart.Plot.Axes.SetLimits(_times[0], Math.Max(_times[0] + 1, _times[^1]),
            min - margin, max + margin);
        Chart.Refresh();
    }

    private void Append(SimulationState state)
    {
        _times.Add(state.Time);
        _values.Add(state switch
        {
            FreeFallState fall => fall.Height,
            ProjectileState projectile => projectile.Y,
            PendulumState pendulum => pendulum.Angle * 180 / Math.PI,
            _ => throw new NotSupportedException()
        });
    }
}

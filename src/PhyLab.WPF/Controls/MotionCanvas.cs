using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PhyLab.Core.Models;
using PhyLab.Core.Physics;
using PhyLab.WPF.ViewModels;

namespace PhyLab.WPF.Controls;

public sealed class MotionCanvas : Canvas
{
    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        if (DataContext is not MainViewModel vm || ActualWidth < 30 || ActualHeight < 30) return;

        var accent = (Brush)FindResource("Accent");
        var stroke = new Pen(accent, 2.5);
        var guide = new Pen((Brush)FindResource("Muted"), 1) { DashStyle = DashStyles.Dash };
        double width = ActualWidth - 24, height = ActualHeight - 24;
        double center = ActualWidth / 2, ground = ActualHeight - 12;
        Point ball;
        switch (vm.Engine.CurrentState)
        {
            case FreeFallState f:
                double start = ((FreeFallParameters)vm.Settings).Height;
                ball = new Point(center, ground - height * (f.Height / start));
                dc.DrawLine(guide, new Point(center, 12), new Point(center, ground));
                dc.DrawLine(stroke, new Point(center, 12), ball);
                break;
            case ProjectileState p:
                var model = (ProjectileMotionModel)vm.Model;
                double scale = Math.Min(width / Math.Max(model.Range, 1e-12),
                                        height / Math.Max(model.MaximumHeight, 1e-12));
                double left = center - model.Range * scale / 2;
                Point Map(ProjectileState s) => new(left + s.X * scale, ground - s.Y * scale);
                ball = Map(p);
                var history = vm.Engine.History;
                if (history.Count > 1)
                {
                    var path = new StreamGeometry();
                    using (var context = path.Open())
                    {
                        context.BeginFigure(Map((ProjectileState)history[0]), false, false);
                        int stride = Math.Max(1, history.Count / 800);
                        for (int i = stride; i < history.Count - 1; i += stride)
                            context.LineTo(Map((ProjectileState)history[i]), true, false);
                        context.LineTo(ball, true, false);
                    }
                    dc.DrawGeometry(null, stroke, path);
                }
                break;
            case PendulumState m:
                double length = Math.Min(width / 2, height);
                var pivot = new Point(center, 12);
                ball = new Point(center + length * Math.Sin(m.Angle), 12 + length * Math.Cos(m.Angle));
                dc.DrawLine(guide, pivot, new Point(center, 12 + length));
                dc.DrawLine(stroke, pivot, ball);
                dc.DrawEllipse(accent, null, pivot, 4, 4);
                break;
            default: return;
        }
        dc.DrawEllipse(accent, null, ball, 10, 10);
    }
}

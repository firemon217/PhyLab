using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PhyLab.Core.Models;
using PhyLab.Core.Physics;
using PhyLab.WPF.ViewModels;

namespace PhyLab.WPF.Controls;

public sealed class MotionCanvas : Canvas
{
    private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");
    private static readonly Typeface Font = new("Segoe UI");

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        if (DataContext is not MainViewModel vm || ActualWidth < 220 || ActualHeight < 110) return;

        var accent = (Brush)FindResource("Accent");
        var muted = (Brush)FindResource("Muted");
        var grid = new Pen((Brush)FindResource("Line"), 1);
        var axis = new Pen(muted, 1);
        var stroke = new Pen(accent, 2.5);
        var guide = new Pen(accent, 1) { DashStyle = DashStyles.Dash };
        var state = vm.Engine.CurrentState;
        bool pendulum = state is PendulumState;
        bool vertical = state is FreeFallState || vm.Model is ProjectileMotionModel { Range: 0 };
        double left = 64, right = ActualWidth - 37;
        double top = pendulum ? 28 : 23, bottom = ActualHeight - (pendulum ? 14 : 29);
        double width = right - left, height = bottom - top;
        double originX = vertical || pendulum ? left + width / 2 : left;
        double originY = pendulum ? top : bottom;
        double x, y, scale;

        switch (state)
        {
            case FreeFallState f:
                x = 0;
                y = f.Height;
                scale = height / ((FreeFallParameters)vm.Settings).Height;
                break;
            case ProjectileState p:
                var model = (ProjectileMotionModel)vm.Model;
                x = p.X;
                y = p.Y;
                // Один метр занимает одинаковое число пикселей по обеим осям.
                scale = Math.Min(width / model.Range, height / model.MaximumHeight);
                break;
            case PendulumState m:
                double length = ((PendulumParameters)vm.Settings).Length;
                x = length * Math.Sin(m.Angle);
                y = -length * Math.Cos(m.Angle);
                scale = Math.Min(width / 2, height) / length;
                break;
            default: return;
        }

        if (!double.IsFinite(scale) || scale <= 0) return;
        Point Map(double px, double py) => new(originX + px * scale, originY - py * scale);
        var ball = Map(x, y);
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        FormattedText Text(string text, Brush color, double size = 12) =>
            new(text, Russian, FlowDirection.LeftToRight, Font, size, color, dpi);

        double yStep = TickStep(26 / scale);
        foreach (double value in Ticks(height / scale, yStep))
        {
            double level = pendulum ? -value : value;
            double sy = Map(0, level).Y;
            dc.DrawLine(grid, new Point(left, sy), new Point(right, sy));
            dc.DrawLine(axis, new Point(left - 4, sy), new Point(left, sy));
            var label = Text(Format(level, yStep), muted);
            dc.DrawText(label, new Point(left - label.Width - 8, sy - label.Height / 2));
        }
        dc.DrawLine(axis, new Point(left, top), new Point(left, bottom));
        dc.DrawText(Text("Y, м ↑", muted), new Point(9, 0));

        if (!vertical)
        {
            double xStep = TickStep(66 / scale);
            foreach (double value in Ticks((right - originX) / scale, xStep))
            {
                DrawTick(value);
                if (pendulum && value > 0) DrawTick(-value);
            }

            void DrawTick(double value)
            {
                double sx = Map(value, 0).X;
                dc.DrawLine(value == 0 ? axis : grid, new Point(sx, top), new Point(sx, bottom));
                dc.DrawLine(axis, new Point(sx, originY), new Point(sx, originY + (pendulum ? -4 : 4)));
                var label = Text(Format(value, xStep), muted);
                dc.DrawText(label, new Point(sx - label.Width / 2, originY + (pendulum ? -24 : 6)));
            }
            dc.DrawText(Text("X, м →", muted), new Point(right - 2, originY + (pendulum ? 6 : -22)));
            dc.DrawLine(guide, ball, new Point(ball.X, originY));
        }
        dc.DrawLine(axis, new Point(left, originY), new Point(right, originY));
        dc.DrawLine(guide, new Point(left, ball.Y), ball);

        if (pendulum)
        {
            var pivot = Map(0, 0);
            dc.DrawLine(stroke, pivot, ball);
            dc.DrawEllipse(accent, null, pivot, 4, 4);
        }
        else if (state is FreeFallState)
        {
            dc.DrawLine(grid, new Point(originX, top), new Point(originX, bottom));
            if (state.Time > 0)
                dc.DrawLine(stroke, new Point(originX, top), ball);
        }
        else if (vm.Engine.History.Count > 1)
        {
            var history = vm.Engine.History;
            Point Position(ProjectileState s) => Map(s.X, s.Y);
            var path = new StreamGeometry();
            using (var context = path.Open())
            {
                context.BeginFigure(Position((ProjectileState)history[0]), false, false);
                int stride = Math.Max(1, history.Count / 800);
                for (int i = stride; i < history.Count - 1; i += stride)
                    context.LineTo(Position((ProjectileState)history[i]), true, false);
                context.LineTo(ball, true, false);
            }
            dc.DrawGeometry(null, stroke, path);
        }

        dc.DrawEllipse(accent, null, ball, 8, 8);
        string coordinates = $"Y = {Format(y, 0.01)} м";
        if (state is not FreeFallState) coordinates = $"X = {Format(x, 0.01)} м    " + coordinates;
        var caption = Text(coordinates, accent, 13);
        double boxWidth = caption.Width + 16, boxHeight = caption.Height + 8;
        double bx = ball.X + 14 + boxWidth < ActualWidth ? ball.X + 14 : ball.X - boxWidth - 14;
        double by = ball.Y - boxHeight - 10 >= top ? ball.Y - boxHeight - 10 : ball.Y + 10;
        var box = new Rect(Math.Clamp(bx, 0, Math.Max(0, ActualWidth - boxWidth)),
            Math.Clamp(by, top, Math.Max(top, bottom - boxHeight)), boxWidth, boxHeight);
        dc.DrawRoundedRectangle((Brush)FindResource("BackgroundBrush"), grid, box, 5, 5);
        dc.DrawText(caption, new Point(box.X + 8, box.Y + 4));
    }

    // Шаг выбирается из ряда 1, 2, 5 × 10ⁿ с учетом размера окна.
    private static double TickStep(double minimum)
    {
        double unit = Math.Pow(10, Math.Floor(Math.Log10(minimum)));
        double ratio = minimum / unit;
        return unit * (ratio <= 1 ? 1 : ratio <= 2 ? 2 : ratio <= 5 ? 5 : 10);
    }

    private static IEnumerable<double> Ticks(double extent, double step)
    {
        if (!double.IsFinite(step) || step <= 0 || !double.IsFinite(extent)) yield break;
        int count = (int)Math.Floor(extent / step + 1e-10);
        for (int i = 0; i <= count; i++) yield return i * step;
    }

    private static string Format(double value, double step)
    {
        if (value == 0) return "0";
        if (Math.Abs(value) >= 10000 || Math.Abs(value) < 0.001)
            return value.ToString("0.#E+0", Russian);
        return value.ToString(step < 0.01 ? "0.####" : "0.##", Russian);
    }
}

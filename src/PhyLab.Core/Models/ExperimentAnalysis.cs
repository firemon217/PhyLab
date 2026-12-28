using PhyLab.Core.Abstractions;
using PhyLab.Core.Simulation;

namespace PhyLab.Core.Models;

public sealed record Comparison(string Metric, double Prediction, double Actual)
{
    public double Difference => Math.Abs(Prediction - Actual);
    public double? Percent => Actual == 0 || !double.IsFinite(Difference / Actual * 100)
        ? null : Math.Abs(Difference / Actual * 100);
}

public static class ExperimentAnalysis
{
    public static string[] Metrics(IExperimentParameters settings) => settings switch
    {
        FreeFallParameters => ["Время падения, с", "Модуль скорости при ударе, м/с"],
        ProjectileParameters => ["Время полёта, с", "Дальность, м", "Максимальная высота над землёй, м"],
        PendulumParameters => ["Период, с", "Максимальный модуль угловой скорости, рад/с"],
        _ => throw new NotSupportedException()
    };

    public static double[]? Measure(SimulationEngine engine)
    {
        if (engine.Status == SimulationStatus.Completed)
        {
            if (engine.CurrentState is FreeFallState f) return [f.Time, Math.Abs(f.Velocity)];
            if (engine.CurrentState is ProjectileState p)
                return [p.Time, p.X, engine.History.Cast<ProjectileState>().Max(s => s.Y)];
        }
        if (engine.Status != SimulationStatus.Paused || engine.CurrentState is not PendulumState)
            return null;

        // Два последовательных пересечения вертикали разделены половиной периода.
        var previous = (PendulumState)engine.History[0];
        double? first = null;
        double peak = 0;
        foreach (var point in engine.History.Cast<PendulumState>())
        {
            peak = Math.Max(peak, Math.Abs(point.AngularVelocity));
            if ((previous.Angle < 0 && point.Angle >= 0) || (previous.Angle > 0 && point.Angle <= 0))
            {
                double crossing = previous.Time + (point.Time - previous.Time)
                    * (previous.Angle / (previous.Angle - point.Angle));
                if (first.HasValue) return [2 * (crossing - first.Value), peak];
                first = crossing;
            }
            previous = point;
        }
        return null;
    }
}

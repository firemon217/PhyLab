namespace PhyLab.Core.Mathematics;

/// <summary>Один шаг RK4 для системы x' = v, v' = a(x).</summary>
public static class RungeKuttaSolver
{
    public static (double Position, double Velocity) Step(
        double position, double velocity, double step, Func<double, double> acceleration)
    {
        ArgumentNullException.ThrowIfNull(acceleration);
        if (!double.IsFinite(step) || step <= 0)
            throw new ArgumentOutOfRangeException(nameof(step));

        double v1 = velocity;
        double a1 = acceleration(position);
        double v2 = velocity + step * a1 / 2;
        double a2 = acceleration(position + step * v1 / 2);
        double v3 = velocity + step * a2 / 2;
        double a3 = acceleration(position + step * v2 / 2);
        double v4 = velocity + step * a3;
        double a4 = acceleration(position + step * v3);

        return (position + step * (v1 + 2 * v2 + 2 * v3 + v4) / 6,
                velocity + step * (a1 + 2 * a2 + 2 * a3 + a4) / 6);
    }
}

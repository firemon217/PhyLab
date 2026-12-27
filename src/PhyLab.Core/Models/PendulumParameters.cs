using PhyLab.Core.Abstractions;

namespace PhyLab.Core.Models;

public sealed record PendulumParameters : IExperimentParameters
{
    public double Length { get; }
    public double InitialAngleDegrees { get; }
    public double Gravity { get; }

    public PendulumParameters(double length, double initialAngleDegrees, double gravity)
    {
        if (!double.IsFinite(length) || length <= 0)
            throw new ArgumentOutOfRangeException(nameof(length));
        if (!double.IsFinite(initialAngleDegrees) || initialAngleDegrees is < -90 or > 90)
            throw new ArgumentOutOfRangeException(nameof(initialAngleDegrees));
        if (!double.IsFinite(gravity) || gravity <= 0)
            throw new ArgumentOutOfRangeException(nameof(gravity));

        Length = length;
        InitialAngleDegrees = initialAngleDegrees;
        Gravity = gravity;
    }
}

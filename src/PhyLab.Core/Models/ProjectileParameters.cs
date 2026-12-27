using PhyLab.Core.Abstractions;

namespace PhyLab.Core.Models;

public sealed record ProjectileParameters : IExperimentParameters
{
    public double Height { get; }
    public double InitialVelocity { get; }
    public double AngleDegrees { get; }
    public double Gravity { get; }

    public ProjectileParameters(double height, double initialVelocity, double angleDegrees, double gravity)
    {
        if (!double.IsFinite(height) || height < 0)
            throw new ArgumentOutOfRangeException(nameof(height));
        if (!double.IsFinite(initialVelocity) || initialVelocity <= 0)
            throw new ArgumentOutOfRangeException(nameof(initialVelocity));
        if (!double.IsFinite(angleDegrees) || angleDegrees is < 0 or > 90)
            throw new ArgumentOutOfRangeException(nameof(angleDegrees));
        if (height == 0 && angleDegrees == 0)
            throw new ArgumentException("Для горизонтального броска задайте положительную высоту.", nameof(height));
        if (!double.IsFinite(gravity) || gravity <= 0)
            throw new ArgumentOutOfRangeException(nameof(gravity));

        Height = height;
        InitialVelocity = initialVelocity;
        AngleDegrees = angleDegrees;
        Gravity = gravity;
    }
}

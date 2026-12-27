using PhyLab.Core.Abstractions;

namespace PhyLab.Core.Models;

public sealed record FreeFallParameters : IExperimentParameters
{
    public double Height { get; }
    public double Gravity { get; }

    public FreeFallParameters(double height, double gravity)
    {
        if (!double.IsFinite(height) || height <= 0)
            throw new ArgumentOutOfRangeException(nameof(height), "Высота должна быть положительным конечным числом.");

        if (!double.IsFinite(gravity) || gravity <= 0)
            throw new ArgumentOutOfRangeException(nameof(gravity), "Ускорение должно быть положительным конечным числом.");

        Height = height;
        Gravity = gravity;
    }
}

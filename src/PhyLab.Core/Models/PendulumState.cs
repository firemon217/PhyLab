namespace PhyLab.Core.Models;

/// <summary>Угол в радианах, угловая скорость в радианах в секунду.</summary>
public sealed record PendulumState(double Time, double Angle, double AngularVelocity)
    : SimulationState(Time);

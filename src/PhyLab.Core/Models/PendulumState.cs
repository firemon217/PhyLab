namespace PhyLab.Core.Models;

public sealed record PendulumState(double Time, double Angle, double AngularVelocity) : SimulationState(Time);

namespace PhyLab.Core.Models;

public sealed record FreeFallState(double Time, double Height, double Velocity) : SimulationState(Time);

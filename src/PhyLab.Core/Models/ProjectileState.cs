namespace PhyLab.Core.Models;

public sealed record ProjectileState(double Time, double X, double Y, double VelocityX, double VelocityY)
    : SimulationState(Time);

namespace PhyLab.Core.Models;

/// <summary>Высота в метрах и проекция скорости в м/с на ось, направленную вверх.</summary>
public sealed record FreeFallState(double Time, double Height, double Velocity)
    : SimulationState(Time);

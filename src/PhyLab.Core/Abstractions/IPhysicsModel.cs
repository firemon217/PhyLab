using PhyLab.Core.Models;

namespace PhyLab.Core.Abstractions;

public interface IPhysicsModel
{
    SimulationState CurrentState { get; }
    bool IsCompleted { get; }

    /// <summary>Продвигает модель на положительный интервал времени в секундах.</summary>
    void Step(double deltaTime);
    void Reset();
}

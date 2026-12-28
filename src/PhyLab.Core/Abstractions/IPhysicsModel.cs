using PhyLab.Core.Models;

namespace PhyLab.Core.Abstractions;

public interface IPhysicsModel
{
    SimulationState CurrentState { get; }
    bool IsCompleted { get; }

    void Step(double deltaTime);
    void Reset();
}

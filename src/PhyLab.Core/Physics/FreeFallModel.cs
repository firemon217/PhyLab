using PhyLab.Core.Abstractions;
using PhyLab.Core.Models;
using PhyLab.Core.Simulation;

namespace PhyLab.Core.Physics;

public sealed class FreeFallModel : IPhysicsModel
{
    private readonly FreeFallParameters _parameters;
    private readonly double _impactTime;
    private readonly SimulationClock _clock = new();

    public FreeFallState CurrentState { get; private set; }
    SimulationState IPhysicsModel.CurrentState => CurrentState;
    public bool IsCompleted => CurrentState.Time >= _impactTime;

    public FreeFallModel(FreeFallParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        _parameters = parameters;
        _impactTime = Math.Sqrt(2 * parameters.Height / parameters.Gravity);
        CurrentState = new FreeFallState(0, parameters.Height, 0);
    }

    public void Step(double deltaTime)
    {
        double time = _clock.Advance(deltaTime, _impactTime);
        if (IsCompleted)
            return;
        double velocity = -_parameters.Gravity * time;
        double height = time == _impactTime
            ? 0
            : Math.Max(0, _parameters.Height + velocity * time / 2);

        CurrentState = new FreeFallState(time, height, velocity);
    }

    public void Reset()
    {
        _clock.Reset();
        CurrentState = new FreeFallState(0, _parameters.Height, 0);
    }
}

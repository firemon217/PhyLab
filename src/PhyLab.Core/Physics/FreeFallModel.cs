using PhyLab.Core.Abstractions;
using PhyLab.Core.Models;

namespace PhyLab.Core.Physics;

public sealed class FreeFallModel : IPhysicsModel
{
    private readonly FreeFallParameters _parameters;
    private readonly double _impactTime;
    private double _timeError;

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
        if (!double.IsFinite(deltaTime) || deltaTime <= 0)
            throw new ArgumentOutOfRangeException(nameof(deltaTime));

        if (IsCompleted)
            return;

        // Суммирование Кэхэна компенсирует округление при накоплении малых шагов.
        double step = deltaTime - _timeError;
        double nextTime = CurrentState.Time + step;
        _timeError = (nextTime - CurrentState.Time) - step;

        double time = Math.Min(nextTime, _impactTime);
        double velocity = -_parameters.Gravity * time;
        double height = time == _impactTime
            ? 0
            : Math.Max(0, _parameters.Height + velocity * time / 2);

        CurrentState = new FreeFallState(time, height, velocity);
    }

    public void Reset()
    {
        _timeError = 0;
        CurrentState = new FreeFallState(0, _parameters.Height, 0);
    }
}

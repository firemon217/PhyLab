using PhyLab.Core.Abstractions;
using PhyLab.Core.Mathematics;
using PhyLab.Core.Models;
using PhyLab.Core.Simulation;

namespace PhyLab.Core.Physics;

public sealed class PendulumModel : IPhysicsModel
{
    private readonly SimulationClock _clock = new();
    private readonly PendulumState _initial;
    private readonly Func<double, double> _acceleration;
    private readonly double _maxStep;

    public PendulumState CurrentState { get; private set; }
    SimulationState IPhysicsModel.CurrentState => CurrentState;
    public bool IsCompleted => false; // Без трения опыт останавливает пользователь.

    public PendulumModel(PendulumParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        double factor = parameters.Gravity / parameters.Length;
        if (!double.IsFinite(factor) || factor == 0)
            throw new ArgumentOutOfRangeException(nameof(parameters));
        _acceleration = angle => -factor * Math.Sin(angle);
        _maxStep = 0.02 / Math.Sqrt(factor);
        _initial = new PendulumState(0, parameters.InitialAngleDegrees * Math.PI / 180, 0);
        CurrentState = _initial;
    }

    public void Step(double deltaTime)
    {
        // Ограничиваем фазовый шаг, чтобы крупный интервал не нарушал точность RK4.
        double count = Math.Ceiling(deltaTime / _maxStep);
        if (!double.IsFinite(count) || count > 100_000 || deltaTime <= 0)
            throw new ArgumentOutOfRangeException(nameof(deltaTime));

        int steps = Math.Max(1, (int)count);
        double angle = CurrentState.Angle;
        double velocity = CurrentState.AngularVelocity;
        for (int i = 0; i < steps; i++)
            (angle, velocity) = RungeKuttaSolver.Step(angle, velocity, deltaTime / steps, _acceleration);

        CurrentState = new PendulumState(_clock.Advance(deltaTime), angle, velocity);
    }

    public void Reset()
    {
        _clock.Reset();
        CurrentState = _initial;
    }
}

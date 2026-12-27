using PhyLab.Core.Abstractions;
using PhyLab.Core.Models;
using PhyLab.Core.Simulation;

namespace PhyLab.Core.Physics;

public sealed class ProjectileMotionModel : IPhysicsModel
{
    private readonly SimulationClock _clock = new();
    private readonly ProjectileState _initial;
    private readonly double _gravity;

    public ProjectileState CurrentState { get; private set; }
    SimulationState IPhysicsModel.CurrentState => CurrentState;
    public double FlightTime { get; }
    public double Range => _initial.VelocityX * FlightTime;
    public double MaximumHeight => _initial.Y + _initial.VelocityY * _initial.VelocityY / (2 * _gravity);
    public bool IsCompleted => CurrentState.Time >= FlightTime;

    public ProjectileMotionModel(ProjectileParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        _gravity = parameters.Gravity;
        double angle = parameters.AngleDegrees * Math.PI / 180;
        double vx = parameters.AngleDegrees == 90 ? 0 : parameters.InitialVelocity * Math.Cos(angle);
        double vy = parameters.InitialVelocity * Math.Sin(angle);
        _initial = new ProjectileState(0, 0, parameters.Height, vx, vy);
        CurrentState = _initial;
        // Положительный корень уравнения y(t) = 0 учитывает высоту старта.
        FlightTime = (vy + Math.Sqrt(vy * vy + 2 * _gravity * parameters.Height)) / _gravity;
    }

    public void Step(double deltaTime)
    {
        double time = _clock.Advance(deltaTime, FlightTime);
        if (IsCompleted)
            return;

        double y = _initial.Y + time * (_initial.VelocityY - _gravity * time / 2);
        CurrentState = new ProjectileState(time, _initial.VelocityX * time,
            time == FlightTime ? 0 : Math.Max(0, y), _initial.VelocityX, _initial.VelocityY - _gravity * time);
    }

    public void Reset()
    {
        _clock.Reset();
        CurrentState = _initial;
    }
}

using PhyLab.Core.Abstractions;
using PhyLab.Core.Models;

namespace PhyLab.Core.Simulation;

public sealed class SimulationEngine
{
    private const double StepSeconds = 0.001;
    private const int StepsPerSample = 10;
    private const long UnitsPerStep = 2 * TimeSpan.TicksPerMillisecond;
    private const int MaxStepsPerUpdate = 10_000;

    private readonly IPhysicsModel _model;
    private readonly SimulationHistory _history = new();
    private long _pendingUnits;
    private int _stepsSinceSample;
    private double _playbackSpeed = 1;

    public SimulationStatus Status { get; private set; }
    public SimulationState CurrentState => _model.CurrentState;
    public IReadOnlyList<SimulationState> History => _history.Samples;

    public double PlaybackSpeed
    {
        get => _playbackSpeed;
        set
        {
            if (value is not (0.5 or 1.0))
                throw new ArgumentOutOfRangeException(nameof(value), "Допустимая скорость: 0,5× или 1×.");
            _playbackSpeed = value;
        }
    }

    public SimulationEngine(IPhysicsModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        _model = model;
        Reset();
    }

    public void Start()
    {
        RequireStatus(SimulationStatus.Idle);
        _history.Record(CurrentState, permanent: true);
        Status = SimulationStatus.Running;
    }

    public void Pause()
    {
        RequireStatus(SimulationStatus.Running);
        Status = SimulationStatus.Paused;
    }

    public void Resume()
    {
        RequireStatus(SimulationStatus.Paused);
        Status = SimulationStatus.Running;
    }

    public void Reset()
    {
        _model.Reset();
        _pendingUnits = 0;
        _stepsSinceSample = 0;
        _history.Clear();
        Status = SimulationStatus.Idle;
    }

    /// <summary>Получает реальное время между кадрами, без времени паузы.</summary>
    public void Advance(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(elapsed));
        if (Status != SimulationStatus.Running)
            return;

        // Единица равна половине тика TimeSpan: при 0,5× не теряются нечетные тики.
        int unitsPerTick = PlaybackSpeed == 1 ? 2 : 1;
        if (elapsed.Ticks > (long.MaxValue - _pendingUnits) / unitsPerTick)
            throw new ArgumentOutOfRangeException(nameof(elapsed));
        _pendingUnits += elapsed.Ticks * unitsPerTick;

        // После долгой задержки оставляем часть работы на следующие кадры.
        long steps = Math.Min(_pendingUnits / UnitsPerStep, MaxStepsPerUpdate);
        for (int i = 0; i < steps; i++)
        {
            _model.Step(StepSeconds);
            _pendingUnits -= UnitsPerStep;
            _stepsSinceSample++;
            bool sample = _stepsSinceSample == StepsPerSample;
            if (sample || _model.IsCompleted || i == steps - 1)
                _history.Record(CurrentState, permanent: sample || _model.IsCompleted);
            if (sample)
                _stepsSinceSample = 0;

            if (_model.IsCompleted)
            {
                _pendingUnits = 0;
                Status = SimulationStatus.Completed;
                break;
            }
        }
    }

    private void RequireStatus(SimulationStatus expected)
    {
        if (Status != expected)
            throw new InvalidOperationException($"Ожидалось состояние {expected}, текущее состояние: {Status}.");
    }
}

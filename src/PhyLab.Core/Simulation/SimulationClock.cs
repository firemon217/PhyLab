namespace PhyLab.Core.Simulation;

internal sealed class SimulationClock
{
    private double _time;
    private double _error;

    public double Advance(double deltaTime, double endTime = double.PositiveInfinity)
    {
        if (!double.IsFinite(deltaTime) || deltaTime <= 0)
            throw new ArgumentOutOfRangeException(nameof(deltaTime));

        if (_time >= endTime)
            return endTime;

        // Суммирование Кэхэна компенсирует округление при накоплении малых шагов.
        double step = deltaTime - _error;
        double next = _time + step;
        _error = (next - _time) - step;
        _time = Math.Min(next, endTime);
        return _time;
    }

    public void Reset() => (_time, _error) = (0, 0);
}

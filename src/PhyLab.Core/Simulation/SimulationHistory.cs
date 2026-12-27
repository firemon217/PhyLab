using PhyLab.Core.Models;

namespace PhyLab.Core.Simulation;

internal sealed class SimulationHistory
{
    private readonly List<SimulationState> _samples = [];
    private bool _hasIntermediatePoint;

    public IReadOnlyList<SimulationState> Samples { get; }

    public SimulationHistory() => Samples = _samples.AsReadOnly();

    // Между регулярными отсчетами последняя точка следует за текущим кадром.
    public void Record(SimulationState state, bool permanent)
    {
        if (_hasIntermediatePoint)
            _samples[^1] = state;
        else
            _samples.Add(state);

        _hasIntermediatePoint = !permanent;
    }

    public void Clear()
    {
        _samples.Clear();
        _hasIntermediatePoint = false;
    }
}

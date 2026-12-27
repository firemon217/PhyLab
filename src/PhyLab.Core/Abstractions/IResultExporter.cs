using PhyLab.Core.Models;

namespace PhyLab.Core.Abstractions;

public interface IResultExporter
{
    void Export(string path, IReadOnlyList<SimulationState> samples);
}

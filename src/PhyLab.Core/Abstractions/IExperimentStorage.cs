namespace PhyLab.Core.Abstractions;

public interface IExperimentStorage
{
    void Save(string path, IExperimentParameters parameters);
    IExperimentParameters Load(string path);
}

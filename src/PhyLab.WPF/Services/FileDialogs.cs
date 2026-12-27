using Microsoft.Win32;

namespace PhyLab.WPF.Services;

public interface IFileDialogs
{
    string? OpenExperiment();
    string? SaveExperiment();
    string? ExportMeasurements();
}

internal sealed class FileDialogs : IFileDialogs
{
    private const string Json = "Эксперимент PhyLab (*.json)|*.json";

    public string? OpenExperiment()
    {
        var dialog = new OpenFileDialog { Filter = Json };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? SaveExperiment() => Save(Json, "PhyLab.json");
    public string? ExportMeasurements() => Save("Таблица измерений (*.csv)|*.csv", "PhyLab.csv");

    private static string? Save(string filter, string name)
    {
        var dialog = new SaveFileDialog { Filter = filter, FileName = name };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}

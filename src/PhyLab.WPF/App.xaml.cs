using System.Windows;
using PhyLab.Infrastructure.Export;
using PhyLab.Infrastructure.Serialization;
using PhyLab.WPF.Services;
using PhyLab.WPF.ViewModels;
using PhyLab.WPF.Views;

namespace PhyLab.WPF;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var vm = new MainViewModel(new JsonExperimentStorage(), new CsvResultExporter(), new FileDialogs());
        MainWindow = new MainWindow(vm);
        MainWindow.Show();
    }
}

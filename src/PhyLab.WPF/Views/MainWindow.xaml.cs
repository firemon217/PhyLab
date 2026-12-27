using System.Windows;

namespace PhyLab.WPF.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Models.ItemsSource = ModelPreview.All;
        Models.SelectedIndex = 1;
    }
}

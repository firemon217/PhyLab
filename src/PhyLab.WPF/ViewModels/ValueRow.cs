using CommunityToolkit.Mvvm.ComponentModel;

namespace PhyLab.WPF.ViewModels;

public sealed partial class ValueRow(string key, string initialValue) : ObservableObject
{
    public string Key { get; } = key;

    [ObservableProperty]
    private string _value = initialValue;
}

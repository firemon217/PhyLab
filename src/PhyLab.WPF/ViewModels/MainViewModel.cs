using System.Globalization;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PhyLab.Core.Abstractions;
using PhyLab.Core.Models;
using PhyLab.Core.Physics;
using PhyLab.Core.Simulation;
using PhyLab.WPF.Services;

namespace PhyLab.WPF.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly IExperimentStorage _storage;
    private readonly IResultExporter _exporter;
    private readonly IFileDialogs _dialogs;
    private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");
    private readonly IExperimentParameters[] _settings =
    [
        new FreeFallParameters(19.62, 9.81),
        new ProjectileParameters(0, 20, 45, 9.81),
        new PendulumParameters(1, 30, 9.81)
    ];

    public string[] ModelNames { get; } = ["Свободное падение", "Бросок под углом", "Маятник"];
    public ValueRow[] Parameters { get; private set; } = [];
    public ValueRow[] Measurements { get; private set; } = [];
    public SimulationEngine Engine { get; private set; } = null!;
    public IPhysicsModel Model { get; private set; } = null!;
    public IExperimentParameters Settings => _settings[SelectedIndex];
    public string GraphTitle => SelectedIndex == 2 ? "Угол, °" : "Высота, м";
    public bool CanEdit => Engine.Status == SimulationStatus.Idle;
    public bool IsRunning => Engine.Status == SimulationStatus.Running;
    public bool CanSwitch => !IsRunning;
    public bool HalfSpeed => Engine.PlaybackSpeed == 0.5;
    public string ActionText => Engine.Status switch
    {
        SimulationStatus.Running => "Пауза",
        SimulationStatus.Paused => "Продолжить",
        SimulationStatus.Completed => "Повторить",
        _ => "Запустить"
    };
    public string StatusText => Engine.Status switch
    {
        SimulationStatus.Running => "Идёт расчёт",
        SimulationStatus.Paused => "На паузе",
        SimulationStatus.Completed => "Завершено",
        _ => _valid ? "Готов к запуску" : "Проверьте ввод"
    };

    private bool _valid;
    private int _selectedIndex = 1;
    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            if (value >= 0 && value < _settings.Length && value != _selectedIndex && CanSwitch)
                Select(_settings[value]);
        }
    }

    [ObservableProperty]
    private string _message = "";

    public MainViewModel(IExperimentStorage storage, IResultExporter exporter, IFileDialogs dialogs)
    {
        _storage = storage;
        _exporter = exporter;
        _dialogs = dialogs;
        Select(Settings);
    }

    private static ValueRow Field(string label, double number) => new(label, number.ToString("R", Russian));

    private void Select(IExperimentParameters settings)
    {
        var model = CreateCheckedModel(settings);
        _selectedIndex = settings switch { FreeFallParameters => 0, ProjectileParameters => 1, _ => 2 };
        Parameters = settings switch
        {
            FreeFallParameters p => [Field("Высота, м", p.Height), Field("g, м/с²", p.Gravity)],
            ProjectileParameters p => [Field("Высота, м", p.Height), Field("Скорость, м/с", p.InitialVelocity),
                Field("Угол, °", p.AngleDegrees), Field("g, м/с²", p.Gravity)],
            PendulumParameters p => [Field("Длина, м", p.Length), Field("Угол, °", p.InitialAngleDegrees), Field("g, м/с²", p.Gravity)],
            _ => throw new NotSupportedException()
        };
        foreach (var field in Parameters)
            field.PropertyChanged += (_, _) => ValidateInput();

        string[] labels = _selectedIndex switch
        {
            0 => ["Время", "Высота", "Скорость Y"],
            1 => ["Время", "Координата X", "Высота", "Скорость X", "Скорость Y"],
            _ => ["Время", "Угол", "Угл. скорость"]
        };
        Measurements = labels.Select(label => new ValueRow(label, "")).ToArray();
        SetModel(settings, model);
        OnPropertyChanged(nameof(SelectedIndex));
        OnPropertyChanged(nameof(Parameters));
        OnPropertyChanged(nameof(Measurements));
        OnPropertyChanged(nameof(GraphTitle));
    }

    private void SetModel(IExperimentParameters settings, IPhysicsModel model)
    {
        _settings[_selectedIndex] = settings;
        Model = model;
        Engine = new SimulationEngine(model) { PlaybackSpeed = Engine?.PlaybackSpeed ?? 1 };
        Message = "";
        _valid = true;
        Refresh();
    }

    private double Read(int index)
    {
        var field = Parameters[index];
        if (!double.TryParse(field.Value.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture,
                out var value) || !double.IsFinite(value))
            throw new FormatException($"«{field.Key}» — введите число.");
        return value;
    }

    private static IPhysicsModel CreateCheckedModel(IExperimentParameters settings)
    {
        var model = PhysicsModelFactory.Create(settings);
        // Проверяем пределы арифметики до замены уже открытого опыта.
        bool supported = settings switch
        {
            FreeFallParameters f => double.IsFinite(2 * f.Height / f.Gravity)
                && 2 * f.Height / f.Gravity > 0 && double.IsFinite(2 * f.Height * f.Gravity),
            PendulumParameters p => Math.Sqrt(p.Gravity / p.Length) * 0.001 <= 0.02 * 100_000,
            _ when model is ProjectileMotionModel m => double.IsFinite(m.Range)
                && double.IsFinite(m.MaximumHeight) && double.IsFinite(m.FlightTime) && m.FlightTime > 0,
            _ => false
        };
        if (!supported)
            throw new ArgumentException("Значения выходят за пределы численного расчёта.");
        return model;
    }

    private void ValidateInput()
    {
        try
        {
            IExperimentParameters settings = SelectedIndex switch
            {
                0 => new FreeFallParameters(Read(0), Read(1)),
                1 => new ProjectileParameters(Read(0), Read(1), Read(2), Read(3)),
                _ => new PendulumParameters(Read(0), Read(1), Read(2))
            };
            SetModel(settings, CreateCheckedModel(settings));
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException)
        {
            _valid = false;
            Message = ex is ArgumentException error ? error.ParamName switch
            {
                "angleDegrees" => "Угол броска от 0° до 90°.",
                "initialAngleDegrees" => "Отклонение от −90° до 90°.",
                "height" when SelectedIndex == 1 => "Высота ≥ 0. При угле 0° высота должна быть больше нуля.",
                "height" => "Высота должна быть больше нуля.",
                "initialVelocity" => "Скорость должна быть больше нуля.",
                "gravity" => "Ускорение должно быть больше нуля.",
                "length" => "Длина должна быть больше нуля.",
                _ => "Проверьте диапазон значений."
            } : ex.Message;
            Refresh();
        }
    }

    private bool CanStart() => _valid;
    private bool CanExport() => !IsRunning && Engine.History.Count > 0;
    private bool CanSave() => !IsRunning && _valid;
    private bool CanOpen() => !IsRunning;

    [RelayCommand(CanExecute = nameof(CanStart))]
    private void Toggle()
    {
        Message = "";
        switch (Engine.Status)
        {
            case SimulationStatus.Running: Engine.Pause(); break;
            case SimulationStatus.Paused: Engine.Resume(); break;
            default:
                Engine.Reset();
                Engine.Start();
                break;
        }
        Refresh();
    }

    [RelayCommand]
    private void Reset() => Select(Settings);

    [RelayCommand]
    private void SetSpeed(string speed)
    {
        Engine.PlaybackSpeed = speed == "half" ? 0.5 : 1;
        OnPropertyChanged(nameof(HalfSpeed));
    }

    [RelayCommand(CanExecute = nameof(CanOpen))]
    private void Open() => FileAction(_dialogs.OpenExperiment, path => Select(_storage.Load(path)));

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save() => FileAction(_dialogs.SaveExperiment, path => _storage.Save(path, Settings));

    [RelayCommand(CanExecute = nameof(CanExport))]
    private void Export() => FileAction(_dialogs.ExportMeasurements, path => _exporter.Export(path, Engine.History));

    private void FileAction(Func<string?> choosePath, Action<string> action)
    {
        try
        {
            if (choosePath() is not { } path) return;
            action(path);
            Message = "";
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
        {
            Message = ex.Message;
        }
    }

    public void Advance(TimeSpan elapsed)
    {
        if (!IsRunning) return;
        try
        {
            Engine.Advance(elapsed);
            if (Engine.Status == SimulationStatus.Completed) Refresh();
            else UpdateMeasurements();
        }
        catch (ArgumentOutOfRangeException)
        {
            Engine.Reset();
            Message = "Слишком большой шаг расчёта. Измените длину или ускорение.";
            Refresh();
        }
    }

    private void Refresh()
    {
        UpdateMeasurements();
        OnPropertyChanged(nameof(ActionText));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(CanEdit));
        OnPropertyChanged(nameof(CanSwitch));
        OnPropertyChanged(nameof(HalfSpeed));
        ToggleCommand.NotifyCanExecuteChanged();
        OpenCommand.NotifyCanExecuteChanged();
        SaveCommand.NotifyCanExecuteChanged();
        ExportCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(Engine));
    }

    private void UpdateMeasurements()
    {
        void Show(int i, double number, string unit)
        {
            string format = Math.Abs(number) >= 10000 ? "0.##E+0" : "0.00";
            Measurements[i].Value = number.ToString(format, Russian) + " " + unit;
        }
        Show(0, Engine.CurrentState.Time, "с");
        switch (Engine.CurrentState)
        {
            case FreeFallState f:
                Show(1, f.Height, "м");
                Show(2, f.Velocity, "м/с");
                break;
            case ProjectileState p:
                Show(1, p.X, "м");
                Show(2, p.Y, "м");
                Show(3, p.VelocityX, "м/с");
                Show(4, p.VelocityY, "м/с");
                break;
            case PendulumState m:
                Show(1, m.Angle * 180 / Math.PI, "°");
                Show(2, m.AngularVelocity, "рад/с");
                break;
        }
    }
}

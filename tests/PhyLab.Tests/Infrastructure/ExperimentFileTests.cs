using System.Globalization;
using System.Text.Json;
using PhyLab.Core.Abstractions;
using PhyLab.Core.Models;
using PhyLab.Core.Physics;
using PhyLab.Core.Simulation;
using PhyLab.Infrastructure.Export;
using PhyLab.Infrastructure.Serialization;
using Xunit;

namespace PhyLab.Tests.Infrastructure;

public sealed class ExperimentFileTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
    private readonly IExperimentStorage _storage = new JsonExperimentStorage();
    private readonly IResultExporter _exporter = new CsvResultExporter();

    public void Dispose() => File.Delete(_path);

    [Theory]
    [InlineData("FreeFall")]
    [InlineData("ProjectileMotion")]
    [InlineData("Pendulum")]
    public void SavedExperiment_ReproducesOriginalState(string modelType)
    {
        IExperimentParameters original = modelType switch
        {
            "FreeFall" => new FreeFallParameters(19.62, 9.81),
            "ProjectileMotion" => new ProjectileParameters(0, 20, 60, 9.81),
            "Pendulum" => new PendulumParameters(1, -30, 9.81),
            _ => throw new ArgumentException(nameof(modelType))
        };
        _storage.Save(_path, original);
        using var json = JsonDocument.Parse(File.ReadAllText(_path));
        Assert.Equal(1, json.RootElement.GetProperty("version").GetInt32());
        Assert.Equal(modelType, json.RootElement.GetProperty("modelType").GetString());

        var restored = new JsonExperimentStorage().Load(_path);
        Assert.Equal(original, restored);
        var first = PhysicsModelFactory.Create(original);
        var second = PhysicsModelFactory.Create(restored);
        first.Step(0.5);
        second.Step(0.5);
        Assert.Equal(first.CurrentState, second.CurrentState);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{broken")]
    [InlineData("null")]
    [InlineData("""{"version":2,"modelType":"FreeFall","parameters":{}}""")]
    [InlineData("""{"version":1,"modelType":"Unknown","parameters":{}}""")]
    [InlineData("""{"version":1,"modelType":"Pendulum","parameters":null}""")]
    [InlineData("""{"version":1,"modelType":"Pendulum","parameters":{"length":1,"gravity":9.81}}""")]
    [InlineData("""{"version":1,"modelType":"FreeFall","parameters":{"height":-1,"gravity":9.81}}""")]
    [InlineData("""{"version":1,"modelType":"FreeFall","parameters":{"height":1,"height":3,"gravity":9.81}}""")]
    public void Load_RejectsInvalidFile(string content)
    {
        File.WriteAllText(_path, content);
        Assert.Throws<InvalidDataException>(() => _storage.Load(_path));
    }

    [Fact]
    public void Load_MissingFile_ReportsFileNotFound()
    {
        Assert.Throws<FileNotFoundException>(() => _storage.Load(_path));
    }

    [Fact]
    public void Save_ReplacesPreviousExperiment()
    {
        _storage.Save(_path, new ProjectileParameters(0, 20, 60, 9.81));
        var replacement = new FreeFallParameters(5, 10);
        _storage.Save(_path, replacement);
        Assert.Equal(replacement, _storage.Load(_path));
    }

    [Fact]
    public void Export_AtPause_IncludesCurrentFrameBetweenRegularSamples()
    {
        var engine = new SimulationEngine(new ProjectileMotionModel(new(0, 20, 45, 9.81)));
        engine.Start();
        engine.Advance(TimeSpan.FromMilliseconds(17));
        engine.Pause();
        var state = Assert.IsType<ProjectileState>(engine.CurrentState);
        _exporter.Export(_path, engine.History);

        var lines = File.ReadAllLines(_path);
        Assert.Equal(4, lines.Length);
        Assert.Equal("Time_s;X_m;Y_m;Vx_m_s;Vy_m_s", lines[0]);
        var values = lines[^1].Split(';').Select(s => double.Parse(s, CultureInfo.InvariantCulture));
        Assert.Equal(new[] { 0.017, state.X, state.Y, state.VelocityX, state.VelocityY }, values);
    }

    [Fact]
    public void Export_FreeFall_UsesDecimalPointUnderRussianCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ru-RU");
            _exporter.Export(_path, [new FreeFallState(1, 14.715, -9.81)]);
            Assert.Equal(new[] { "Time_s;Height_m;VelocityY_m_s", "1;14.715;-9.81" }, File.ReadAllLines(_path));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Export_Pendulum_KeepsRadians()
    {
        _exporter.Export(_path, [new PendulumState(0, -0.5, 0)]);
        Assert.Equal(new[] { "Time_s;Angle_rad;AngularVelocity_rad_s", "0;-0.5;0" }, File.ReadAllLines(_path));
    }

    [Fact]
    public void Export_EmptyHistory_DoesNotCreateFile()
    {
        Assert.Throws<ArgumentException>(() => _exporter.Export(_path, []));
        Assert.False(File.Exists(_path));
    }

    [Fact]
    public void Export_InvalidHistory_PreservesExistingFile()
    {
        File.WriteAllText(_path, "original");
        var first = new FreeFallState(0, 10, 0);
        Assert.Throws<InvalidDataException>(() => _exporter.Export(_path, [first, first]));
        Assert.Throws<InvalidDataException>(() => _exporter.Export(_path, [first, new PendulumState(1, 0, 0)]));
        Assert.Equal("original", File.ReadAllText(_path));
    }
}

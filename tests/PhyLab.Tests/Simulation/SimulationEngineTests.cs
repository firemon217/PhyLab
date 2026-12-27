using PhyLab.Core.Models;
using PhyLab.Core.Physics;
using PhyLab.Core.Simulation;
using Xunit;

namespace PhyLab.Tests.Simulation;

public class SimulationEngineTests
{
    private static SimulationEngine CreateFall() =>
        new(PhysicsModelFactory.Create(new FreeFallParameters(19.62, 9.81)));

    private static SimulationEngine CreatePendulum() =>
        new(PhysicsModelFactory.Create(new PendulumParameters(1, 30, 9.81)));

    [Fact]
    public void Start_RecordsInitialStateOnlyOnce()
    {
        var engine = CreateFall();
        engine.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(SimulationStatus.Idle, engine.Status);
        Assert.Empty(engine.History);
        engine.Start();
        Assert.Throws<InvalidOperationException>(engine.Start);
        Assert.Equal(new FreeFallState(0, 19.62, 0), Assert.Single(engine.History));
    }

    [Fact]
    public void Pause_KeepsLatestMeasurementAndResumeUsesNewSpeed()
    {
        var engine = CreatePendulum();
        engine.Start();
        engine.Advance(TimeSpan.FromMilliseconds(17));
        engine.Pause();
        var paused = engine.CurrentState;
        engine.PlaybackSpeed = 0.5;
        engine.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(SimulationStatus.Paused, engine.Status);
        Assert.Same(paused, engine.CurrentState);
        Assert.Same(paused, engine.History[^1]);
        Assert.Equal(new[] { 0, 0.01, 0.017 }, engine.History.Select(point => point.Time));

        engine.Resume();
        engine.Advance(TimeSpan.FromMilliseconds(6));
        Assert.Equal(0.020, engine.CurrentState.Time, 12);
        Assert.Equal(new[] { 0, 0.01, 0.02 }, engine.History.Select(point => point.Time));
    }

    [Fact]
    public void FrameRateAndSpeed_DoNotChangePendulumSamples()
    {
        var normal = CreatePendulum();
        var slow = CreatePendulum();
        normal.Start();
        slow.PlaybackSpeed = 0.5;
        slow.Start();
        normal.Advance(TimeSpan.FromSeconds(1));
        for (int i = 0; i < 60; i++)
        {
            long ticks = i % 3 == 0 ? 333334 : 333333;
            slow.Advance(TimeSpan.FromTicks(ticks));
        }

        Assert.Equal(101, normal.History.Count);
        Assert.Equal(normal.History.ToArray(), slow.History.ToArray());
    }

    [Fact]
    public void Projectile_RecordsImpactBetweenRegularSamplesExactlyOnce()
    {
        var engine = new SimulationEngine(PhysicsModelFactory.Create(new ProjectileParameters(0, 20, 30, 9.81)));
        engine.Start();
        engine.Advance(TimeSpan.FromSeconds(4));
        engine.Advance(TimeSpan.FromSeconds(1));
        var last = Assert.IsType<ProjectileState>(engine.History[^1]);
        Assert.Equal(SimulationStatus.Completed, engine.Status);
        Assert.Equal(0, last.Y);
        Assert.Equal(20 / 9.81, last.Time, 10);
        Assert.Equal(2.03, engine.History[^2].Time, 10);
        Assert.Same(last, engine.CurrentState);
        Assert.Throws<InvalidOperationException>(engine.Resume);
    }

    [Fact]
    public void Fall_StopsAtTwoSecondsAndResetsForAnotherRun()
    {
        var engine = CreateFall();
        engine.Start();
        engine.Advance(TimeSpan.FromSeconds(2));
        Assert.Equal(SimulationStatus.Completed, engine.Status);
        Assert.Equal(201, engine.History.Count);
        Assert.Equal(new FreeFallState(2, 0, -19.62), engine.History[^1]);
        engine.Reset();
        Assert.Empty(engine.History);
        Assert.Equal(SimulationStatus.Idle, engine.Status);
        engine.Start();
        Assert.Equal(new FreeFallState(0, 19.62, 0), engine.CurrentState);
    }

    [Fact]
    public void Reset_DiscardsPartialTimeStep()
    {
        var engine = CreateFall();
        engine.Start();
        engine.Advance(TimeSpan.FromTicks(9999));
        engine.Reset();
        engine.Start();
        engine.Advance(TimeSpan.FromTicks(1));
        Assert.Equal(0, engine.CurrentState.Time);
        engine.Advance(TimeSpan.FromTicks(9999));
        Assert.Equal(0.001, engine.CurrentState.Time);
    }

    [Fact]
    public void LongDelay_CarriesRemainingStepsToNextUpdate()
    {
        var engine = CreatePendulum();
        engine.Start();
        engine.Advance(TimeSpan.FromSeconds(11));
        Assert.Equal(10, engine.CurrentState.Time);
        engine.Advance(TimeSpan.Zero);
        Assert.Equal(11, engine.CurrentState.Time);
    }

    [Fact]
    public void InvalidCommands_DoNotChangeState()
    {
        var engine = CreateFall();
        Assert.Throws<InvalidOperationException>(engine.Pause);
        Assert.Throws<InvalidOperationException>(engine.Resume);
        Assert.Throws<ArgumentOutOfRangeException>(() => engine.PlaybackSpeed = double.NaN);
        engine.Start();
        Assert.Throws<ArgumentOutOfRangeException>(() => engine.Advance(TimeSpan.FromSeconds(-1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => engine.Advance(TimeSpan.MaxValue));
        Assert.Equal(1, engine.PlaybackSpeed);
        Assert.Equal(0, engine.CurrentState.Time);
    }
}

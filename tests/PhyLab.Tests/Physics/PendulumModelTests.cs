using PhyLab.Core.Physics;
using Xunit;
using Xunit.Abstractions;

namespace PhyLab.Tests.Physics;

public class PendulumModelTests(ITestOutputHelper output)
{
    [Fact]
    public void SmallAngle_TenPeriodsAreWithinOnePercentOfLinearApproximation()
    {
        var model = new PendulumModel(new(1, 5, 9.81));
        var crossings = new List<double>();
        for (int i = 0; i < 22000 && crossings.Count < 11; i++)
        {
            var before = model.CurrentState;
            model.Step(0.001);
            var after = model.CurrentState;
            if (before.Angle > 0 && after.Angle <= 0)
            {
                double fraction = before.Angle / (before.Angle - after.Angle);
                crossings.Add(before.Time + fraction * (after.Time - before.Time));
            }
        }

        Assert.Equal(11, crossings.Count);
        double period = (crossings[^1] - crossings[0]) / 10;
        double reference = 2 * Math.PI / Math.Sqrt(9.81);
        double error = Math.Abs(period / reference - 1);
        output.WriteLine($"Period: {period:F8} s, reference: {reference:F8} s, difference: {error:P5}");
        Assert.True(error < 0.01);
    }

    [Fact]
    public void LargeAngle_ConservesEnergyAndReturnsToInitialStateOnReset()
    {
        var model = new PendulumModel(new(1, 90, 9.81));
        var initial = model.CurrentState;
        for (int i = 0; i < 100; i++)
        {
            model.Step(0.2);
            var state = model.CurrentState;
            double energy = 0.5 * Math.Pow(state.AngularVelocity, 2) + 9.81 * (1 - Math.Cos(state.Angle));
            Assert.InRange(Math.Abs(energy - 9.81), 0, 1e-6);
        }
        Assert.False(model.IsCompleted);
        model.Reset();
        Assert.Equal(initial, model.CurrentState);
    }

    [Fact]
    public void ZeroAngle_RemainsAtRest()
    {
        var model = new PendulumModel(new(1, 0, 9.81));
        model.Step(1);
        Assert.Equal(0, model.CurrentState.Angle);
        Assert.Equal(0, model.CurrentState.AngularVelocity);
    }

    [Theory]
    [InlineData(0, 5, 9.81)]
    [InlineData(1, -91, 9.81)]
    [InlineData(1, 91, 9.81)]
    [InlineData(1, 5, double.PositiveInfinity)]
    public void InvalidParameters_AreRejected(double length, double angle, double gravity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PendulumModel(new(length, angle, gravity)));
    }
}

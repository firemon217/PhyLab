using PhyLab.Core.Physics;
using Xunit;

namespace PhyLab.Tests.Physics;

public class ProjectileMotionModelTests
{
    [Fact]
    public void ComplementaryAngles_HaveSameRangeButDifferentFlightTimes()
    {
        var low = new ProjectileMotionModel(new(0, 20, 30, 9.81));
        var high = new ProjectileMotionModel(new(0, 20, 60, 9.81));
        low.Step(5);
        high.Step(5);

        Assert.Equal(35.31, low.CurrentState.X, 2);
        Assert.Equal(low.CurrentState.X, high.CurrentState.X, 10);
        Assert.True(high.CurrentState.Time > low.CurrentState.Time);
        Assert.True(high.MaximumHeight > low.MaximumHeight);
    }

    [Fact]
    public void FortyFiveDegrees_ReachesApexAtHalfFlightTime()
    {
        var model = new ProjectileMotionModel(new(0, 20, 45, 10));
        model.Step(model.FlightTime / 2);
        Assert.Equal(20, model.CurrentState.X, 10);
        Assert.Equal(10, model.CurrentState.Y, 10);
        Assert.Equal(0, model.CurrentState.VelocityY, 10);
        Assert.Equal(40, model.Range, 10);
    }

    [Fact]
    public void HorizontalLaunch_StopsAtGroundAndCanReset()
    {
        var model = new ProjectileMotionModel(new(19.62, 5, 0, 9.81));
        var initial = model.CurrentState;
        model.Step(0.7);
        model.Step(2);
        Assert.True(model.IsCompleted);
        Assert.Equal(10, model.CurrentState.X);
        Assert.Equal(0, model.CurrentState.Y);
        Assert.Equal(2, model.CurrentState.Time);
        model.Reset();
        Assert.Equal(initial, model.CurrentState);
        model.Step(1);
        Assert.Equal(5, model.CurrentState.X);
    }

    [Fact]
    public void VerticalLaunch_HasNoHorizontalDrift()
    {
        var model = new ProjectileMotionModel(new(0, 20, 90, 10));
        model.Step(2);
        Assert.Equal(20, model.CurrentState.Y);
        model.Step(2);
        Assert.Equal(0, model.CurrentState.X);
        Assert.Equal(-20, model.CurrentState.VelocityY);
    }

    [Theory]
    [InlineData(0, 20, 0, 10)]
    [InlineData(-1, 20, 45, 10)]
    [InlineData(1, 0, 45, 10)]
    [InlineData(1, 20, 91, 10)]
    [InlineData(1, 20, double.NaN, 10)]
    [InlineData(1, 20, 45, 0)]
    public void InvalidLaunch_IsRejected(double height, double speed, double angle, double gravity)
    {
        Assert.ThrowsAny<ArgumentException>(() => new ProjectileMotionModel(new(height, speed, angle, gravity)));
    }
}

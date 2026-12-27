using PhyLab.Core.Abstractions;
using PhyLab.Core.Models;
using PhyLab.Core.Physics;
using Xunit;

namespace PhyLab.Tests.Physics;

public class FreeFallModelTests
{
    private readonly FreeFallModel _model = new(new FreeFallParameters(19.62, 9.81));

    [Fact]
    public void Step_AfterOneSecond_MatchesAnalyticalSolution()
    {
        _model.Step(1);

        Assert.Equal(14.715, _model.CurrentState.Height, 10);
        Assert.Equal(-9.81, _model.CurrentState.Velocity, 10);
        Assert.False(_model.IsCompleted);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(0.7)]
    public void Step_StopsAtImpact_RegardlessOfStepSize(double step)
    {
        IPhysicsModel model = _model;
        for (int i = 0; i < 3; i++)
            model.Step(step);

        Assert.True(model.IsCompleted);
        Assert.Equal(new FreeFallState(2, 0, -19.62), model.CurrentState);
    }

    [Fact]
    public void Step_AfterTwoThousandMilliseconds_CompletesWithoutExtraFrame()
    {
        for (int i = 0; i < 2000; i++)
            _model.Step(0.001);

        Assert.True(_model.IsCompleted);
        Assert.Equal(2, _model.CurrentState.Time);
    }

    [Fact]
    public void Reset_AfterImpact_RestoresInitialConditions()
    {
        _model.Step(3);
        _model.Reset();

        Assert.Equal(new FreeFallState(0, 19.62, 0), _model.CurrentState);
        Assert.False(_model.IsCompleted);
        _model.Step(0.5);
        Assert.Equal(0.5, _model.CurrentState.Time);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void InvalidInput_IsRejectedWithoutChangingState(double value)
    {
        Assert.Throws<ArgumentOutOfRangeException>("height", () => new FreeFallParameters(value, 9.81));
        Assert.Throws<ArgumentOutOfRangeException>("gravity", () => new FreeFallParameters(10, value));
        Assert.Throws<ArgumentOutOfRangeException>("deltaTime", () => _model.Step(value));
        Assert.Equal(new FreeFallState(0, 19.62, 0), _model.CurrentState);
    }
}

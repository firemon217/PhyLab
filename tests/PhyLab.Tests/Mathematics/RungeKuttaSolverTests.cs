using PhyLab.Core.Mathematics;
using Xunit;

namespace PhyLab.Tests.Mathematics;

public class RungeKuttaSolverTests
{
    [Fact]
    public void ConstantAcceleration_MatchesExactSolution()
    {
        var result = RungeKuttaSolver.Step(10, 2, 1, _ => -10);
        Assert.Equal(7, result.Position);
        Assert.Equal(-8, result.Velocity);
    }

    [Fact]
    public void HarmonicOscillator_HalvingStepReducesErrorByAboutSixteen()
    {
        static double Error(int steps)
        {
            double x = 1, v = 0;
            for (int i = 0; i < steps; i++)
                (x, v) = RungeKuttaSolver.Step(x, v, 1.0 / steps, y => -y);
            return Math.Abs(x - Math.Cos(1));
        }

        Assert.InRange(Error(20) / Error(40), 15, 17);
    }
}

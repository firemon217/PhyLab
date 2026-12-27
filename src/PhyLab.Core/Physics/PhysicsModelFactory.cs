using PhyLab.Core.Abstractions;
using PhyLab.Core.Models;

namespace PhyLab.Core.Physics;

public static class PhysicsModelFactory
{
    public static IPhysicsModel Create(IExperimentParameters parameters) => parameters switch
    {
        FreeFallParameters fall => new FreeFallModel(fall),
        ProjectileParameters projectile => new ProjectileMotionModel(projectile),
        PendulumParameters pendulum => new PendulumModel(pendulum),
        null => throw new ArgumentNullException(nameof(parameters)),
        _ => throw new NotSupportedException($"Неизвестный тип параметров: {parameters.GetType().Name}")
    };
}

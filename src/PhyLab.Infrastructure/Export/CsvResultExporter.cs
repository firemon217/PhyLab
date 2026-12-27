using System.Text;
using PhyLab.Core.Abstractions;
using PhyLab.Core.Models;

namespace PhyLab.Infrastructure.Export;

public sealed class CsvResultExporter : IResultExporter
{
    public void Export(string path, IReadOnlyList<SimulationState> samples)
    {
        ArgumentNullException.ThrowIfNull(samples);
        if (samples.Count == 0)
            throw new ArgumentException("Нет измерений для экспорта.", nameof(samples));

        string header = samples[0] switch
        {
            FreeFallState => "Time_s;Height_m;VelocityY_m_s",
            ProjectileState => "Time_s;X_m;Y_m;Vx_m_s;Vy_m_s",
            PendulumState => "Time_s;Angle_rad;AngularVelocity_rad_s",
            _ => throw new NotSupportedException("Неизвестный тип измерений.")
        };

        AtomicFile.Write(path, stream =>
        {
            using var writer = new StreamWriter(stream, Encoding.UTF8, leaveOpen: true);
            writer.WriteLine(header);
            double previousTime = -1;
            foreach (var sample in samples)
            {
                if (sample?.GetType() != samples[0].GetType())
                    throw new InvalidDataException("Все измерения должны относиться к одной модели.");
                if (!double.IsFinite(sample.Time) || sample.Time < 0 || sample.Time <= previousTime)
                    throw new InvalidDataException("Время измерений должно строго возрастать.");

                FormattableString row = sample switch
                {
                    FreeFallState s => $"{s.Time:R};{s.Height:R};{s.Velocity:R}",
                    ProjectileState s => $"{s.Time:R};{s.X:R};{s.Y:R};{s.VelocityX:R};{s.VelocityY:R}",
                    PendulumState s => $"{s.Time:R};{s.Angle:R};{s.AngularVelocity:R}",
                    _ => throw new NotSupportedException()
                };
                writer.WriteLine(FormattableString.Invariant(row));
                previousTime = sample.Time;
            }
        });
    }
}

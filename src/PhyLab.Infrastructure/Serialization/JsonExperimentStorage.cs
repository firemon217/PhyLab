using System.Text.Json;
using System.Text.Json.Serialization;
using PhyLab.Core.Abstractions;
using PhyLab.Core.Models;

namespace PhyLab.Infrastructure.Serialization;

public sealed class JsonExperimentStorage : IExperimentStorage
{
    private const int CurrentVersion = 1;
    private sealed record ExperimentFile(int Version, string ModelType, JsonElement Parameters);

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false
    };

    public void Save(string path, IExperimentParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        string type = parameters switch
        {
            FreeFallParameters => "FreeFall",
            ProjectileParameters => "ProjectileMotion",
            PendulumParameters => "Pendulum",
            _ => throw new NotSupportedException("Неизвестный тип эксперимента.")
        };
        var data = JsonSerializer.SerializeToElement(parameters, parameters.GetType(), Options);
        var file = new ExperimentFile(CurrentVersion, type, data);
        AtomicFile.Write(path, stream => JsonSerializer.Serialize(stream, file, Options));
    }

    public IExperimentParameters Load(string path)
    {
        using var stream = File.OpenRead(path);
        try
        {
            var file = JsonSerializer.Deserialize<ExperimentFile>(stream, Options)
                ?? throw new InvalidDataException("Файл не содержит эксперимента.");
            if (file.Version != CurrentVersion)
                throw new InvalidDataException($"Версия формата {file.Version} не поддерживается.");
            if (file.Parameters.ValueKind != JsonValueKind.Object)
                throw new InvalidDataException("Отсутствует объект с параметрами эксперимента.");

            return file.ModelType switch
            {
                "FreeFall" => file.Parameters.Deserialize<FreeFallParameters>(Options)!,
                "ProjectileMotion" => file.Parameters.Deserialize<ProjectileParameters>(Options)!,
                "Pendulum" => file.Parameters.Deserialize<PendulumParameters>(Options)!,
                _ => throw new InvalidDataException("Неизвестная физическая модель.")
            };
        }
        catch (JsonException error)
        {
            throw new InvalidDataException($"Некорректная структура JSON. Проверьте поле {error.Path}.", error);
        }
        catch (ArgumentException error)
        {
            throw new InvalidDataException($"Недопустимый параметр эксперимента: {error.ParamName}.", error);
        }
    }
}

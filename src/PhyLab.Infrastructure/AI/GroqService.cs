using System.Net.Http.Json;
using System.Text.Json;
using PhyLab.Core.Abstractions;
using PhyLab.Core.Models;

namespace PhyLab.Infrastructure.AI;

public sealed class GroqService(HttpClient client, Func<string?> getKey)
{
    public async Task<double[]> PredictAsync(IExperimentParameters settings, CancellationToken token)
    {
        var metrics = ExperimentAnalysis.Metrics(settings);
        var properties = metrics.ToDictionary(name => name, _ => new { type = "number" });
        var result = await Request(settings, "Рассчитай прогноз по указанным в схеме величинам. " +
            "Свободное падение и маятник начинаются из покоя. Без сопротивления, нулевая высота означает землю. " +
            "Маятник нелинейный. Все значения неотрицательные.", properties, token);
        var values = metrics.Select(name => result.GetProperty(name).GetDouble()).ToArray();
        if (values.Any(x => !double.IsFinite(x) || x < 0) || values[0] == 0)
            throw new JsonException();
        return values;
    }

    public async Task<string> ExplainAsync(IExperimentParameters settings, Comparison[] rows, CancellationToken token)
    {
        var result = await Request(settings, "Объясни по-русски в 3 предложениях физический смысл и расхождения. " +
            "Actual — расчёт симулятора, максимумы взяты из дискретных измерений. Percent null означает, " +
            "что использовано абсолютное отклонение. Не придумывай причины. Данные: " + JsonSerializer.Serialize(rows),
            new Dictionary<string, object> { ["conclusion"] = new { type = "string" } }, token);
        var message = result.GetProperty("conclusion").GetString();
        return string.IsNullOrWhiteSpace(message) ? throw new JsonException() : message;
    }

    private async Task<JsonElement> Request<T>(IExperimentParameters settings, string instruction,
        Dictionary<string, T> properties, CancellationToken token)
    {
        string? key = getKey()?.Trim();
        if (string.IsNullOrEmpty(key))
            throw new InvalidOperationException("Задайте GROQ_API_KEY в переменных среды и перезапустите приложение или Visual Studio.");
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.groq.com/openai/v1/chat/completions");
        request.Headers.Authorization = new("Bearer", key);
        request.Content = JsonContent.Create(new
        {
            model = "openai/gpt-oss-20b",
            messages = new[] { new { role = "user", content = instruction + " Модель и параметры в СИ, углы в градусах: "
                + settings.GetType().Name + " " + JsonSerializer.Serialize(settings, settings.GetType()) } },
            response_format = new
            {
                type = "json_schema",
                json_schema = new
                {
                    name = "experiment", strict = true,
                    schema = new { type = "object", properties, required = properties.Keys, additionalProperties = false }
                }
            }
        });
        using var response = await client.SendAsync(request, token);
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
        var content = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content");
        return JsonSerializer.Deserialize<JsonElement>(content.GetString() ?? "");
    }
}

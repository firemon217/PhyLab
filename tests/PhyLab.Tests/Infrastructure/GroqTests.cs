using System.Text.Json;
using PhyLab.Core.Models;
using PhyLab.Core.Physics;
using PhyLab.Core.Simulation;
using PhyLab.Infrastructure.AI;
using Xunit;

namespace PhyLab.Tests.Infrastructure;

public class GroqTests
{
    private static readonly FreeFallParameters Fall = new(19.62, 9.81);

    private sealed class Stub(string content) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Assert.Equal("api.groq.com", request.RequestUri!.Host);
            Assert.Equal("Bearer test-key", request.Headers.Authorization!.ToString());
            using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
            Assert.True(json.RootElement.GetProperty("response_format").GetProperty("json_schema").GetProperty("strict").GetBoolean());
            return new HttpResponseMessage
            {
                Content = new StringContent(JsonSerializer.Serialize(new { choices = new[] { new { message = new { content } } } }))
            };
        }
    }

    [Theory]
    [InlineData(2)]
    [InlineData(-2)]
    public async Task Prediction_ValidatesTime(double time)
    {
        var metrics = ExperimentAnalysis.Metrics(Fall);
        var data = new Dictionary<string, double> { [metrics[1]] = 19.62, [metrics[0]] = time };
        using var client = new HttpClient(new Stub(JsonSerializer.Serialize(data)));
        var service = new GroqService(client, () => "test-key");
        var task = service.PredictAsync(Fall, default);
        if (time < 0) await Assert.ThrowsAsync<JsonException>(() => task);
        else Assert.Equal(new[] { 2.0, 19.62 }, await task);
    }

    [Fact]
    public async Task Conclusion_UsesStructuredResponse()
    {
        using var client = new HttpClient(new Stub("""{"conclusion":"Совпадение"}"""));
        var service = new GroqService(client, () => "test-key");
        Assert.Equal("Совпадение", await service.ExplainAsync(Fall, [new("Время", 2, 2)], default));
    }

    [Fact]
    public async Task MissingKey_StopsBeforeSending()
    {
        using var client = new HttpClient(new Stub(""));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new GroqService(client, () => null).PredictAsync(Fall, default));
    }

    [Fact]
    public void VerticalThrow_UsesAbsoluteDifference()
    {
        var engine = new SimulationEngine(new ProjectileMotionModel(new(0, 20, 90, 9.81)));
        engine.Start();
        engine.Advance(TimeSpan.FromSeconds(5));
        var values = ExperimentAnalysis.Measure(engine)!;
        Assert.InRange(values[2], 20.38, 20.39);
        var row = new Comparison("Дальность", 0.1, values[1]);
        Assert.Null(row.Percent);
        Assert.Equal(0.1, row.Difference);
    }

    [Fact]
    public void Pendulum_WaitsForTwoCrossings()
    {
        var engine = new SimulationEngine(new PendulumModel(new(1, 5, 9.81)));
        engine.Start();
        engine.Advance(TimeSpan.FromSeconds(1));
        engine.Pause();
        Assert.Null(ExperimentAnalysis.Measure(engine));
        engine.Resume();
        engine.Advance(TimeSpan.FromSeconds(1));
        engine.Pause();
        var values = ExperimentAnalysis.Measure(engine)!;
        Assert.InRange(values[0], 2.0069, 2.0072);
        Assert.InRange(values[1], 0.272, 0.274);
    }
}

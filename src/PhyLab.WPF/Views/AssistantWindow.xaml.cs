using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using PhyLab.Core.Models;
using PhyLab.Core.Simulation;
using PhyLab.Infrastructure.AI;
using PhyLab.WPF.ViewModels;

namespace PhyLab.WPF.Views;

public partial class MainWindow
{
    private AssistantSession? _assistant;

    private void ShowAssistant(object sender, RoutedEventArgs e)
    {
        if (!_vm.SaveCommand.CanExecute(null))
        {
            MessageBox.Show(this, "Проверьте параметры эксперимента.", "PhyLab");
            return;
        }
        if (_assistant?.Engine != _vm.Engine) _assistant = new(_vm.Engine);
        new AssistantWindow(_vm, _assistant) { Owner = this }.ShowDialog();
    }
}

internal sealed class AssistantSession(SimulationEngine engine)
{
    public SimulationEngine Engine { get; } = engine;
    public double[]? Forecast { get; set; }
    public string? Summary { get; set; }
}

public partial class AssistantWindow : Window
{
    private static readonly GroqService Service = new(
        new HttpClient { Timeout = TimeSpan.FromSeconds(45) },
        () => Environment.GetEnvironmentVariable("GROQ_API_KEY"));
    private readonly CancellationTokenSource _stop = new();
    private readonly MainViewModel _vm;
    private readonly AssistantSession _session;
    private Comparison[]? _rows;

    internal AssistantWindow(MainViewModel vm, AssistantSession session)
    {
        InitializeComponent();
        _vm = vm;
        _session = session;
        Heading.Text = vm.ModelNames[vm.SelectedIndex];
        Closed += (_, _) => { _stop.Cancel(); _stop.Dispose(); };
        Display();
    }

    private void Display()
    {
        var settings = _vm.Settings;
        bool idle = _vm.CanEdit;
        Send.Content = idle ? "Получить прогноз" : "Получить заключение";
        Send.IsEnabled = false;
        Results.Text = string.Join("    ", _vm.Parameters.Select(p => $"{p.Key}  {p.Value}"));
        if (settings is PendulumParameters p && (p.InitialAngleDegrees == 0 || Math.Sqrt(p.Gravity / p.Length) > 30))
        {
            Hint.Text = "Для сравнения нужен ненулевой угол и достаточно точек на период. Увеличьте длину или уменьшите g.";
            return;
        }
        if (_session.Forecast is not { } forecast)
        {
            Send.IsEnabled = idle;
            Hint.Text = idle ? "Сначала получите прогноз, затем запустите эксперимент."
                : "Прогноз нужно получить до запуска. Сбросьте опыт и откройте ассистента снова.";
            return;
        }

        var names = ExperimentAnalysis.Metrics(settings);
        var actual = ExperimentAnalysis.Measure(_vm.Engine);
        if (actual == null)
        {
            Results.Text += "\n\nПрогноз Groq\n" + string.Join("\n", names.Select((n,i) => $"{n}    {forecast[i]:G6}"));
            Hint.Text = settings is PendulumParameters
                ? "Запустите маятник, дождитесь двух пересечений вертикали, поставьте на паузу и снова откройте «ИИ · Groq»."
                : "После приземления снова откройте «ИИ · Groq» для сравнения.";
            return;
        }

        _rows = names.Select((n,i) => new Comparison(n, forecast[i], actual[i])).ToArray();
        foreach (var row in _rows)
        {
            string deviation = row.Percent is double percent ? $"{percent:G4} %" : $"{row.Difference:G5} (абс.)";
            Results.Text += $"\n\n{row.Metric}\nПрогноз {row.Prediction:G6}    Модель {row.Actual:G6}    Отклонение {deviation}";
        }
        Conclusion.Text = _session.Summary;
        Hint.Text = "Максимумы оценены по измерениям с шагом 0,01 с.";
        Send.IsEnabled = _session.Summary == null;
    }

    private async void Request(object sender, RoutedEventArgs e)
    {
        var token = _stop.Token;
        Send.IsEnabled = false;
        CloseButton.Content = "Отменить";
        Hint.Text = "Ожидаем ответ Groq…";
        try
        {
            if (_rows == null)
            {
                var prediction = await Service.PredictAsync(_vm.Settings, token);
                token.ThrowIfCancellationRequested();
                _session.Forecast = prediction;
            }
            else
            {
                var summary = await Service.ExplainAsync(_vm.Settings, _rows, token);
                token.ThrowIfCancellationRequested();
                _session.Summary = summary;
            }
            Display();
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException
            or InvalidOperationException or KeyNotFoundException or IndexOutOfRangeException or FormatException)
        {
            if (token.IsCancellationRequested) return;
            Hint.Text = ex switch
            {
                HttpRequestException { StatusCode: HttpStatusCode.Unauthorized } => "Проверьте ключ GROQ_API_KEY.",
                HttpRequestException { StatusCode: HttpStatusCode.TooManyRequests } => "Достигнут лимит Groq. Повторите позже.",
                HttpRequestException error => $"Groq недоступен. Проверьте сеть и доступ к модели. {error.StatusCode}",
                OperationCanceledException => "Groq не ответил за 45 секунд.",
                InvalidOperationException err when err.Message.StartsWith("Задайте") => err.Message,
                _ => "Не удалось прочитать ответ Groq. Повторите запрос."
            };
            Send.IsEnabled = true;
        }
        finally { CloseButton.Content = "Закрыть"; }
    }
}

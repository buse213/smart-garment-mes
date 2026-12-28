namespace Mes.Api.Alerts;

/// <summary>Sends phone notifications through ntfy (https://ntfy.sh).</summary>
public class AlertClient(HttpClient http, IConfiguration configuration)
{
    public async Task SendAsync(string title, string message, CancellationToken cancellationToken)
    {
        var topic = Uri.EscapeDataString(configuration["Alerts:Topic"]!);

        using var request = new HttpRequestMessage(HttpMethod.Post, topic)
        {
            Content = new StringContent(message)
        };
        request.Headers.Add("Title", title);
        request.Headers.Add("Priority", "high");
        request.Headers.Add("Tags", "warning");

        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
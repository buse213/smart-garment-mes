using System.Text.Json;

namespace Mes.Api.Erp;

public record ErpOrder(string Number, string Sku, string ProductName, int Quantity, DateTime DueDate);

public class ErpClient(HttpClient http)
{
    // The ERP uses snake_case names, such as product_name.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    private record OrderList(List<ErpOrder> Data);

    public async Task<List<ErpOrder>> GetOpenOrdersAsync(CancellationToken cancellationToken)
    {
        var result = await http.GetFromJsonAsync<OrderList>("production-orders", Json, cancellationToken);

        return result?.Data ?? [];
    }

    public async Task ReportCompletedAsync(string number, int quantity, CancellationToken cancellationToken)
    {
        var response = await http.PostAsJsonAsync(
            $"production-orders/{Uri.EscapeDataString(number)}/complete", new { quantity }, Json, cancellationToken);

        response.EnsureSuccessStatusCode();
    }
}
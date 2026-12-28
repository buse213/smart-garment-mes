using System.Net.Http.Json;

// Must match Production:SecondsPerStandardMinute (0.02) in appsettings.Development.json.
const int MsPerStandardMinute = 20;
const int BundleSize = 20;

string[] products = ["Navy Suit Jacket", "Wool Coat", "White Shirt", "Grey Trousers"];
string[] defectTypes = ["Stitching", "Fabric", "Measurement", "Stain"];
string[] downtimeReasons = ["ThreadBreak", "NeedleBreak", "MachineFault", "MaterialShortage"];

using var http = new HttpClient { BaseAddress = new Uri("http://localhost:5035/api/") };

try
{
    // Close a stop left open by an interrupted run. The API returns 409 if there is none.
    await http.PostAsync("stations/Sewing/downtime/end", null);

    // Orders from the ERP come first. Without one, make up an order.
    var order = await FindErpOrderAsync() ?? await CreateOrderAsync();
    await EnsureBundlesAsync(order);
    Console.WriteLine($"{order.OrderNo} started: {order.Quantity} x {order.ProductName}");

    await Task.WhenAll(order.Operations.Select(operation => RunStationAsync(order.Id, operation)));

    Console.WriteLine($"{order.OrderNo} completed.");
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"API error: {ex.Message}");
    Console.WriteLine("Is Mes.Api running on http://localhost:5035?");
}

async Task<WorkOrder> CreateOrderAsync()
{
    var response = await http.PostAsJsonAsync("work-orders", new
    {
        orderNo = $"SIM-{DateTime.Now:yyMMdd-HHmmss}",
        productName = products[Random.Shared.Next(products.Length)],
        quantity = Random.Shared.Next(4, 9) * BundleSize,
        dueDate = DateTime.Today.AddDays(14)
    });
    response.EnsureSuccessStatusCode();

    return (await response.Content.ReadFromJsonAsync<WorkOrder>())!;
}

async Task<WorkOrder?> FindErpOrderAsync()
{
    var orders = (await http.GetFromJsonAsync<List<WorkOrder>>("work-orders"))!;

    // An interrupted order is still in progress, so it is picked up again.
    return orders.FirstOrDefault(x => x.FromErp && (x.Status is "Planned" or "InProgress"));
}

async Task EnsureBundlesAsync(WorkOrder order)
{
    var bundles = (await http.GetFromJsonAsync<List<Bundle>>($"work-orders/{order.Id}/bundles"))!;

    if (bundles.Count > 0)
    {
        return;
    }

    var response = await http.PostAsJsonAsync(
        $"work-orders/{order.Id}/bundles", new { bundleSize = BundleSize });
    response.EnsureSuccessStatusCode();
}

async Task RunStationAsync(int orderId, Operation station)
{
    while (true)
    {
        var bundles = (await http.GetFromJsonAsync<List<Bundle>>($"work-orders/{orderId}/bundles"))!;

        if (bundles.All(x => x.LastCompletedSequence >= station.Sequence))
        {
            return;
        }

        var bundle = bundles.FirstOrDefault(x => x.NextOperation == station.Type);

        if (bundle is null)
        {
            await Task.Delay(500);
            continue;
        }

        if (station.Type == "Sewing" && Random.Shared.NextDouble() < 0.4)
        {
            await StopStationAsync(station.Type);
        }

        var variation = 0.9 + Random.Shared.NextDouble() * 0.4;
        var duration = (double)station.StandardMinutes * bundle.Quantity * MsPerStandardMinute * variation;
        await Task.Delay((int)duration);

        if (station.Type == "QualityControl")
        {
            await ReportDefectsAsync(bundle);
        }

        var response = await http.PostAsJsonAsync(
            $"bundles/{bundle.Code}/scan", new { operation = station.Type });
        response.EnsureSuccessStatusCode();

        Console.WriteLine($"{DateTime.Now:HH:mm:ss}  {station.Type,-15} {bundle.Code}");
    }
}

async Task StopStationAsync(string station)
{
    var reason = downtimeReasons[Random.Shared.Next(downtimeReasons.Length)];

    var start = await http.PostAsJsonAsync($"stations/{station}/downtime/start", new { reason });
    start.EnsureSuccessStatusCode();
    Console.WriteLine($"{DateTime.Now:HH:mm:ss}  {station} stopped: {reason}");

    await Task.Delay(Random.Shared.Next(2000, 6000));

    var end = await http.PostAsync($"stations/{station}/downtime/end", null);
    end.EnsureSuccessStatusCode();
    Console.WriteLine($"{DateTime.Now:HH:mm:ss}  {station} running again");
}

async Task ReportDefectsAsync(Bundle bundle)
{
    // About half of the bundles are clean.
    if (Random.Shared.NextDouble() < 0.5)
    {
        return;
    }

    var type = defectTypes[Random.Shared.Next(defectTypes.Length)];
    var quantity = Random.Shared.Next(1, 4);

    var response = await http.PostAsJsonAsync($"bundles/{bundle.Code}/defects", new { type, quantity });
    response.EnsureSuccessStatusCode();

    Console.WriteLine($"{DateTime.Now:HH:mm:ss}  Defect          {bundle.Code}  {quantity} x {type}");
}

record WorkOrder(
    int Id, string OrderNo, string ProductName, int Quantity,
    string Status, bool FromErp, List<Operation> Operations);
record Operation(int Sequence, string Type, decimal StandardMinutes);
record Bundle(string Code, int Quantity, int LastCompletedSequence, string? NextOperation);
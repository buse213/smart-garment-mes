namespace Mes.Api.Contracts;

public record StationResponse(
    string Name, int Completed, int Waiting, bool IsBottleneck);

public record RecentScanResponse(
    DateTime ScannedAt, string Station, string BundleCode, int Quantity);

public record DashboardResponse(
    string OrderNo, string ProductName, string Status, int Quantity, int Finished,
    List<StationResponse> Stations, List<RecentScanResponse> RecentScans);
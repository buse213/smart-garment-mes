namespace Mes.Api.Contracts;

public record StationResponse(
    string Name, int Completed, int Waiting, bool IsBottleneck);

public record RecentScanResponse(
    DateTime ScannedAt, string Station, string BundleCode, int Quantity);

public record DefectCountResponse(string Type, int Quantity);

public record QualityResponse(
    int Checked, int Defective, List<DefectCountResponse> Defects);

public record DashboardResponse(
    string OrderNo, string ProductName, string Status, int Quantity, int Finished,
    List<StationResponse> Stations, QualityResponse Quality,
    List<RecentScanResponse> RecentScans);
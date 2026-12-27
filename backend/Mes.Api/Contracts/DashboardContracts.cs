namespace Mes.Api.Contracts;

public record StationResponse(
    string Name, int Completed, int Waiting, bool IsBottleneck, bool IsStopped);

public record RecentScanResponse(
    DateTime ScannedAt, string Station, string BundleCode, int Quantity);

public record DefectCountResponse(string Type, int Quantity);

public record QualityResponse(
    int Checked, int Defective, List<DefectCountResponse> Defects);

public record DowntimeCountResponse(string Reason, int Stops, double Seconds);

public record OeeResponse(
    string Station, double Value, double Availability, double Performance, double Quality,
    List<DowntimeCountResponse> Downtimes);

public record DashboardResponse(
    string OrderNo, string ProductName, string Status, int Quantity, int Finished,
    List<StationResponse> Stations, QualityResponse Quality, OeeResponse? Oee,
    List<RecentScanResponse> RecentScans);
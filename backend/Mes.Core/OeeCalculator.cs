namespace Mes.Core;

public record OeeResult(double Availability, double Performance, double Quality)
{
    public double Value => Availability * Performance * Quality;
}

public static class OeeCalculator
{
    public static OeeResult Calculate(
        TimeSpan planned, TimeSpan downtime, TimeSpan standardTime, int checkedPieces, int defectivePieces)
    {
        var running = planned - downtime;

        var availability = Ratio(running.TotalSeconds, planned.TotalSeconds);
        var performance = Ratio(standardTime.TotalSeconds, running.TotalSeconds);
        var quality = Ratio(checkedPieces - defectivePieces, checkedPieces);

        return new OeeResult(availability, performance, quality);
    }

    private static double Ratio(double part, double whole) =>
        whole <= 0 ? 0 : Math.Clamp(part / whole, 0, 1);
}
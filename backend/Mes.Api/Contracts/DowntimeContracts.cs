using System.ComponentModel.DataAnnotations;

namespace Mes.Api.Contracts;

public record StartDowntimeRequest([Required] string Reason);

public record DowntimeResponse(
    string Station, string Reason, bool IsOpen, double DurationSeconds);
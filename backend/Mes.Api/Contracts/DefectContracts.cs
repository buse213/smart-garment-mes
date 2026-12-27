using System.ComponentModel.DataAnnotations;

namespace Mes.Api.Contracts;

public record CreateDefectRequest(
    [Required] string Type, [Range(1, 1000)] int Quantity);

public record DefectResponse(
    string BundleCode, string Type, int Quantity, int TotalDefective);
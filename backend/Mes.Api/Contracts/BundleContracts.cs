using System.ComponentModel.DataAnnotations;

namespace Mes.Api.Contracts;

public record CreateBundlesRequest([Range(1, 1000)] int BundleSize);

public record ScanRequest([Required] string Operation);

public record BundleResponse(
    string Code, int Quantity, int LastCompletedSequence, string? NextOperation);
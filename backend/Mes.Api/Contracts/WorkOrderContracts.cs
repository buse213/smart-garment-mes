using System.ComponentModel.DataAnnotations;

namespace Mes.Api.Contracts;

public record CreateWorkOrderRequest(
    [Required, MaxLength(30)] string OrderNo,
    [Required, MaxLength(150)] string ProductName,
    [Range(1, 100000)] int Quantity,
    DateTime DueDate);

public record OperationResponse(
    int Sequence, string Type, decimal StandardMinutes, int CompletedQuantity);

public record WorkOrderResponse(
    int Id, string OrderNo, string ProductName, int Quantity,
    string Status, DateTime DueDate, bool FromErp, List<OperationResponse> Operations);
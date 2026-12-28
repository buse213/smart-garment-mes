using Mes.Core.Entities;

namespace Mes.Core;

public static class StandardRoute
{
    public static List<WorkOrderOperation> CreateOperations() =>
    [
        new() { Sequence = 1, Type = OperationType.Cutting, StandardMinutes = 4 },
        new() { Sequence = 2, Type = OperationType.Sewing, StandardMinutes = 25 },
        new() { Sequence = 3, Type = OperationType.Ironing, StandardMinutes = 5 },
        new() { Sequence = 4, Type = OperationType.QualityControl, StandardMinutes = 3 },
        new() { Sequence = 5, Type = OperationType.Packing, StandardMinutes = 2 }
    ];
}
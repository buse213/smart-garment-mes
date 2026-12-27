namespace Mes.Core.Entities;

public enum WorkOrderStatus
{
    Planned,
    InProgress,
    Completed,
    Cancelled
}

public enum OperationType
{
    Cutting,
    Sewing,
    Ironing,
    QualityControl,
    Packing
}

public enum DefectType
{
    Stitching,
    Fabric,
    Measurement,
    Stain
}

public enum DowntimeReason
{
    ThreadBreak,
    NeedleBreak,
    MachineFault,
    MaterialShortage
}
using TrainTelemetry.Api.Domain.Enums;

namespace TrainTelemetry.Api.Domain.Entities;

public class AdvisoryAlert
{
    public Guid Id { get; set; }
    public Guid TelemetryRecordId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public AlertSeverity Severity { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public TelemetryRecord? TelemetryRecord { get; set; }
}

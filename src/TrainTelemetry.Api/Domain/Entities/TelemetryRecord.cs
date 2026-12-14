using TrainTelemetry.Api.Domain.Enums;

namespace TrainTelemetry.Api.Domain.Entities;

public class TelemetryRecord
{
    public Guid Id { get; set; }
    public string TrainId { get; set; } = string.Empty;
    public string RouteSegment { get; set; } = string.Empty;
    public double SpeedKmh { get; set; }
    public double TargetSpeedKmh { get; set; }
    public double SpeedLimitKmh { get; set; }
    public double GradientPercent { get; set; }
    public DoorStatus DoorStatus { get; set; }
    public BrakeStatus BrakeStatus { get; set; }
    public SignalAspect SignalAspect { get; set; }
    public AdvisoryAction RecommendedAction { get; set; }
    public DateTime RecordedAtUtc { get; set; }

    public ICollection<AdvisoryAlert> Alerts { get; set; } = new List<AdvisoryAlert>();
}

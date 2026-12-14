using System.ComponentModel.DataAnnotations;
using TrainTelemetry.Api.Domain.Enums;

namespace TrainTelemetry.Api.Dtos;

public record IngestTelemetryRequest
{
    [Required]
    [StringLength(50, MinimumLength = 2)]
    public string TrainId { get; init; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string RouteSegment { get; init; } = string.Empty;

    [Range(0, 400)]
    public double SpeedKmh { get; init; }

    [Range(0, 400)]
    public double TargetSpeedKmh { get; init; }

    [Range(1, 400)]
    public double SpeedLimitKmh { get; init; }

    [Range(-10, 10)]
    public double GradientPercent { get; init; }

    public DoorStatus DoorStatus { get; init; }
    public BrakeStatus BrakeStatus { get; init; }
    public SignalAspect SignalAspect { get; init; }

    public DateTime? RecordedAtUtc { get; init; }
}

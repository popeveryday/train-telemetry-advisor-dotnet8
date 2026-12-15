using TrainTelemetry.Api.Domain.Enums;

namespace TrainTelemetry.Api.Dtos;

public record AdvisoryAlertDto(
    Guid Id,
    string Code,
    string Message,
    AlertSeverity Severity,
    DateTime CreatedAtUtc
);

public record TelemetryResponse(
    Guid Id,
    string TrainId,
    string RouteSegment,
    double SpeedKmh,
    double TargetSpeedKmh,
    double SpeedLimitKmh,
    double GradientPercent,
    DoorStatus DoorStatus,
    BrakeStatus BrakeStatus,
    SignalAspect SignalAspect,
    AdvisoryAction RecommendedAction,
    DateTime RecordedAtUtc,
    IReadOnlyList<AdvisoryAlertDto> Alerts
);

public record DebugResponse(
    string Message,
    string Content,
    DateTime Timestamp,
    int TotalAlerts,
    int TotalTrainTelemetry,
    List<string> Tags
);

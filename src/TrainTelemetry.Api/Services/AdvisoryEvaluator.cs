using TrainTelemetry.Api.Domain.Entities;
using TrainTelemetry.Api.Domain.Enums;
using TrainTelemetry.Api.Dtos;

namespace TrainTelemetry.Api.Services;

public class AdvisoryEvaluator : IAdvisoryEvaluator
{
    private const double MovingSpeedThresholdKmh = 0.5;
    private const double SpeedLimitWarningMarginKmh = 5.0;
    private const double TargetToleranceLowerKmh = 3.0;
    private const double TargetToleranceUpperKmh = 5.0;
    private const double DownhillCoastGradientPercent = -1.0;

    public AdvisoryEvaluationResult Evaluate(IngestTelemetryRequest request, DateTime evaluatedAtUtc)
    {
        var alerts = new List<AdvisoryAlert>();
        AdvisoryAction? safetyOverride = null;

        if (request.DoorStatus == DoorStatus.Open && request.SpeedKmh > MovingSpeedThresholdKmh)
        {
            alerts.Add(CreateAlert(
                "DOOR_OPEN_IN_MOTION",
                $"Door is open while train {request.TrainId} is moving at {request.SpeedKmh:F1} km/h.",
                AlertSeverity.Critical,
                evaluatedAtUtc));
            safetyOverride = AdvisoryAction.EmergencyBrake;
        }

        if (request.SignalAspect == SignalAspect.Red && request.SpeedKmh > MovingSpeedThresholdKmh)
        {
            alerts.Add(CreateAlert(
                "RED_SIGNAL_APPROACH",
                $"Red signal aspect detected while train {request.TrainId} is moving at {request.SpeedKmh:F1} km/h.",
                AlertSeverity.Critical,
                evaluatedAtUtc));
            safetyOverride = AdvisoryAction.EmergencyBrake;
        }

        if (request.BrakeStatus == BrakeStatus.Degraded)
        {
            alerts.Add(CreateAlert(
                "BRAKE_SYSTEM_DEGRADED",
                $"Brake system reported degraded status on segment {request.RouteSegment}.",
                AlertSeverity.Critical,
                evaluatedAtUtc));
            if (request.SpeedKmh > MovingSpeedThresholdKmh && safetyOverride is null)
            {
                safetyOverride = AdvisoryAction.Brake;
            }
        }

        if (request.SpeedKmh > request.SpeedLimitKmh)
        {
            alerts.Add(CreateAlert(
                "OVERSPEED_LIMIT",
                $"Speed {request.SpeedKmh:F1} km/h exceeds segment limit of {request.SpeedLimitKmh:F1} km/h.",
                AlertSeverity.Critical,
                evaluatedAtUtc));
            safetyOverride ??= AdvisoryAction.Brake;
        }
        else if (request.SpeedKmh >= request.SpeedLimitKmh - SpeedLimitWarningMarginKmh &&
                 request.SpeedKmh > MovingSpeedThresholdKmh)
        {
            alerts.Add(CreateAlert(
                "APPROACHING_SPEED_LIMIT",
                $"Speed {request.SpeedKmh:F1} km/h is within {SpeedLimitWarningMarginKmh:F0} km/h of limit ({request.SpeedLimitKmh:F1} km/h).",
                AlertSeverity.Warning,
                evaluatedAtUtc));
        }

        var recommendedAction = safetyOverride ?? ComputeDriverAdvisory(request);
        return new AdvisoryEvaluationResult(recommendedAction, alerts);
    }

    private static AdvisoryAction ComputeDriverAdvisory(IngestTelemetryRequest request)
    {
        if (request.SignalAspect == SignalAspect.Red)
        {
            return AdvisoryAction.Brake;
        }

        if (request.SpeedKmh > request.TargetSpeedKmh + TargetToleranceUpperKmh)
        {
            return AdvisoryAction.Brake;
        }

        if (request.SignalAspect is SignalAspect.Yellow or SignalAspect.DoubleYellow &&
            request.SpeedKmh > request.TargetSpeedKmh)
        {
            return AdvisoryAction.Coast;
        }

        if (request.SpeedKmh >= request.TargetSpeedKmh - TargetToleranceLowerKmh)
        {
            return request.GradientPercent <= DownhillCoastGradientPercent
                ? AdvisoryAction.Coast
                : AdvisoryAction.Maintain;
        }

        return request.SignalAspect == SignalAspect.Yellow
            ? AdvisoryAction.Maintain
            : AdvisoryAction.Accelerate;
    }

    private static AdvisoryAlert CreateAlert(
        string code,
        string message,
        AlertSeverity severity,
        DateTime createdAtUtc)
    {
        return new AdvisoryAlert
        {
            Id = Guid.NewGuid(),
            Code = code,
            Message = message,
            Severity = severity,
            CreatedAtUtc = createdAtUtc
        };
    }
}

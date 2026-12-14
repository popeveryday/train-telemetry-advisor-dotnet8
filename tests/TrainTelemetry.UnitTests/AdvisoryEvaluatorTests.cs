using TrainTelemetry.Api.Domain.Enums;
using TrainTelemetry.Api.Dtos;
using TrainTelemetry.Api.Services;

namespace TrainTelemetry.UnitTests;

public class AdvisoryEvaluatorTests
{
    private readonly AdvisoryEvaluator _evaluator = new();
    private static readonly DateTime NowUtc = new(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Evaluate_BelowTargetOnGreenSignal_RecommendsAccelerateWithNoAlerts()
    {
        var request = CreateRequest(speedKmh: 60, targetSpeedKmh: 80, speedLimitKmh: 100);

        var result = _evaluator.Evaluate(request, NowUtc);

        Assert.Equal(AdvisoryAction.Accelerate, result.RecommendedAction);
        Assert.Empty(result.Alerts);
    }

    [Fact]
    public void Evaluate_AtTargetOnFlatTrack_RecommendsMaintain()
    {
        var request = CreateRequest(speedKmh: 79, targetSpeedKmh: 80, speedLimitKmh: 100, gradientPercent: 0.0);

        var result = _evaluator.Evaluate(request, NowUtc);

        Assert.Equal(AdvisoryAction.Maintain, result.RecommendedAction);
        Assert.Empty(result.Alerts);
    }

    [Fact]
    public void Evaluate_AtTargetOnSteepDownhill_RecommendsCoast()
    {
        var request = CreateRequest(speedKmh: 80, targetSpeedKmh: 80, speedLimitKmh: 100, gradientPercent: -1.5);

        var result = _evaluator.Evaluate(request, NowUtc);

        Assert.Equal(AdvisoryAction.Coast, result.RecommendedAction);
        Assert.Empty(result.Alerts);
    }

    [Fact]
    public void Evaluate_ExceedingSpeedLimit_RecommendsBrakeAndRaisesCriticalOverspeedAlert()
    {
        var request = CreateRequest(speedKmh: 108, targetSpeedKmh: 90, speedLimitKmh: 100);

        var result = _evaluator.Evaluate(request, NowUtc);

        Assert.Equal(AdvisoryAction.Brake, result.RecommendedAction);
        var alert = Assert.Single(result.Alerts);
        Assert.Equal("OVERSPEED_LIMIT", alert.Code);
        Assert.Equal(AlertSeverity.Critical, alert.Severity);
    }

    [Fact]
    public void Evaluate_ApproachingSpeedLimit_RaisesWarningAlert()
    {
        var request = CreateRequest(speedKmh: 96, targetSpeedKmh: 96, speedLimitKmh: 100);

        var result = _evaluator.Evaluate(request, NowUtc);

        var alert = Assert.Single(result.Alerts);
        Assert.Equal("APPROACHING_SPEED_LIMIT", alert.Code);
        Assert.Equal(AlertSeverity.Warning, alert.Severity);
    }

    [Fact]
    public void Evaluate_DoorOpenWhileMoving_RecommendsEmergencyBrakeAndRaisesCriticalAlert()
    {
        var request = CreateRequest(
            speedKmh: 25,
            targetSpeedKmh: 40,
            speedLimitKmh: 80,
            doorStatus: DoorStatus.Open);

        var result = _evaluator.Evaluate(request, NowUtc);

        Assert.Equal(AdvisoryAction.EmergencyBrake, result.RecommendedAction);
        Assert.Contains(result.Alerts, a => a.Code == "DOOR_OPEN_IN_MOTION" && a.Severity == AlertSeverity.Critical);
    }

    [Fact]
    public void Evaluate_RedSignalWhileMoving_RecommendsEmergencyBrakeAndRaisesCriticalAlert()
    {
        var request = CreateRequest(
            speedKmh: 45,
            targetSpeedKmh: 0,
            speedLimitKmh: 80,
            signalAspect: SignalAspect.Red);

        var result = _evaluator.Evaluate(request, NowUtc);

        Assert.Equal(AdvisoryAction.EmergencyBrake, result.RecommendedAction);
        Assert.Contains(result.Alerts, a => a.Code == "RED_SIGNAL_APPROACH" && a.Severity == AlertSeverity.Critical);
    }

    [Fact]
    public void Evaluate_DegradedBrakesWhileMoving_RecommendsBrakeAndRaisesCriticalAlert()
    {
        var request = CreateRequest(
            speedKmh: 50,
            targetSpeedKmh: 80,
            speedLimitKmh: 100,
            brakeStatus: BrakeStatus.Degraded);

        var result = _evaluator.Evaluate(request, NowUtc);

        Assert.Equal(AdvisoryAction.Brake, result.RecommendedAction);
        Assert.Contains(result.Alerts, a => a.Code == "BRAKE_SYSTEM_DEGRADED" && a.Severity == AlertSeverity.Critical);
    }

    private static IngestTelemetryRequest CreateRequest(
        double speedKmh,
        double targetSpeedKmh,
        double speedLimitKmh,
        double gradientPercent = 0.0,
        DoorStatus doorStatus = DoorStatus.Closed,
        BrakeStatus brakeStatus = BrakeStatus.Normal,
        SignalAspect signalAspect = SignalAspect.Green)
    {
        return new IngestTelemetryRequest
        {
            TrainId = "TR-101",
            RouteSegment = "CPH-ODENSE-S4",
            SpeedKmh = speedKmh,
            TargetSpeedKmh = targetSpeedKmh,
            SpeedLimitKmh = speedLimitKmh,
            GradientPercent = gradientPercent,
            DoorStatus = doorStatus,
            BrakeStatus = brakeStatus,
            SignalAspect = signalAspect,
            RecordedAtUtc = NowUtc
        };
    }
}

using Microsoft.EntityFrameworkCore;
using TrainTelemetry.Api.Data;
using TrainTelemetry.Api.Domain.Entities;
using TrainTelemetry.Api.Domain.Enums;
using TrainTelemetry.Api.Dtos;
using TrainTelemetry.Api.Exceptions;

namespace TrainTelemetry.Api.Services;

public class TelemetryService : ITelemetryService
{
    private readonly AppDbContext _dbContext;
    private readonly IAdvisoryEvaluator _advisoryEvaluator;
    private readonly ILogger<TelemetryService> _logger;

    public TelemetryService(
        AppDbContext dbContext,
        IAdvisoryEvaluator advisoryEvaluator,
        ILogger<TelemetryService> logger)
    {
        _dbContext = dbContext;
        _advisoryEvaluator = advisoryEvaluator;
        _logger = logger;
    }

    public async Task<TelemetryResponse> IngestAsync(
        IngestTelemetryRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.TargetSpeedKmh > request.SpeedLimitKmh)
        {
            throw new DomainValidationException(
                $"TargetSpeedKmh ({request.TargetSpeedKmh:F1}) cannot exceed SpeedLimitKmh ({request.SpeedLimitKmh:F1}).");
        }

        var recordedAtUtc = request.RecordedAtUtc?.ToUniversalTime() ?? DateTime.UtcNow;
        var evaluation = _advisoryEvaluator.Evaluate(request, recordedAtUtc);

        var record = new TelemetryRecord
        {
            Id = Guid.NewGuid(),
            TrainId = request.TrainId.Trim(),
            RouteSegment = request.RouteSegment.Trim(),
            SpeedKmh = request.SpeedKmh,
            TargetSpeedKmh = request.TargetSpeedKmh,
            SpeedLimitKmh = request.SpeedLimitKmh,
            GradientPercent = request.GradientPercent,
            DoorStatus = request.DoorStatus,
            BrakeStatus = request.BrakeStatus,
            SignalAspect = request.SignalAspect,
            RecommendedAction = evaluation.RecommendedAction,
            RecordedAtUtc = recordedAtUtc,
            Alerts = evaluation.Alerts.ToList()
        };

        _dbContext.TelemetryRecords.Add(record);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Ingested telemetry {RecordId} for train {TrainId} on {RouteSegment}: action={Action}, alerts={AlertCount}",
            record.Id, record.TrainId, record.RouteSegment, record.RecommendedAction, record.Alerts.Count);

        return MapToResponse(record);
    }

    public async Task<IReadOnlyList<TelemetryResponse>> GetByTrainIdAsync(
        string trainId,
        int limit = 20,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(trainId))
        {
            throw new DomainValidationException("TrainId must not be empty.");
        }

        var boundedLimit = Math.Clamp(limit, 1, 100);
        var normalizedTrainId = trainId.Trim();

        var records = await _dbContext.TelemetryRecords
            .AsNoTracking()
            .Include(r => r.Alerts)
            .Where(r => r.TrainId == normalizedTrainId)
            .OrderByDescending(r => r.RecordedAtUtc)
            .Take(boundedLimit)
            .ToListAsync(cancellationToken);

        return records.Select(MapToResponse).ToList();
    }

    public async Task<IReadOnlyList<AdvisoryAlertDto>> GetAlertsAsync(
        AlertSeverity? severity = null,
        int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var boundedLimit = Math.Clamp(limit, 1, 200);

        var query = _dbContext.AdvisoryAlerts.AsNoTracking();

        if (severity.HasValue)
        {
            query = query.Where(a => a.Severity == severity.Value);
        }

        var alerts = await query
            .OrderByDescending(a => a.CreatedAtUtc)
            .Take(boundedLimit)
            .ToListAsync(cancellationToken);

        return alerts
            .Select(a => new AdvisoryAlertDto(a.Id, a.Code, a.Message, a.Severity, a.CreatedAtUtc))
            .ToList();
    }

    public async Task<DebugResponse> GetDebugInfoAsync(CancellationToken cancellationToken = default)
    {
        var totalAlerts = await _dbContext.AdvisoryAlerts.CountAsync(cancellationToken);
        var totalTrainTelemetry = await _dbContext.TelemetryRecords.CountAsync(cancellationToken);

        return new DebugResponse(
            "Debug message",
            "Debug content",
            DateTime.Now,
            totalAlerts,
            totalTrainTelemetry,
            new List<string> { "Debug", "Test" });
    }

    private static TelemetryResponse MapToResponse(TelemetryRecord record)
    {
        var alertDtos = record.Alerts
            .Select(a => new AdvisoryAlertDto(a.Id, a.Code, a.Message, a.Severity, a.CreatedAtUtc))
            .ToList();

        return new TelemetryResponse(
            record.Id,
            record.TrainId,
            record.RouteSegment,
            record.SpeedKmh,
            record.TargetSpeedKmh,
            record.SpeedLimitKmh,
            record.GradientPercent,
            record.DoorStatus,
            record.BrakeStatus,
            record.SignalAspect,
            record.RecommendedAction,
            record.RecordedAtUtc,
            alertDtos);
    }
}

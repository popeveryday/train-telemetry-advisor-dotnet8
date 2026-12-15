using TrainTelemetry.Api.Domain.Enums;
using TrainTelemetry.Api.Dtos;

namespace TrainTelemetry.Api.Services;

public interface ITelemetryService
{
    Task<TelemetryResponse> IngestAsync(IngestTelemetryRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TelemetryResponse>> GetByTrainIdAsync(string trainId, int limit = 20, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdvisoryAlertDto>> GetAlertsAsync(AlertSeverity? severity = null, int limit = 50, CancellationToken cancellationToken = default);
    Task<DebugResponse> GetDebugInfoAsync(CancellationToken cancellationToken = default);
}

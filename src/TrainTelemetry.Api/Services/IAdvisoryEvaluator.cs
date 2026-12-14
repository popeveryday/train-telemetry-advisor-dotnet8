using TrainTelemetry.Api.Domain.Entities;
using TrainTelemetry.Api.Domain.Enums;
using TrainTelemetry.Api.Dtos;

namespace TrainTelemetry.Api.Services;

public record AdvisoryEvaluationResult(
    AdvisoryAction RecommendedAction,
    IReadOnlyList<AdvisoryAlert> Alerts
);

public interface IAdvisoryEvaluator
{
    AdvisoryEvaluationResult Evaluate(IngestTelemetryRequest request, DateTime evaluatedAtUtc);
}

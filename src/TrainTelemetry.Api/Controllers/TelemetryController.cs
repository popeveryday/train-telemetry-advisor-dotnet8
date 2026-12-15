using Microsoft.AspNetCore.Mvc;
using TrainTelemetry.Api.Domain.Enums;
using TrainTelemetry.Api.Dtos;
using TrainTelemetry.Api.Services;

namespace TrainTelemetry.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TelemetryController : ControllerBase
{
    private readonly ITelemetryService _telemetryService;

    public TelemetryController(ITelemetryService telemetryService)
    {
        _telemetryService = telemetryService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(TelemetryResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TelemetryResponse>> Ingest(
        [FromBody] IngestTelemetryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _telemetryService.IngestAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetByTrainId), new { trainId = result.TrainId }, result);
    }

    [HttpGet("trains/{trainId}")]
    [ProducesResponseType(typeof(IReadOnlyList<TelemetryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<TelemetryResponse>>> GetByTrainId(
        string trainId,
        [FromQuery] int limit = 20,
        CancellationToken cancellationToken = default)
    {
        var results = await _telemetryService.GetByTrainIdAsync(trainId, limit, cancellationToken);
        return Ok(results);
    }

    [HttpGet("alerts")]
    [ProducesResponseType(typeof(IReadOnlyList<AdvisoryAlertDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AdvisoryAlertDto>>> GetAlerts(
        [FromQuery] AlertSeverity? severity = null,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var alerts = await _telemetryService.GetAlertsAsync(severity, limit, cancellationToken);
        return Ok(alerts);
    }

    [HttpGet("debug")]
    [ProducesResponseType(typeof(DebugResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Debug(CancellationToken cancellationToken = default)
    {
        var debug = await _telemetryService.GetDebugInfoAsync(cancellationToken);
        return Ok(debug);
    }
}

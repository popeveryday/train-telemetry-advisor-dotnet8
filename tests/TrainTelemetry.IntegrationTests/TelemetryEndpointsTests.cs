using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TrainTelemetry.Api.Domain.Enums;
using TrainTelemetry.Api.Dtos;

namespace TrainTelemetry.IntegrationTests;

public class TelemetryEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public TelemetryEndpointsTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsHealthyStatus()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"status\":\"Healthy\"", body);
        Assert.Contains("\"name\":\"database\"", body);
    }

    [Fact]
    public async Task PostTelemetry_ThenGetByTrainId_PersistsAndReturnsAdvisoryAndAlerts()
    {
        var request = new IngestTelemetryRequest
        {
            TrainId = "DSB-ER-204",
            RouteSegment = "CPH-RINGSTED-01",
            SpeedKmh = 148,
            TargetSpeedKmh = 120,
            SpeedLimitKmh = 140,
            GradientPercent = 0.0,
            DoorStatus = DoorStatus.Closed,
            BrakeStatus = BrakeStatus.Normal,
            SignalAspect = SignalAspect.Green
        };

        var postResponse = await _client.PostAsJsonAsync("/api/telemetry", request, JsonOptions);

        Assert.Equal(HttpStatusCode.Created, postResponse.StatusCode);
        var created = await postResponse.Content.ReadFromJsonAsync<TelemetryResponse>(JsonOptions);
        Assert.NotNull(created);
        Assert.Equal("DSB-ER-204", created.TrainId);
        Assert.Equal(AdvisoryAction.Brake, created.RecommendedAction);
        Assert.Contains(created.Alerts, a => a.Code == "OVERSPEED_LIMIT" && a.Severity == AlertSeverity.Critical);

        var getResponse = await _client.GetAsync("/api/telemetry/trains/DSB-ER-204");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var history = await getResponse.Content.ReadFromJsonAsync<List<TelemetryResponse>>(JsonOptions);
        Assert.NotNull(history);
        Assert.Contains(history, r => r.Id == created.Id);

        var alertsResponse = await _client.GetAsync("/api/telemetry/alerts?severity=Critical");
        Assert.Equal(HttpStatusCode.OK, alertsResponse.StatusCode);
        var alerts = await alertsResponse.Content.ReadFromJsonAsync<List<AdvisoryAlertDto>>(JsonOptions);
        Assert.NotNull(alerts);
        Assert.Contains(alerts, a => a.Code == "OVERSPEED_LIMIT");
    }

    [Fact]
    public async Task PostTelemetry_WhenTargetExceedsLimit_ReturnsBadRequestProblemDetails()
    {
        var invalidRequest = new IngestTelemetryRequest
        {
            TrainId = "DSB-ER-999",
            RouteSegment = "CPH-RINGSTED-01",
            SpeedKmh = 80,
            TargetSpeedKmh = 150,
            SpeedLimitKmh = 120,
            DoorStatus = DoorStatus.Closed,
            BrakeStatus = BrakeStatus.Normal,
            SignalAspect = SignalAspect.Green
        };

        var response = await _client.PostAsJsonAsync("/api/telemetry", invalidRequest, JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Domain validation failed", body);
    }
}

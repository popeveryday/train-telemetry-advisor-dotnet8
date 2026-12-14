using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using TrainTelemetry.Api.Data;
using TrainTelemetry.Api.Domain.Entities;
using TrainTelemetry.Api.Domain.Enums;
using TrainTelemetry.Api.Dtos;
using TrainTelemetry.Api.Exceptions;
using TrainTelemetry.Api.Services;

namespace TrainTelemetry.UnitTests;

public class TelemetryServiceTests
{
    private static AppDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"UnitTestDb_{Guid.NewGuid()}")
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task IngestAsync_ValidRequest_CallsEvaluatorAndPersistsRecord()
    {
        await using var dbContext = CreateInMemoryDbContext();
        var evaluatorMock = new Mock<IAdvisoryEvaluator>();
        var loggerMock = new Mock<ILogger<TelemetryService>>();

        var expectedAlert = new AdvisoryAlert
        {
            Id = Guid.NewGuid(),
            Code = "OVERSPEED_LIMIT",
            Message = "Overspeed detected",
            Severity = AlertSeverity.Critical,
            CreatedAtUtc = DateTime.UtcNow
        };

        evaluatorMock
            .Setup(e => e.Evaluate(It.IsAny<IngestTelemetryRequest>(), It.IsAny<DateTime>()))
            .Returns(new AdvisoryEvaluationResult(AdvisoryAction.Brake, new[] { expectedAlert }));

        var service = new TelemetryService(dbContext, evaluatorMock.Object, loggerMock.Object);

        var request = new IngestTelemetryRequest
        {
            TrainId = "IC3-502",
            RouteSegment = "AARHUS-VEJLE-02",
            SpeedKmh = 125,
            TargetSpeedKmh = 100,
            SpeedLimitKmh = 120,
            GradientPercent = 0.2,
            DoorStatus = DoorStatus.Closed,
            BrakeStatus = BrakeStatus.Normal,
            SignalAspect = SignalAspect.Green
        };

        var response = await service.IngestAsync(request);

        Assert.Equal("IC3-502", response.TrainId);
        Assert.Equal(AdvisoryAction.Brake, response.RecommendedAction);
        Assert.Single(response.Alerts);
        Assert.Equal(1, await dbContext.TelemetryRecords.CountAsync());
        Assert.Equal(1, await dbContext.AdvisoryAlerts.CountAsync());

        evaluatorMock.Verify(
            e => e.Evaluate(It.Is<IngestTelemetryRequest>(r => r.TrainId == "IC3-502"), It.IsAny<DateTime>()),
            Times.Once);
    }

    [Fact]
    public async Task IngestAsync_TargetSpeedExceedsSpeedLimit_ThrowsDomainValidationException()
    {
        await using var dbContext = CreateInMemoryDbContext();
        var evaluatorMock = new Mock<IAdvisoryEvaluator>();
        var loggerMock = new Mock<ILogger<TelemetryService>>();
        var service = new TelemetryService(dbContext, evaluatorMock.Object, loggerMock.Object);

        var invalidRequest = new IngestTelemetryRequest
        {
            TrainId = "IC3-502",
            RouteSegment = "AARHUS-VEJLE-02",
            SpeedKmh = 90,
            TargetSpeedKmh = 130,
            SpeedLimitKmh = 120,
            DoorStatus = DoorStatus.Closed,
            BrakeStatus = BrakeStatus.Normal,
            SignalAspect = SignalAspect.Green
        };

        await Assert.ThrowsAsync<DomainValidationException>(() => service.IngestAsync(invalidRequest));
        evaluatorMock.Verify(
            e => e.Evaluate(It.IsAny<IngestTelemetryRequest>(), It.IsAny<DateTime>()),
            Times.Never);
    }
}

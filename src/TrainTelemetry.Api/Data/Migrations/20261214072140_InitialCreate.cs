using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrainTelemetry.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "telemetry_records",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TrainId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    RouteSegment = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SpeedKmh = table.Column<double>(type: "double precision", nullable: false),
                    TargetSpeedKmh = table.Column<double>(type: "double precision", nullable: false),
                    SpeedLimitKmh = table.Column<double>(type: "double precision", nullable: false),
                    GradientPercent = table.Column<double>(type: "double precision", nullable: false),
                    DoorStatus = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    BrakeStatus = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    SignalAspect = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    RecommendedAction = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    RecordedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telemetry_records", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "advisory_alerts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TelemetryRecordId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Message = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Severity = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_advisory_alerts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_advisory_alerts_telemetry_records_TelemetryRecordId",
                        column: x => x.TelemetryRecordId,
                        principalTable: "telemetry_records",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_advisory_alerts_Severity_CreatedAtUtc",
                table: "advisory_alerts",
                columns: new[] { "Severity", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_advisory_alerts_TelemetryRecordId",
                table: "advisory_alerts",
                column: "TelemetryRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_telemetry_records_TrainId_RecordedAtUtc",
                table: "telemetry_records",
                columns: new[] { "TrainId", "RecordedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "advisory_alerts");

            migrationBuilder.DropTable(
                name: "telemetry_records");
        }
    }
}

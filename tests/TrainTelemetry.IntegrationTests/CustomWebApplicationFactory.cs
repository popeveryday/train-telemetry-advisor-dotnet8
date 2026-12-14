using System.IO.Pipelines;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TrainTelemetry.Api.Data;

namespace TrainTelemetry.IntegrationTests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"IntegrationTestDb_{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();

            services.AddDbContext<AppDbContext>(options =>
            {
                options.UseInMemoryDatabase(_databaseName);
            });

            // When running net8.0 TestHost rolled forward onto .NET 9+ runtime,
            // TestHost 8.0's ResponseBodyPipeWriter does not implement UnflushedBytes.
            if (Environment.Version.Major >= 9)
            {
                services.AddTransient<IStartupFilter, RollForwardPipeWriterStartupFilter>();
            }
        });
    }

    private sealed class RollForwardPipeWriterStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
        {
            return app =>
            {
                app.Use(async (context, nxt) =>
                {
                    var originalFeature = context.Features.Get<IHttpResponseBodyFeature>();
                    if (originalFeature is not null)
                    {
                        var wrappedFeature = new StreamPipeWriterResponseBodyFeature(originalFeature);
                        context.Features.Set<IHttpResponseBodyFeature>(wrappedFeature);
                    }
                    await nxt();
                });
                next(app);
            };
        }
    }

    private sealed class StreamPipeWriterResponseBodyFeature : IHttpResponseBodyFeature
    {
        private readonly IHttpResponseBodyFeature _inner;
        private PipeWriter? _writer;

        public StreamPipeWriterResponseBodyFeature(IHttpResponseBodyFeature inner) => _inner = inner;

        public Stream Stream => _inner.Stream;
        public PipeWriter Writer => _writer ??= PipeWriter.Create(_inner.Stream, new StreamPipeWriterOptions(leaveOpen: true));

        public void DisableBuffering() => _inner.DisableBuffering();

        public async Task CompleteAsync()
        {
            if (_writer is not null)
            {
                await _writer.FlushAsync();
            }
            await _inner.CompleteAsync();
        }

        public Task SendFileAsync(string path, long offset, long? count, CancellationToken cancellationToken = default)
            => _inner.SendFileAsync(path, offset, count, cancellationToken);

        public Task StartAsync(CancellationToken cancellationToken = default)
            => _inner.StartAsync(cancellationToken);
    }
}

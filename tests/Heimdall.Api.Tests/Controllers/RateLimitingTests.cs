using System.Net;
using System.Threading.RateLimiting;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Heimdall.Api.Tests.Controllers;

public class RateLimitingTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public RateLimitingTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Oidc:Authority", "https://test.auth.example.com/");
            builder.UseSetting("Oidc:ClientId", "test-client");
            builder.UseSetting("Oidc:ClientSecret", "test-secret");
            builder.UseSetting("ConnectionStrings:DefaultConnection", "Host=localhost;Database=test;");

            builder.ConfigureTestServices(services =>
            {
                // Override rate limiter with a limit of 1 per window so the second request is throttled
                services.PostConfigureAll<RateLimiterOptions>(opts =>
                {
                    opts.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(_ =>
                        RateLimitPartition.GetFixedWindowLimiter("test-global", _ => new FixedWindowRateLimiterOptions
                        {
                            Window = TimeSpan.FromHours(1),
                            PermitLimit = 1,
                            QueueLimit = 0,
                            AutoReplenishment = false,
                        }));
                    opts.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                    opts.OnRejected = async (ctx, _) =>
                    {
                        ctx.HttpContext.Response.Headers["Retry-After"] = "60";
                        ctx.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                        await Task.CompletedTask;
                    };
                });
            });
        });
    }

    [Fact]
    public async Task ExceedRateLimit_Returns429_WithRetryAfterHeader()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        // First request within limit
        var first = await client.GetAsync("/health/live");
        first.StatusCode.Should().Be(HttpStatusCode.OK);

        // Second request exceeds the limit of 1
        var second = await client.GetAsync("/health/live");
        second.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        second.Headers.Should().ContainKey("Retry-After");
    }
}

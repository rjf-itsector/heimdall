using System.Threading.RateLimiting;
using Heimdall.Api.Authentication;
using Heimdall.Api.Extensions;
using Heimdall.Api.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Heimdall.Application.Commands.Admin;
using Heimdall.Application.Commands.Secrets;
using Heimdall.Application.Commands.ServiceAccounts;
using Heimdall.Application.Commands.Vaults;
using Heimdall.Application.Interfaces;
using Heimdall.Application.Interfaces.Persistence;
using Heimdall.Application.Queries;
using Heimdall.Application.Queries.Admin;
using Heimdall.Application.Queries.ServiceAccounts;
using Heimdall.Application.Services;
using Heimdall.Infrastructure.Persistence;
using Heimdall.Infrastructure.Persistence.Repositories;
using Heimdall.Infrastructure.Services;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Formatting.Compact;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(new CompactJsonFormatter())
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting Heimdall API");

    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((context, services, configuration) =>
        configuration
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext()
            .WriteTo.Console(new CompactJsonFormatter()));

    builder.Services.AddOpenApi();
    builder.Services.AddControllers();

    // --- Health checks ---
    builder.Services.AddHealthChecks()
        .AddDbContextCheck<HeimdallDbContext>(name: "postgres", tags: ["ready"]);

    // --- Rate limiting ---
    builder.Services.AddRateLimiter(options =>
    {
        // Global: 100 requests per minute per IP (sliding window)
        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        {
            var ip = ctx.Connection.RemoteIpAddress?.ToString()
                  ?? ctx.Request.Headers["X-Forwarded-For"].FirstOrDefault()
                  ?? "unknown";
            return RateLimitPartition.GetSlidingWindowLimiter(ip, _ => new SlidingWindowRateLimiterOptions
            {
                Window = TimeSpan.FromMinutes(1),
                SegmentsPerWindow = 6,
                PermitLimit = 100,
                QueueLimit = 0,
            });
        });

        // Named policy for Integration API: 30 requests per minute per API key
        options.AddPolicy<string>("integration", ctx =>
        {
            var key = ctx.Request.Headers.Authorization.FirstOrDefault()
                   ?? ctx.Connection.RemoteIpAddress?.ToString()
                   ?? "unknown";
            return RateLimitPartition.GetSlidingWindowLimiter(key, _ => new SlidingWindowRateLimiterOptions
            {
                Window = TimeSpan.FromMinutes(1),
                SegmentsPerWindow = 6,
                PermitLimit = 30,
                QueueLimit = 0,
            });
        });

        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.OnRejected = async (context, cancellationToken) =>
        {
            context.HttpContext.Response.Headers["Retry-After"] = "60";
            await Task.CompletedTask;
        };
    });

    builder.Services.AddDbContext<HeimdallDbContext>(options =>
        options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

    builder.Services.AddHeimdallAuthentication(builder.Configuration, builder.Environment);
    builder.Services.AddScoped<IClaimsTransformation, OidcClaimsTransformation>();

    // --- Session cookie BFF ---
    builder.Services.Configure<SessionCookieOptions>(builder.Configuration.GetSection(SessionCookieOptions.SectionName));
    var dpKeysPath = builder.Configuration["DataProtection:KeysPath"] ?? Path.Combine(Path.GetTempPath(), "heimdall-dp-keys");
    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(new DirectoryInfo(dpKeysPath))
        .SetApplicationName("Heimdall");
    builder.Services.AddScoped<SessionProtector>();
    builder.Services.AddHttpClient("keycloak");

    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
    builder.Services.AddScoped<IUserRepository, UserRepository>();
    builder.Services.AddScoped<IOrganisationRepository, OrganisationRepository>();
    builder.Services.AddScoped<IUserPublicKeyRepository, UserPublicKeyRepository>();
    builder.Services.AddScoped<IVaultRepository, VaultRepository>();
    builder.Services.AddScoped<IVaultMemberRepository, VaultMemberRepository>();
    builder.Services.AddScoped<IVaultServerKeyRepository, VaultServerKeyRepository>();
    builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();
    builder.Services.AddScoped<CreateVaultCommandHandler>();
    builder.Services.AddScoped<GetVaultQueryHandler>();
    builder.Services.AddScoped<ListVaultsQueryHandler>();
    builder.Services.AddScoped<ISecretRepository, SecretRepository>();
    builder.Services.AddScoped<CreateSecretCommandHandler>();
    builder.Services.AddScoped<UpdateSecretCommandHandler>();
    builder.Services.AddScoped<DeleteSecretCommandHandler>();
    builder.Services.AddScoped<GetSecretQueryHandler>();
    builder.Services.AddScoped<ListSecretsQueryHandler>();
    builder.Services.AddScoped<GetSecretVersionsQueryHandler>();
    builder.Services.AddScoped<GetSecretVersionQueryHandler>();
    builder.Services.AddScoped<InviteMemberCommandHandler>();
    builder.Services.AddScoped<ChangeMemberRoleCommandHandler>();
    builder.Services.AddScoped<RemoveMemberCommandHandler>();
    builder.Services.AddScoped<GetAuditLogQueryHandler>();
    builder.Services.AddScoped<GetOrganisationAuditLogQueryHandler>();
    builder.Services.AddScoped<IAuditLogIntegrityService, AuditLogIntegrityService>();
    builder.Services.AddScoped<IServiceAccountRepository, ServiceAccountRepository>();
    builder.Services.AddScoped<IApiKeyService, ApiKeyService>();
    builder.Services.AddScoped<CreateServiceAccountCommandHandler>();
    builder.Services.AddScoped<RevokeServiceAccountCommandHandler>();
    builder.Services.AddScoped<ListServiceAccountsQueryHandler>();
    builder.Services.AddScoped<UpdateUserStatusCommandHandler>();
    builder.Services.AddScoped<AdminDeleteVaultCommandHandler>();
    builder.Services.AddScoped<GetUserQueryHandler>();
    builder.Services.AddScoped<ListUsersQueryHandler>();
    builder.Services.AddScoped<AdminListVaultsQueryHandler>();
    builder.Services.AddScoped<SearchUsersQueryHandler>();

    var app = builder.Build();

    // Auto-apply migrations in development
    if (app.Environment.IsDevelopment())
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
        db.Database.Migrate();
    }

    app.UseSerilogRequestLogging();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
    }

    if (app.Environment.IsProduction())
    {
        app.UseHsts();
    }

    app.UseHttpsRedirection();

    // Security headers
    app.Use(async (context, next) =>
    {
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["X-Frame-Options"] = "DENY";
        context.Response.Headers["Referrer-Policy"] = "no-referrer";
        context.Response.Headers["X-XSS-Protection"] = "0";
        context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        await next();
    });

    app.UseRateLimiter();
    app.UseMiddleware<SessionCookieMiddleware>();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();

    // Health endpoints
    app.MapHealthChecks("/health/live", new HealthCheckOptions
    {
        Predicate = _ => false,   // liveness: no checks, always 200
    });
    app.MapHealthChecks("/health/ready", new HealthCheckOptions
    {
        Predicate = r => r.Tags.Contains("ready"),
    });
    app.MapHealthChecks("/health"); // backward compat — all checks

    app.MapGet("/api/ping", () => "pong").RequireAuthorization();

    app.Run();
}
catch (Exception ex) when (ex is not OperationCanceledException)
{
    Log.Fatal(ex, "Heimdall API terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

// Make Program accessible to WebApplicationFactory in tests
public partial class Program { }


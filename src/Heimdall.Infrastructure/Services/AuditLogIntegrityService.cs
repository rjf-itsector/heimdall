using System.Security.Cryptography;
using System.Text;
using Heimdall.Application.Services;
using Heimdall.Domain.Entities;
using Microsoft.Extensions.Configuration;

namespace Heimdall.Infrastructure.Services;

public class AuditLogIntegrityService : IAuditLogIntegrityService
{
    private readonly byte[] _keyBytes;

    public AuditLogIntegrityService(IConfiguration configuration)
    {
        var keyBase64 = configuration["AuditLog:HmacKey"]
            ?? throw new InvalidOperationException("AuditLog:HmacKey is not configured.");
        _keyBytes = Convert.FromBase64String(keyBase64);
    }

    public string ComputeHmac(string? previousHmac, string action, Guid actorId, Guid? resourceId, DateTime createdAt)
    {
        var input = $"{previousHmac ?? string.Empty}|{action}|{actorId}|{resourceId?.ToString() ?? string.Empty}|{createdAt.Ticks}";
        using var hmac = new HMACSHA256(_keyBytes);
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(input));
        return Convert.ToBase64String(hash);
    }

    public Task<bool> VerifyChainAsync(IReadOnlyList<AuditLogEntry> entries)
    {
        if (entries.Count == 0)
            return Task.FromResult(true);

        var sorted = entries.OrderBy(e => e.SequenceNumber).ToList();

        for (var i = 0; i < sorted.Count; i++)
        {
            var entry = sorted[i];

            if (i == 0)
            {
                if (!string.IsNullOrEmpty(entry.PreviousHmac))
                    return Task.FromResult(false);
            }
            else
            {
                if (entry.PreviousHmac != sorted[i - 1].EntryHmac)
                    return Task.FromResult(false);
            }

            var computed = ComputeHmac(entry.PreviousHmac, entry.Action, entry.ActorId, entry.ResourceId, entry.CreatedAt);
            if (computed != entry.EntryHmac)
                return Task.FromResult(false);
        }

        return Task.FromResult(true);
    }
}

using System.Security.Cryptography;
using System.Text;
using Heimdall.Application.Services;

namespace Heimdall.Infrastructure.Services;

public class ApiKeyService : IApiKeyService
{
    private const string Prefix = "hsa_";

    public string GenerateApiKey()
    {
        var random = RandomNumberGenerator.GetBytes(32);
        return Prefix + Convert.ToBase64String(random);
    }

    public string HashApiKey(string apiKey)
    {
        var bytes = Encoding.UTF8.GetBytes(apiKey);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexStringLower(hash);
    }

    public bool VerifyApiKey(string apiKey, string storedHash)
        => HashApiKey(apiKey) == storedHash;
}

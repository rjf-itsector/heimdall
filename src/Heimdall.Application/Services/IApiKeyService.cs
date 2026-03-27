namespace Heimdall.Application.Services;

public interface IApiKeyService
{
    string GenerateApiKey();
    string HashApiKey(string apiKey);
    bool VerifyApiKey(string apiKey, string storedHash);
}

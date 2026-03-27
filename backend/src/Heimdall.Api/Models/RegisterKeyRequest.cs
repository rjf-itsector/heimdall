namespace Heimdall.Api.Models;

public class RegisterKeyRequest
{
    public string KeySpki { get; init; } = string.Empty;
    public string Algorithm { get; init; } = "RSA-4096-OAEP";
}

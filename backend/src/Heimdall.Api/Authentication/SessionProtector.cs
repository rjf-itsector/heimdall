using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;

namespace Heimdall.Api.Authentication;

public sealed class SessionProtector
{
    private const string Purpose = "Heimdall.Session.v1";
    private readonly IDataProtector _protector;

    public SessionProtector(IDataProtectionProvider provider)
    {
        _protector = provider.CreateProtector(Purpose);
    }

    public string Protect(SessionPayload payload)
    {
        var json = JsonSerializer.Serialize(payload);
        return _protector.Protect(json);
    }

    public SessionPayload? Unprotect(string protectedData)
    {
        try
        {
            var json = _protector.Unprotect(protectedData);
            return JsonSerializer.Deserialize<SessionPayload>(json);
        }
        catch (Exception)
        {
            return null;
        }
    }
}

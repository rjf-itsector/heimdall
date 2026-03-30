using System.ComponentModel.DataAnnotations;

namespace Heimdall.Api.Models;

public sealed class AuthCallbackRequest
{
    [Required]
    public required string Code { get; set; }

    [Required]
    public required string CodeVerifier { get; set; }

    [Required]
    public required string RedirectUri { get; set; }
}

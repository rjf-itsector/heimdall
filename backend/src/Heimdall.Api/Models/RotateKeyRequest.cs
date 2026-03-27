namespace Heimdall.Api.Models;

public record RotateKeyVekEntry(Guid VaultId, string WrappedVek);

public record RotateKeyRequest(string KeySpki, string Algorithm, List<RotateKeyVekEntry> ReWrappedVeks);

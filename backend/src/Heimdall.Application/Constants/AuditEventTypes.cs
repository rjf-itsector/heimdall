namespace Heimdall.Application.Constants;

public static class AuditEventTypes
{
    public const string VaultCreated = "vault.created";
    public const string VaultDeleted = "vault.deleted";
    public const string MemberInvited = "member.invited";
    public const string MemberRoleChanged = "member.role_changed";
    public const string MemberRemoved = "member.removed";
    public const string SecretCreated = "secret.created";
    public const string SecretUpdated = "secret.updated";
    public const string SecretDeleted = "secret.deleted";
    public const string UserKeyRegistered = "user.key_registered";
    public const string UserKeyDeleted = "user.key_deleted";
    public const string ServiceAccountCreated = "service_account.created";
    public const string ServiceAccountRevoked = "service_account.revoked";
}

using AutoElite.Application.Payments.Online;
using AutoElite.Infrastructure.Encryption;

namespace AutoElite.Infrastructure.Payments;

/// <summary>
/// Protects the keys of the payment service with the encryption keys of the configuration (AES-GCM), which are never
/// kept in the database, so that a copy of the database does not give the keys away.
/// </summary>
internal sealed class SecretProtector(ChatTextCipher cipher) : ISecretProtector
{
    /// <inheritdoc />
    public string Protect(string secret) => cipher.EncryptPaymentKey(secret);

    /// <inheritdoc />
    public string Unprotect(string protectedSecret) => cipher.DecryptPaymentKey(protectedSecret);
}

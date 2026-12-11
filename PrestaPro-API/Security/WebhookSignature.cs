using System.Security.Cryptography;
using System.Text;

namespace PrestaPro.Security;

public static class WebhookSignature
{
    public const string HeaderName = "X-Signature";

    public static string Compute(string payload, string secret)
    {
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(payload));
        return "sha256=" + Convert.ToHexString(hash).ToLowerInvariant();
    }

    public static bool IsValid(string payload, string? signatureHeader, string secret)
    {
        if (string.IsNullOrWhiteSpace(signatureHeader) || string.IsNullOrWhiteSpace(secret)) return false;

        var expected = Encoding.UTF8.GetBytes(Compute(payload, secret));
        var provided = Encoding.UTF8.GetBytes(signatureHeader.Trim().ToLowerInvariant());
        return CryptographicOperations.FixedTimeEquals(expected, provided);
    }
}

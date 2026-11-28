using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ModbusMonitor.Licensing;

/// <summary>
/// Offline HMAC-signed license keys.
/// Format: <c>MM-1.{base64url(payload)}.{base64url(hmac)}</c>
/// </summary>
public static class SignedLicenseValidator
{
    // Replace before shipping paid builds. Not secret once distributed; use online entitlements later.
    private static readonly byte[] SigningKey = SHA256.HashData("ModbusMonitor.License.Signing.v1"u8.ToArray());

    public static string Issue(string subject, DateTimeOffset? expiresUtc = null)
    {
        var payload = new LicensePayload
        {
            Sub = subject,
            Exp = expiresUtc?.ToUnixTimeSeconds()
        };
        var payloadJson = JsonSerializer.Serialize(payload);
        var payloadPart = Base64Url.Encode(Encoding.UTF8.GetBytes(payloadJson));
        var signature = Base64Url.Encode(HMACSHA256.HashData(SigningKey, Encoding.UTF8.GetBytes(payloadPart)));
        return $"MM-1.{payloadPart}.{signature}";
    }

    public static bool TryValidate(string licenseKey, out string message, out bool isDevelopment)
    {
        isDevelopment = false;
        licenseKey = licenseKey.Trim();

        if (licenseKey.StartsWith("MM-DEV-", StringComparison.OrdinalIgnoreCase))
        {
            if (licenseKey.Length < 8)
            {
                message = "Development license key looks invalid.";
                return false;
            }

            isDevelopment = true;
            message = "Development license activated.";
            return true;
        }

        if (!licenseKey.StartsWith("MM-1.", StringComparison.OrdinalIgnoreCase))
        {
            message = "Unrecognized license key. Expected MM-1.{payload}.{signature} or MM-DEV-…";
            return false;
        }

        var parts = licenseKey.Split('.', 3);
        if (parts.Length != 3)
        {
            message = "Malformed signed license key.";
            return false;
        }

        var payloadPart = parts[1];
        var signaturePart = parts[2];
        var expected = Base64Url.Encode(HMACSHA256.HashData(SigningKey, Encoding.UTF8.GetBytes(payloadPart)));
        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expected),
                Encoding.UTF8.GetBytes(signaturePart)))
        {
            message = "License signature is invalid.";
            return false;
        }

        try
        {
            var json = Encoding.UTF8.GetString(Base64Url.Decode(payloadPart));
            var payload = JsonSerializer.Deserialize<LicensePayload>(json);
            if (payload is null || string.IsNullOrWhiteSpace(payload.Sub))
            {
                message = "License payload is invalid.";
                return false;
            }

            if (payload.Exp is long exp && DateTimeOffset.UtcNow.ToUnixTimeSeconds() > exp)
            {
                message = "License has expired.";
                return false;
            }

            message = $"License activated ({payload.Sub}).";
            return true;
        }
        catch
        {
            message = "License payload could not be read.";
            return false;
        }
    }

    private sealed class LicensePayload
    {
        public string Sub { get; set; } = string.Empty;
        public long? Exp { get; set; }
    }

    private static class Base64Url
    {
        public static string Encode(byte[] data) =>
            Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        public static byte[] Decode(string text)
        {
            var padded = text.Replace('-', '+').Replace('_', '/');
            switch (padded.Length % 4)
            {
                case 2: padded += "=="; break;
                case 3: padded += "="; break;
            }

            return Convert.FromBase64String(padded);
        }
    }
}

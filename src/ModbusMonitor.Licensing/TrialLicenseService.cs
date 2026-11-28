using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ModbusMonitor.Licensing;

/// <summary>
/// Local trial gate with optional license key. Designed so a future online
/// entitlement service can replace persistence without touching the UI.
/// </summary>
public sealed class TrialLicenseService : ILicenseService
{
    public static readonly TimeSpan DefaultTrialLimit = TimeSpan.FromMinutes(30);

    private readonly string _storePath;
    private readonly TimeSpan _trialLimit;
    private readonly object _sync = new();
    private DateTimeOffset _sessionStarted = DateTimeOffset.UtcNow;
    private TimeSpan _accumulated = TimeSpan.Zero;
    private string? _licenseKey;

    public TrialLicenseService(string? storePath = null, TimeSpan? trialLimit = null)
    {
        _trialLimit = trialLimit ?? DefaultTrialLimit;
        var root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ModbusMonitor");
        Directory.CreateDirectory(root);
        _storePath = storePath ?? Path.Combine(root, "license.json");
        Load();
    }

    public LicenseStatus Current { get; private set; } = new();

    public event EventHandler? StatusChanged;

    public void StartSession()
    {
        lock (_sync)
        {
            _sessionStarted = DateTimeOffset.UtcNow;
            RefreshStatus();
        }
    }

    public void Tick()
    {
        lock (_sync)
        {
            if (_licenseKey is not null)
            {
                RefreshStatus();
                return;
            }

            var elapsed = DateTimeOffset.UtcNow - _sessionStarted;
            // Persist roughly once per minute of wall time so restarts keep eating trial budget.
            if (elapsed > TimeSpan.FromSeconds(30))
            {
                _accumulated += elapsed;
                _sessionStarted = DateTimeOffset.UtcNow;
                Save();
            }

            RefreshStatus();
        }
    }

    public bool TryActivate(string licenseKey, out string message)
    {
        licenseKey = licenseKey.Trim();
        if (string.IsNullOrWhiteSpace(licenseKey) || licenseKey.Length < 8)
        {
            message = "License key looks invalid.";
            return false;
        }

        // Placeholder validation: accept keys starting with MM-.
        // MM-DEV-… = development/test (banner keeps Deactivate).
        // Other MM-… = treated as real (banner hides). Replace with signed checks later.
        if (!licenseKey.StartsWith("MM-", StringComparison.OrdinalIgnoreCase))
        {
            message = "Unrecognized license key format. Expected prefix MM-.";
            return false;
        }

        lock (_sync)
        {
            _licenseKey = licenseKey;
            Save();
            RefreshStatus();
        }

        message = IsDevKey(licenseKey)
            ? "Development license activated."
            : "License activated.";
        return true;
    }

    public void Deactivate()
    {
        lock (_sync)
        {
            _licenseKey = null;
            Save();
            RefreshStatus();
        }
    }

    private void RefreshStatus()
    {
        LicenseStatus status;
        if (_licenseKey is not null)
        {
            var isDev = IsDevKey(_licenseKey);
            status = new LicenseStatus
            {
                Kind = LicenseKind.Licensed,
                RemainingRuntime = TimeSpan.MaxValue,
                TrialLimit = _trialLimit,
                LicenseKeyMasked = Mask(_licenseKey),
                IsDevelopmentLicense = isDev,
                Message = isDev
                    ? $"Development license ({Mask(_licenseKey)})"
                    : "Licensed"
            };
        }
        else
        {
            var used = _accumulated + (DateTimeOffset.UtcNow - _sessionStarted);
            var remaining = _trialLimit - used;
            if (remaining < TimeSpan.Zero)
            {
                remaining = TimeSpan.Zero;
            }

            status = new LicenseStatus
            {
                Kind = remaining > TimeSpan.Zero ? LicenseKind.Trial : LicenseKind.Expired,
                RemainingRuntime = remaining,
                TrialLimit = _trialLimit,
                Message = remaining > TimeSpan.Zero
                    ? $"Trial — {Format(remaining)} remaining"
                    : "Trial expired — enter a license key to continue"
            };
        }

        Current = status;
        StatusChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(_storePath))
            {
                RefreshStatus();
                return;
            }

            var json = File.ReadAllText(_storePath);
            var dto = JsonSerializer.Deserialize<StoreDto>(json);
            if (dto is null)
            {
                RefreshStatus();
                return;
            }

            _accumulated = TimeSpan.FromSeconds(dto.AccumulatedSeconds);
            _licenseKey = string.IsNullOrWhiteSpace(dto.LicenseKeyHash) ? null : Unseal(dto.LicenseKeyHash);
            RefreshStatus();
        }
        catch
        {
            RefreshStatus();
        }
    }

    private void Save()
    {
        var dto = new StoreDto
        {
            AccumulatedSeconds = _accumulated.TotalSeconds,
            LicenseKeyHash = _licenseKey is null ? null : Seal(_licenseKey)
        };
        File.WriteAllText(_storePath, JsonSerializer.Serialize(dto, new JsonSerializerOptions { WriteIndented = true }));
    }

    internal static bool IsDevKey(string key) =>
        key.StartsWith("MM-DEV-", StringComparison.OrdinalIgnoreCase);

    private static string Mask(string key) =>
        key.Length <= 6 ? "******" : $"{key[..3]}***{key[^3..]}";

    private static string Format(TimeSpan value) =>
        value.TotalHours >= 1
            ? $"{(int)value.TotalHours}h {value.Minutes:D2}m"
            : $"{value.Minutes:D2}m {value.Seconds:D2}s";

    // Lightweight local obfuscation only — not DRM.
    private static string Seal(string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        return Convert.ToBase64String(ProtectedDataCompat.Protect(bytes));
    }

    private static string? Unseal(string sealedValue)
    {
        try
        {
            var bytes = ProtectedDataCompat.Unprotect(Convert.FromBase64String(sealedValue));
            return Encoding.UTF8.GetString(bytes);
        }
        catch
        {
            return null;
        }
    }

    private sealed class StoreDto
    {
        public double AccumulatedSeconds { get; set; }
        public string? LicenseKeyHash { get; set; }
    }
}

/// <summary>
/// Cross-platform stand-in for DPAPI. Uses a machine-local entropy file.
/// </summary>
file static class ProtectedDataCompat
{
    private static readonly byte[] Entropy = SHA256.HashData("ModbusMonitor.License.v1"u8.ToArray());

    public static byte[] Protect(byte[] data)
    {
        var nonce = RandomNumberGenerator.GetBytes(16);
        var key = DeriveKey();
        using var aes = Aes.Create();
        aes.Key = key;
        aes.IV = nonce;
        using var encryptor = aes.CreateEncryptor();
        var cipher = encryptor.TransformFinalBlock(data, 0, data.Length);
        return nonce.Concat(cipher).ToArray();
    }

    public static byte[] Unprotect(byte[] payload)
    {
        var nonce = payload.AsSpan(0, 16).ToArray();
        var cipher = payload.AsSpan(16).ToArray();
        var key = DeriveKey();
        using var aes = Aes.Create();
        aes.Key = key;
        aes.IV = nonce;
        using var decryptor = aes.CreateDecryptor();
        return decryptor.TransformFinalBlock(cipher, 0, cipher.Length);
    }

    private static byte[] DeriveKey()
    {
        var machine = Encoding.UTF8.GetBytes(Environment.MachineName + "|" + Environment.UserName);
        return SHA256.HashData(Entropy.Concat(machine).ToArray());
    }
}

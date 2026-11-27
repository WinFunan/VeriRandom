using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using SecRandom.Shared;

namespace SecRandom.Services.RosterTransfer;

/// <summary>
///     Base address of the self-hosted sync relay used by the QR / session-code roster transfer.
/// </summary>
/// <remarks>
///     Deliberately **not** in <c>settings.json</c>: this address receives every roster archive the teacher
///     exports, and a settings file can be imported or restored from another machine. A single import must never
///     quietly repoint the transfer channel at a different server, so the value lives in
///     <c>data/config/sync-relay/endpoint.json</c> — the same trade-off as the control-node and control-plane
///     addresses.
/// </remarks>
public interface ISyncRelayEndpointStore
{
    /// <summary>Effective base address, or an empty string while this install has no relay configured.</summary>
    string Current { get; }

    /// <summary>True once the user configured an address (the UI's “reset” button is enabled only then).</summary>
    bool IsCustom { get; }

    /// <summary>Validates and persists. An invalid address writes nothing and returns a stable error code.</summary>
    bool TryUpdate(string? endpoint, out string? error);

    /// <summary>Drops the custom address and returns to <see cref="SyncRelayDefaults.DefaultBaseUrl" />.</summary>
    void ResetToDefault();

    /// <summary>Raised after the effective address changed; the argument is the new address.</summary>
    event EventHandler<string>? Changed;
}

/// <summary>
///     Persists the relay address in <c>data/config/sync-relay/endpoint.json</c> using the project's atomic
///     replace convention (temporary file, then move), so a power loss cannot leave a half-written address
///     behind and silently fall back to "not configured".
/// </summary>
public sealed class FileSyncRelayEndpointStore : ISyncRelayEndpointStore
{
    private const int FormatVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly ILogger<FileSyncRelayEndpointStore> _logger;
    private readonly string _filePath;
    private readonly object _gate = new();
    private string? _customEndpoint;

    public FileSyncRelayEndpointStore(ILogger<FileSyncRelayEndpointStore> logger, string? filePath = null)
    {
        _logger = logger;
        _filePath = filePath ?? Utils.GetFilePath("config", "sync-relay", "endpoint.json");
        _customEndpoint = Load();
    }

    public string Current
    {
        get
        {
            lock (_gate)
            {
                return _customEndpoint ?? SyncRelayDefaults.DefaultBaseUrl;
            }
        }
    }

    public bool IsCustom
    {
        get
        {
            lock (_gate)
            {
                return _customEndpoint is not null;
            }
        }
    }

    public event EventHandler<string>? Changed;

    public bool TryUpdate(string? endpoint, out string? error)
    {
        if (!SyncRelayEndpointPolicy.TryValidate(endpoint, out var normalized, out error))
            return false;

        var target = normalized!;
        if (string.Equals(target, SyncRelayDefaults.DefaultBaseUrl, StringComparison.OrdinalIgnoreCase))
        {
            ResetToDefault();
            return true;
        }

        string effective;
        lock (_gate)
        {
            if (string.Equals(_customEndpoint, target, StringComparison.Ordinal))
                return true;

            Save(target);
            _customEndpoint = target;
            effective = target;
        }

        Changed?.Invoke(this, effective);
        return true;
    }

    public void ResetToDefault()
    {
        bool changed;
        lock (_gate)
        {
            changed = _customEndpoint is not null;
            if (!changed)
                return;

            _customEndpoint = null;
            DeleteOrRewriteAsDefault();
        }

        Changed?.Invoke(this, SyncRelayDefaults.DefaultBaseUrl);
    }

    /// <summary>Reads the file; any failure means “not configured”.</summary>
    private string? Load()
    {
        try
        {
            if (!File.Exists(_filePath))
                return null;

            var stored = JsonSerializer.Deserialize<SyncRelayEndpointFile>(
                File.ReadAllText(_filePath), JsonOptions);
            if (!SyncRelayEndpointPolicy.TryValidate(stored?.BaseUrl, out var normalized, out _)
                || string.IsNullOrWhiteSpace(normalized))
                return null;

            if (string.Equals(normalized, SyncRelayDefaults.DefaultBaseUrl, StringComparison.OrdinalIgnoreCase))
                return null;

            return normalized;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
                                              or JsonException or NotSupportedException)
        {
            _logger.LogWarning(exception, "读取名单传输中继地址失败，按未配置处理");
            return null;
        }
    }

    private void Save(string endpoint)
    {
        try
        {
            var directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory);

            var json = JsonSerializer.Serialize(
                new SyncRelayEndpointFile { FormatVersion = FormatVersion, BaseUrl = endpoint }, JsonOptions);
            var temporaryPath = _filePath + ".tmp";
            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, _filePath, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "保存名单传输中继地址失败");
        }
    }

    private void DeleteOrRewriteAsDefault()
    {
        try
        {
            if (!File.Exists(_filePath))
                return;

            if (string.IsNullOrWhiteSpace(SyncRelayDefaults.DefaultBaseUrl))
            {
                File.Delete(_filePath);
                return;
            }

            Save(SyncRelayDefaults.DefaultBaseUrl);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "清除名单传输中继地址失败");
        }
    }

    private sealed class SyncRelayEndpointFile
    {
        public int FormatVersion { get; init; }
        public string? BaseUrl { get; init; }
    }
}

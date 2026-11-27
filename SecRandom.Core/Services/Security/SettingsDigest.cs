using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using SecRandom.Core.Abstraction;
using SecRandom.Core.Models;

namespace SecRandom.Core.Services.Security;

/// <summary>
///     Digest of the configuration a user can actually recognize, for the main-window badge and for comparing two
///     machines by eye.
/// </summary>
/// <remarks>
///     <para>
///         This is deliberately <em>not</em> the settings-file digest: the file also carries machine-local runtime
///         bookkeeping that changes without any configuration change — the floating window's position, the saved
///         window width/height, the recent timer presets, and the moment the last update check ran. Hashing the raw
///         file therefore changes the badge after a plain restart, which makes it useless for “is this the same
///         configuration” and invites people to ignore it.
///     </para>
///     <para>
///         Tamper detection is a different job and stays in <c>SettingsIntegrityService</c>, which keeps hashing the
///         raw <c>settings.json</c> bytes: there, a changed byte <em>is</em> the signal, including a changed window
///         position.
///     </para>
/// </remarks>
public static class SettingsDigest
{
    /// <summary>
    ///     Members that are runtime bookkeeping rather than configuration. Paths use the persisted snake_case names
    ///     and are relative to the settings root.
    /// </summary>
    private static readonly string[][] ExcludedPaths =
    [
        ["float_position"],
        ["recent_timer_preset_seconds"],
        ["floating_window_settings", "secondary_anchor_center_y"],
        ["general", "basic", "main_window_width"],
        ["general", "basic", "main_window_height"],
        ["general", "basic", "settings_window_width"],
        ["general", "basic", "settings_window_height"],
        ["update_settings", "last_check_time"],
        ["more_settings", "result_mini_window_width"],
        ["more_settings", "result_mini_window_height"]
    ];

    private static readonly JsonSerializerOptions SerializerOptions = new(ConfigServiceBase.JsonOptions)
    {
        WriteIndented = false
    };

    /// <summary>Lowercase hex SHA-256 of the canonical configuration projection.</summary>
    public static string Compute(MainConfigModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        var root = JsonSerializer.SerializeToNode(model, SerializerOptions) as JsonObject
                   ?? throw new InvalidOperationException("The settings model could not be projected.");
        foreach (var path in ExcludedPaths)
            Remove(root, path);

        var canonical = Canonicalize(root) ?? new JsonObject();
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical.ToJsonString(SerializerOptions))))
            .ToLowerInvariant();
    }

    private static void Remove(JsonObject root, IReadOnlyList<string> path)
    {
        var current = root;
        for (var index = 0; index < path.Count - 1; index++)
        {
            if (current[path[index]] is not JsonObject next)
                return;
            current = next;
        }

        current.Remove(path[^1]);
    }

    /// <summary>Sorts object members so declaration order and serializer details cannot move the digest.</summary>
    private static JsonNode? Canonicalize(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject source:
            {
                var result = new JsonObject();
                foreach (var pair in source.OrderBy(pair => pair.Key, StringComparer.Ordinal))
                    result[pair.Key] = Canonicalize(pair.Value);
                return result;
            }

            case JsonArray source:
            {
                var result = new JsonArray();
                foreach (var item in source)
                    result.Add(Canonicalize(item));
                return result;
            }

            default:
                return node?.DeepClone();
        }
    }
}

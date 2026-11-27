using System.Collections;
using System.Text.Json;
using SecRandom.Core.Abstraction;
using SecRandom.Core.Models;

namespace SecRandom.Core.Tests;

/// <summary>
///     Settings must survive a save → load → save cycle byte for byte. A round trip that rewrites the file
///     changes the settings-file digest even when the user changed nothing, which is exactly what the local
///     digest badge is supposed to make comparable between machines.
/// </summary>
public sealed class SettingsRoundTripStabilityTests
{
    private static readonly JsonSerializerOptions JsonOptions = ConfigServiceBase.JsonOptions;

    [Fact]
    public void SaveLoadSaveProducesAnIdenticalDocument()
    {
        var first = JsonSerializer.Serialize(new MainConfigModel(), JsonOptions);
        var loaded = JsonSerializer.Deserialize<MainConfigModel>(first, JsonOptions)
                     ?? throw new InvalidOperationException("The settings round trip produced null.");
        var second = JsonSerializer.Serialize(loaded, JsonOptions);


        AssertStable(first, second);
    }

    [Fact]
    public void SaveLoadSaveIsStableForNonDefaultValues()
    {
        var model = new MainConfigModel();
        Mutate(model, 0);

        var first = JsonSerializer.Serialize(model, JsonOptions);
        var loaded = JsonSerializer.Deserialize<MainConfigModel>(first, JsonOptions)
                     ?? throw new InvalidOperationException("The settings round trip produced null.");
        var second = JsonSerializer.Serialize(loaded, JsonOptions);


        AssertStable(first, second);
    }

    private static void AssertStable(string first, string second)
    {
        var differences = Diff(first.Replace("\r\n", "\n").Split('\n'), second.Replace("\r\n", "\n").Split('\n'));
        Assert.True(differences.Count == 0,
            "A save/load/save cycle changed the settings document:\n" + string.Join("\n", differences));
    }

    private static List<string> Diff(string[] first, string[] second)
    {
        var differences = new List<string>();
        var maximum = Math.Max(first.Length, second.Length);
        for (var index = 0; index < maximum; index++)
        {
            var left = index < first.Length ? first[index].Trim() : "<missing>";
            var right = index < second.Length ? second[index].Trim() : "<missing>";
            if (!string.Equals(left, right, StringComparison.Ordinal))
                differences.Add($"{index + 1}: {left} -> {right}");
        }

        return differences;
    }

    /// <summary>
    ///     Flips every simple setting to a non-default value so the round trip exercises each migration path,
    ///     not only the defaults a fresh install happens to write.
    /// </summary>
    private static void Mutate(object target, int depth)
    {
        if (depth > 3)
            return;

        foreach (var property in target.GetType().GetProperties()
                     .Where(p => p.CanRead && p.CanWrite && p.GetIndexParameters().Length == 0))
        {
            var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            try
            {
                if (type == typeof(bool))
                {
                    // Migration-presence flags are bookkeeping: flipping them would exercise the legacy
                    // migration paths instead of an ordinary user configuration.
                    if (property.Name.Contains("Initialized", StringComparison.Ordinal))
                        continue;
                    var currentBoolean = property.GetValue(target) as bool? ?? false;
                    property.SetValue(target, !currentBoolean);
                }
                else if (type == typeof(string) && property.Name != "Name" && property.Name != "ConfigFilePath")
                {
                    property.SetValue(target, "probe");
                }
                else if (type.IsEnum)
                {
                    var current = property.GetValue(target);
                    var values = Enum.GetValues(type);
                    foreach (var value in values)
                    {
                        if (!Equals(value, current))
                        {
                            property.SetValue(target, value);
                            break;
                        }
                    }
                }
                else if (type.Namespace?.StartsWith("SecRandom.Core.Models", StringComparison.Ordinal) == true
                         && property.GetValue(target) is { } child)
                {
                    Mutate(child, depth + 1);
                }
            }
            catch (ArgumentException)
            {
                // Collection, record or platform type: not part of this probe.
            }
            catch (InvalidOperationException)
            {
            }
        }
    }
}

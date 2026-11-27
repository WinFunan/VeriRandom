using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;
using SecRandom.Shared.Updates;

namespace SecRandom.Core.Models.SubConfigs;

public partial class UpdateSettingsConfig : ObservableObject, IJsonOnDeserialized
{
    private static readonly DateOnly LegacyUnsetLastCheckDate = new(1970, 1, 1);
    [JsonIgnore] private bool _updateModeVersionLoaded;

    [ObservableProperty] private int _autoUpdateMode = 3;

    // Hand-written instead of [ObservableProperty] on purpose: the generator's setter only raises
    // OnUpdateModeVersionChanged when the value actually changes, so a file that stores the default value (1)
    // never sets the "this field was present" flag. The deserialization migration then runs on every load and
    // silently downgrades auto_update_mode (3 → 1), which also rewrites settings.json and changes its digest.
    private int _updateModeVersion = 1;

    public int UpdateModeVersion
    {
        get => _updateModeVersion;
        set
        {
            _updateModeVersionLoaded = true;
            SetProperty(ref _updateModeVersion, value);
        }
    }
    [ObservableProperty] private UpdateChannel _updateChannel = UpdateChannel.Release;
    [ObservableProperty] private UpdateSource _updateSource = UpdateSource.Auto;
    [ObservableProperty]
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    private DateTime? _lastCheckTime;

    partial void OnLastCheckTimeChanged(DateTime? value)
    {
        if (value.HasValue && DateOnly.FromDateTime(value.Value) == LegacyUnsetLastCheckDate)
            LastCheckTime = null;
    }


    void IJsonOnDeserialized.OnDeserialized()
    {
        if (!_updateModeVersionLoaded)
        {
            // Old nonzero values meant scheduled checks; retain that behavior without upgrading users to auto-install.
            AutoUpdateMode = AutoUpdateMode == 0 ? 0 : 1;
            UpdateModeVersion = 1;
        }
    }
}

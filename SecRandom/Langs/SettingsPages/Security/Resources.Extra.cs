// Keys present in Resources.resx but missing from the typed resource class.
namespace SecRandom.Langs.SettingsPages.Security;

public partial class Resources
{
    public static string S_SudoModeDuration => ResourceManager.GetString(nameof(S_SudoModeDuration), Culture) ?? string.Empty;
    public static string S_SudoModeDuration_D => ResourceManager.GetString(nameof(S_SudoModeDuration_D), Culture) ?? string.Empty;
    public static string S_SudoModeDurationUnit => ResourceManager.GetString(nameof(S_SudoModeDurationUnit), Culture) ?? string.Empty;
}

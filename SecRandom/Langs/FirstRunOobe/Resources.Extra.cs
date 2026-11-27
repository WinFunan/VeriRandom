// Keys present in Resources.resx but missing from the typed resource class.
namespace SecRandom.Langs.FirstRunOobe;

public partial class Resources
{
    public static string C_PrivacyEncouragement => ResourceManager.GetString(nameof(C_PrivacyEncouragement), Culture) ?? string.Empty;
    public static string M_SelectListFirst => ResourceManager.GetString(nameof(M_SelectListFirst), Culture) ?? string.Empty;
}

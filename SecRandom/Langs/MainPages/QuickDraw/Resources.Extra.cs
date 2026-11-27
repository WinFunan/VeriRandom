// Keys present in Resources.resx but missing from the typed resource class.
namespace SecRandom.Langs.MainPages.QuickDraw;

public partial class Resources
{
    public static string M_Cooldown => ResourceManager.GetString(nameof(M_Cooldown), Culture) ?? string.Empty;
    public static string M_DrawAuthorizationDenied => ResourceManager.GetString(nameof(M_DrawAuthorizationDenied), Culture) ?? string.Empty;
    public static string M_DrawLocked => ResourceManager.GetString(nameof(M_DrawLocked), Culture) ?? string.Empty;
}

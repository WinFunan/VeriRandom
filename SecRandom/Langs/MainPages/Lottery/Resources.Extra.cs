// Keys present in Resources.resx but missing from the typed resource class.
namespace SecRandom.Langs.MainPages.Lottery;

public partial class Resources
{
    public static string M_DrawAuthorizationDenied => ResourceManager.GetString(nameof(M_DrawAuthorizationDenied), Culture) ?? string.Empty;
    public static string M_DrawLocked => ResourceManager.GetString(nameof(M_DrawLocked), Culture) ?? string.Empty;
    public static string M_LotteryDisabled => ResourceManager.GetString(nameof(M_LotteryDisabled), Culture) ?? string.Empty;
    public static string O_DrawGroups => ResourceManager.GetString(nameof(O_DrawGroups), Culture) ?? string.Empty;
}

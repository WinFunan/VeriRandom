// Keys present in Resources.resx but missing from the typed resource class.
namespace SecRandom.Langs.Common;

public partial class Resources
{
    public static string C_QuickPickExit => ResourceManager.GetString(nameof(C_QuickPickExit), Culture) ?? string.Empty;
    public static string M_DataRootUnavailableContent => ResourceManager.GetString(nameof(M_DataRootUnavailableContent), Culture) ?? string.Empty;
    public static string M_DataRootUnavailableTitle => ResourceManager.GetString(nameof(M_DataRootUnavailableTitle), Culture) ?? string.Empty;
}

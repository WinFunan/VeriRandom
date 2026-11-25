// Keys present in Resources.resx but missing from the typed resource class.
namespace SecRandom.Langs.MainPages.Timer;

public partial class Resources
{
    public static string C_ExitFullScreen => ResourceManager.GetString(nameof(C_ExitFullScreen), Culture) ?? string.Empty;
    public static string C_FullScreen => ResourceManager.GetString(nameof(C_FullScreen), Culture) ?? string.Empty;
    public static string C_HoldExitFullScreen => ResourceManager.GetString(nameof(C_HoldExitFullScreen), Culture) ?? string.Empty;
}

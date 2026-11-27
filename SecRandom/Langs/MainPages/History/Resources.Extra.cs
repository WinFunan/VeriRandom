// Keys present in Resources.resx but missing from the typed resource class.
namespace SecRandom.Langs.MainPages.History;

public partial class Resources
{
    public static string C_NextPage => ResourceManager.GetString(nameof(C_NextPage), Culture) ?? string.Empty;
    public static string C_PageStatus => ResourceManager.GetString(nameof(C_PageStatus), Culture) ?? string.Empty;
    public static string C_PreviousPage => ResourceManager.GetString(nameof(C_PreviousPage), Culture) ?? string.Empty;
}

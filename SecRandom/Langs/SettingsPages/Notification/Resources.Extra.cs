// Keys present in Resources.resx but missing from the typed resource class.
namespace SecRandom.Langs.SettingsPages.Notification;

public partial class Resources
{
    public static string O_Monitor_Label => ResourceManager.GetString(nameof(O_Monitor_Label), Culture) ?? string.Empty;
    public static string O_Monitor_Primary => ResourceManager.GetString(nameof(O_Monitor_Primary), Culture) ?? string.Empty;
    public static string O_NotificationService_VeriRandom => ResourceManager.GetString(nameof(O_NotificationService_VeriRandom), Culture) ?? string.Empty;
    public static string S_Common_NotificationServiceFailureFallback => ResourceManager.GetString(nameof(S_Common_NotificationServiceFailureFallback), Culture) ?? string.Empty;
    public static string S_Common_NotificationServiceFailureFallback_D => ResourceManager.GetString(nameof(S_Common_NotificationServiceFailureFallback_D), Culture) ?? string.Empty;
    public static string S_Common_OverridableSettings => ResourceManager.GetString(nameof(S_Common_OverridableSettings), Culture) ?? string.Empty;
}

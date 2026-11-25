using CommunityToolkit.Mvvm.ComponentModel;
using SecRandom.Core.Enums.Configs;

namespace SecRandom.Core.Models.SubConfigs;

public partial class SecuritySettingsConfig : ObservableObject
{
    [ObservableProperty] private bool _securityEnabled;
    [ObservableProperty] private bool _passwordEnabled = false;
    [ObservableProperty] private bool _totpEnabled = false;
    [ObservableProperty] private bool _usbBindingEnabled = false;

    /// <summary>
    ///     FIDO2 安全密钥因子。凭据单独存放在 <c>data/config/security/fido2-keys.json</c>，
    ///     因此它和 TOTP/USB 一样：配置了主密码之后才能启用，登记由安全页触发。
    /// </summary>
    [ObservableProperty] private bool _fido2Enabled = false;

    [ObservableProperty] private bool _requireAllSelectedFactors;
    [ObservableProperty] private bool _allowSettingsPreview;

    /// <summary>
    ///     开启后由 <c>SettingsIntegrityService</c> 记录整份 settings.json 的指纹，
    ///     并在启动时校验该文件是否被程序之外的改动修改过。
    /// </summary>
    [ObservableProperty] private bool _settingsIntegrityCheckEnabled;
    /// <summary>
    ///     校验发现改动后要执行的操作；默认仍然是原有的「用安全密码确认后继续」。
    /// </summary>
    [ObservableProperty] private SettingsIntegrityAction _settingsIntegrityAction = SettingsIntegrityAction.Confirm;

    /// <summary>
    ///     自动恢复时依次尝试的备份来源，与处理方式分开配置，因为来源只影响自动恢复这一次操作。
    /// </summary>
    [ObservableProperty]
    private SettingsIntegrityRestoreSource _settingsIntegrityRestoreSource = SettingsIntegrityRestoreSource.Local;

    /// <summary>
    ///     配置文件的完整性保护方式：仅本地指纹（原有行为）或由另一台设备签发的分离签名。
    ///     签名模式只部署公钥与签名文档，抽取机永远不持有私钥，因此只能验证策略而不能自行签发。
    /// </summary>
    [ObservableProperty] private ConfigIntegrityMode _configIntegrityMode = ConfigIntegrityMode.LocalFingerprint;

    /// <summary>
    ///     Whether the signed policy also covers the roster/list files. Opt-in on purpose: covering them means
    ///     every list edit invalidates the signature and needs a re-sign, which is right for a locked-down draw
    ///     machine and wrong for one whose rosters change during the term.
    /// </summary>
    [ObservableProperty] private bool _configIntegrityIncludeRosters;


    [ObservableProperty] private bool _protectOpenSettings;
    [ObservableProperty] private bool _protectToggleMainWindow;
    [ObservableProperty] private bool _protectToggleFloatingWindow;
    [ObservableProperty] private bool _protectRestart;
    [ObservableProperty] private bool _protectExit;
    [ObservableProperty] private bool _protectRollCallStart;
    [ObservableProperty] private bool _protectRollCallReset;
    [ObservableProperty] private bool _protectQuickDrawStart;
    [ObservableProperty] private bool _protectQuickDrawReset;
    [ObservableProperty] private bool _protectLotteryStart;
    [ObservableProperty] private bool _protectLotteryReset;
    [ObservableProperty] private bool _protectLinkage;

    /// <summary>
    ///     锁定主界面「随机数」页的范围与熵源选择。它是一项防护而不是普通界面偏好：解锁会放宽对"这次抽取用了哪个
    ///     范围、哪个来源"的约束，因此关掉它必须重新输密码，且该开关本身随安全设置一起存进加密文件。
    /// </summary>
    [ObservableProperty] private bool _protectRawRandomSettings;

    /// <summary>
    ///     Sudo 模式总开关。关闭后每一次受保护操作都要重新验证。
    /// </summary>
    [ObservableProperty] private bool _sudoModeEnabled = true;

    [ObservableProperty] private int _sudoModeDurationSeconds = 20;

    // Compatibility bridges for the original placeholder fields.
    public bool VerifyBeforeSensitiveOperations
    {
        get => ProtectRollCallStart || ProtectQuickDrawStart || ProtectLotteryStart;
        set
        {
            ProtectRollCallStart = value;
            ProtectQuickDrawStart = value;
            ProtectLotteryStart = value;
        }
    }

    public bool VerifyBeforeLinkageOperations
    {
        get => ProtectLinkage;
        set => ProtectLinkage = value;
    }
}

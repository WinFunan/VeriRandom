namespace SecRandom.Platforms.Abstractions;

public interface IPlatformServiceRoot
{
    PlatformKind Kind { get; }

    PlatformCapabilities Capabilities { get; }

    IWindowFeatureService WindowFeatures { get; }

    IRemovableStorageCatalog RemovableStorage { get; }

    IRemovableStorageBindingMarker RemovableStorageBindingMarker { get; }

    IPlatformCameraDeviceCatalog CameraDevices { get; }

    IForegroundWindowService ForegroundWindow { get; }

    /// <summary>
    ///     Courseware-marker probe. Roots without one return the unsupported implementation rather than a silently
    ///     empty sampler, because "the feature is off here" and "no marker was found" must not look alike.
    /// </summary>
    ISlideTriggerScreenProbe ScreenProbe { get; }
    /// <summary>屏幕亮度采样能力；只有真正实现了截屏的平台才会声明支持。</summary>
    IScreenLuminanceSampler ScreenLuminance { get; }


    /// <summary>从本机应用文件读取图标的能力。</summary>
    IPlatformApplicationIconExtractor ApplicationIcons { get; }
}

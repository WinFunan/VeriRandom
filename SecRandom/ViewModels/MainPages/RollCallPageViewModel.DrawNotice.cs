using CommunityToolkit.Mvvm.ComponentModel;

namespace SecRandom.ViewModels.MainPages;

public sealed partial class RollCallPageViewModel
{
    /// <summary>点名页顶部的"本次无法抽取"提示条是否可见。</summary>
    [ObservableProperty] private bool _isDrawUnavailableNoticeVisible;

    /// <summary>提示条文案；为空时提示条即使可见也不显示内容。</summary>
    [ObservableProperty] private string _drawUnavailableMessage = string.Empty;

    partial void OnDrawUnavailableMessageChanged(string value) =>
        IsDrawUnavailableNoticeVisible = !string.IsNullOrWhiteSpace(value);
}

using CommunityToolkit.Mvvm.ComponentModel;
using Vaz.WinUI.Services;

namespace Vaz.WinUI.ViewModels;

public sealed partial class InstanceDetailViewModel
{
    /// <summary>
    /// Tên loader hiển thị trên header. Được nạp bất đồng bộ trong <c>LoadAsync</c>
    /// thay vì tính trong getter — getter bị XAML bind sẽ chạy trên UI thread.
    /// </summary>
    [ObservableProperty] private string launcherType = "Chưa chọn";

    private async Task RefreshLauncherTypeAsync()
    {
        LauncherType = await _launcherDetectionService.DetectLauncherTypeAsync(Current);
    }
}

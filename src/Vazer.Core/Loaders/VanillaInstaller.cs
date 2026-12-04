using System.IO;
using System.Net.Http;
using System.Threading;
using CmlLib.Core;
using CmlLib.Core.Installers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Vazer.Core.Loaders;

/// <summary>
/// Vanilla (không loader): cài Minecraft qua CmlLib vào game root dùng chung
/// ({RootPath}/instances) — giữ nguyên hành vi hiện tại của InstanceManager.
/// </summary>
public sealed class VanillaInstaller : ILoaderInstaller
{
    private readonly MinecraftLauncher _launcher;
    private readonly ILogger<VanillaInstaller> _logger;

    public string LoaderType => "vanilla";

    public bool SupportsVersion(string mcVersion) => !string.IsNullOrWhiteSpace(mcVersion);

    public VanillaInstaller(IOptions<MinecraftOptions> options, ILogger<VanillaInstaller> logger)
    {
        _logger = logger;
        var root = Path.Combine(options.Value.RootPath, "instances");
        _launcher = new MinecraftLauncher(new MinecraftPath(root));
    }

    public async Task InstallAsync(
        string instancePath,
        string mcVersion,
        string? loaderVersion,
        IProgress<InstallerProgress>? progress,
        CancellationToken ct)
    {
        progress?.Report(new InstallerProgress
        {
            Stage = InstallerStage.Preparing,
            Percent = -1,
            Message = $"Chuẩn bị cài Minecraft {mcVersion}..."
        });

        Directory.CreateDirectory(instancePath);

        // fileProgress chỉ ghi log: thanh tiến trình do byteProgress điều khiển để không
        // hai nguồn cùng tranh nhau cập nhật phần trăm (đợt 23, mục 1).
        var fileProgress = new Progress<InstallerProgressChangedEventArgs>(e =>
            _logger.LogDebug("Tải {Name} ({Done}/{Total})", e.Name, e.ProgressedTasks, e.TotalTasks));

        // Tiến trình theo BYTE — Master chốt Q11: đo byte, không đo số file.
        // TotalBytes = 0 ở một số giai đoạn (vd chuẩn bị) → Percent = -1 để UI hiện vô định.
        var byteProgress = new Progress<CmlLib.Core.ByteProgress>(e =>
        {
            if (e.TotalBytes <= 0) return;

            var percent = (double)e.ProgressedBytes / e.TotalBytes * 100.0;
            progress?.Report(new InstallerProgress
            {
                Stage = InstallerStage.Downloading,
                Percent = Math.Clamp(percent, 0, 100),
                Message = $"Đang tải {Mb(e.ProgressedBytes)} / {Mb(e.TotalBytes)}"
            });
        });

        progress?.Report(new InstallerProgress
        {
            Stage = InstallerStage.Downloading,
            Percent = -1,
            Message = $"Đang tải Minecraft {mcVersion}..."
        });

        // GỐC LỖI "not responding" (đo 2026-12-04: UI đóng băng 301/307 giây):
        // CmlLib.InstallAsync chạy phần lớn công việc đồng bộ trên luồng gọi. Gọi thẳng từ
        // UI thread sẽ chặn cửa sổ. Chạy trên thread pool; hai Progress<T> ở trên được tạo
        // trên UI thread nên callback vẫn marshal về UI an toàn.
        await Task.Run(() => _launcher.InstallAsync(mcVersion, fileProgress, byteProgress, ct), ct);

        progress?.Report(new InstallerProgress
        {
            Stage = InstallerStage.Done,
            Percent = 100,
            Message = "Hoàn tất cài đặt"
        });
        _logger.LogInformation("Installed vanilla {Version}", mcVersion);
    }

    private static string Mb(long bytes) => $"{bytes / 1024.0 / 1024.0:F1} MB";
}

using System.IO;
using System.Threading.Tasks;
using Vazer.Core.Abstractions;
using Vazer.Core.Instances.LauncherDetection;

namespace Vaz.WinUI.Services;

/// <summary>
/// Service để phát hiện loại launcher/loader của instance.
/// Chỉ có API bất đồng bộ: bản đồng bộ cũ dùng <c>task.Wait()</c> và bị gọi từ
/// property bind trong XAML, tức là chạy trên UI thread và có thể làm treo giao diện.
/// </summary>
public interface ILauncherDetectionService
{
    Task<string> DetectLauncherTypeAsync(MinecraftInstance? instance);
}

public sealed class LauncherDetectionService : ILauncherDetectionService
{
    private readonly LauncherDetectionOrchestrator _orchestrator;

    public LauncherDetectionService()
    {
        var detectors = new ILauncherDetector[]
        {
            new FabricDetector(),
            new ForgeDetector(),
            new NeoForgeDetector()
        };
        _orchestrator = new LauncherDetectionOrchestrator(detectors);
    }

    public async Task<string> DetectLauncherTypeAsync(MinecraftInstance? instance)
    {
        if (instance == null) return "Chưa chọn";

        if (!string.IsNullOrEmpty(instance.LoaderType))
        {
            return DescribeLoader(instance.LoaderType);
        }

        // Fallback: quét thư mục instance khi metadata không ghi loader.
        if (!string.IsNullOrEmpty(instance.Path) && Directory.Exists(instance.Path))
        {
            var type = await _orchestrator.DetectAsync(instance.Path);
            return type switch
            {
                LauncherType.Fabric => "Fabric Loader",
                LauncherType.Forge => "Minecraft Forge",
                LauncherType.NeoForge => "NeoForge",
                LauncherType.Quilt => "Quilt Loader",
                LauncherType.Vanilla => "Vanilla (Gốc)",
                _ => "Standard Instance"
            };
        }

        return "Standard Instance";
    }

    private static string DescribeLoader(string loaderType)
    {
        var lt = loaderType.ToLowerInvariant();
        return lt switch
        {
            "fabric" => "Fabric Loader",
            "forge" => "Minecraft Forge",
            "neoforge" => "NeoForge",
            "quilt" => "Quilt Loader",
            "vanilla" => "Vanilla (Gốc)",
            _ => char.ToUpperInvariant(lt[0]) + lt.Substring(1)
        };
    }
}

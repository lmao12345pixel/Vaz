using System.IO;
using System.Threading.Tasks;

namespace Vazer.Core.Instances.LauncherDetection;

public sealed class ForgeDetector : ILauncherDetector
{
    public Task<LauncherType> DetectAsync(string instancePath)
    {
        if (string.IsNullOrEmpty(instancePath) || !Directory.Exists(instancePath))
        {
            return Task.FromResult(LauncherType.Unknown);
        }

        // Check for common Forge markers
        string forgeJson = Path.Combine(instancePath, "forge.json");
        string dotForge = Path.Combine(instancePath, ".forge");

        if (File.Exists(forgeJson) || Directory.Exists(dotForge))
        {
            return Task.FromResult(LauncherType.Forge);
        }

        // Check for forge files pattern
        var files = Directory.GetFiles(instancePath, "forge-*.json", SearchOption.TopDirectoryOnly);
        if (files.Length > 0)
        {
            return Task.FromResult(LauncherType.Forge);
        }

        return Task.FromResult(LauncherType.Unknown);
    }
}

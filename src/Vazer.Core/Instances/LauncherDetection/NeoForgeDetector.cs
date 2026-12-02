using System.IO;
using System.Threading.Tasks;

namespace Vazer.Core.Instances.LauncherDetection;

public sealed class NeoForgeDetector : ILauncherDetector
{
    public Task<LauncherType> DetectAsync(string instancePath)
    {
        if (string.IsNullOrEmpty(instancePath) || !Directory.Exists(instancePath))
        {
            return Task.FromResult(LauncherType.Unknown);
        }

        string neoForgeJson = Path.Combine(instancePath, "neoforge.json");
        string modsToml = Path.Combine(instancePath, "mods.toml");

        if (File.Exists(neoForgeJson) || File.Exists(modsToml))
        {
            return Task.FromResult(LauncherType.NeoForge);
        }

        var files = Directory.GetFiles(instancePath, "neoforge-*.json", SearchOption.TopDirectoryOnly);
        if (files.Length > 0)
        {
            return Task.FromResult(LauncherType.NeoForge);
        }

        return Task.FromResult(LauncherType.Unknown);
    }
}

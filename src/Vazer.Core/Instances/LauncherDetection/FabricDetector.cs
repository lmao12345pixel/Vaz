using System.IO;
using System.Threading.Tasks;

namespace Vazer.Core.Instances.LauncherDetection;

public sealed class FabricDetector : ILauncherDetector
{
    public Task<LauncherType> DetectAsync(string instancePath)
    {
        if (string.IsNullOrEmpty(instancePath) || !Directory.Exists(instancePath))
        {
            return Task.FromResult(LauncherType.Unknown);
        }

        // Check for common Fabric artifacts in the instance directory
        string fabricJson = Path.Combine(instancePath, "fabric.mod.json");
        string dotFabric = Path.Combine(instancePath, ".fabric");

        if (File.Exists(fabricJson) || Directory.Exists(dotFabric))
        {
            return Task.FromResult(LauncherType.Fabric);
        }

        return Task.FromResult(LauncherType.Unknown);
    }
}

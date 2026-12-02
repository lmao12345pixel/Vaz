using System.Threading.Tasks;

namespace Vazer.Core.Instances.LauncherDetection;

public interface ILauncherDetector
{
    Task<LauncherType> DetectAsync(string instancePath);
}

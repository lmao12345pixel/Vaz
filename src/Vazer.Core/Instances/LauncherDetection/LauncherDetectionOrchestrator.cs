using System.Collections.Generic;
using System.Threading.Tasks;

namespace Vazer.Core.Instances.LauncherDetection;

public interface ILauncherDetectionOrchestrator
{
    Task<LauncherType> DetectAsync(string instancePath);
}

public sealed class LauncherDetectionOrchestrator : ILauncherDetectionOrchestrator
{
    private readonly IEnumerable<ILauncherDetector> _detectors;

    public LauncherDetectionOrchestrator(IEnumerable<ILauncherDetector> detectors)
    {
        _detectors = detectors;
    }

    public async Task<LauncherType> DetectAsync(string instancePath)
    {
        foreach (var detector in _detectors)
        {
            var type = await detector.DetectAsync(instancePath);
            if (type != LauncherType.Unknown)
            {
                return type;
            }
        }

        return LauncherType.Vanilla;
    }
}

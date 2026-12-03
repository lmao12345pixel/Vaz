using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CmlLib.Core;
using CmlLib.Core.ModLoaders.FabricMC;
using CmlLib.Core.ModLoaders.QuiltMC;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Vazer.Core.Abstractions;
using Vazer.Core.Json;

namespace Vazer.Core.Instances;

/// <summary>
/// Instance manager using CmlLib.Core for vanilla/Fabric installation and
/// <see cref="Loaders.INeoForgeInstaller"/> for NeoForge
/// (CmlLib.Core 4.0.6 is the latest release and lacks NeoForge support).
/// </summary>
public sealed class InstanceManager : IInstanceManager
{
    private readonly ILogger<InstanceManager> _logger;
    private readonly MinecraftOptions _options;
    private readonly IOptions<MinecraftOptions> _optionsAccessor;
    private readonly MinecraftLauncher _launcher;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly Loaders.INeoForgeInstaller? _neoForgeInstaller;
    private readonly Loaders.ForgeInstaller? _forgeInstaller;

    public InstanceManager(
        ILogger<InstanceManager> logger,
        IOptions<MinecraftOptions> options,
        IHttpClientFactory httpClientFactory,
        MinecraftLauncher launcher,
        Loaders.INeoForgeInstaller? neoForgeInstaller = null,
        Loaders.ForgeInstaller? forgeInstaller = null)
    {
        _logger = logger;
        _options = options.Value;
        _optionsAccessor = options;
        _httpClientFactory = httpClientFactory;
        _neoForgeInstaller = neoForgeInstaller;
        _forgeInstaller = forgeInstaller;
        _launcher = launcher;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<MinecraftInstance>> ListAsync(CancellationToken ct = default)
    {
        var instancesDir = Path.Combine(_options.RootPath, "instances");
        if (!Directory.Exists(instancesDir))
        {
            return Array.Empty<MinecraftInstance>();
        }

        var dirs = Directory.GetDirectories(instancesDir);
        
        // For small numbers, sequential is faster (avoids thread pool overhead)
        if (dirs.Length <= 20)
        {
            return await ListSequentialAsync(dirs, ct);
        }

        // Parallel for larger collections - reduces latency when many instances
        return await ListParallelAsync(dirs, ct);
    }

    private async Task<IReadOnlyList<MinecraftInstance>> ListSequentialAsync(string[] dirs, CancellationToken ct)
    {
        var results = new List<MinecraftInstance>(dirs.Length);
        
        foreach (var dir in dirs)
        {
            ct.ThrowIfCancellationRequested();
            
            var metaPath = Path.Combine(dir, "instance.json");
            if (File.Exists(metaPath))
            {
                try
                {
                    var json = await File.ReadAllTextAsync(metaPath, ct);
                    var instance = JsonSerializer.Deserialize(json, VazJsonContext.CamelCase.MinecraftInstance);
                    if (instance != null)
                    {
                        results.Add(instance);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to parse instance meta: {Path}", metaPath);
                }
            }
        }

        return results.OrderByDescending(i => i.LastPlayedAt ?? i.CreatedAt).ToList().AsReadOnly();
    }

    private async Task<IReadOnlyList<MinecraftInstance>> ListParallelAsync(string[] dirs, CancellationToken ct)
    {
        var results = new ConcurrentBag<MinecraftInstance>();
        var options = new ParallelOptions
        {
            CancellationToken = ct,
            MaxDegreeOfParallelism = Environment.ProcessorCount
        };

        await Parallel.ForEachAsync(dirs, options, async (dir, token) =>
        {
            var metaPath = Path.Combine(dir, "instance.json");
            if (File.Exists(metaPath))
            {
                try
                {
                    var json = await File.ReadAllTextAsync(metaPath, token);
                    var instance = JsonSerializer.Deserialize(json, VazJsonContext.CamelCase.MinecraftInstance);
                    if (instance != null)
                    {
                        results.Add(instance);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to parse instance meta: {Path}", metaPath);
                }
            }
        });

        return results.OrderByDescending(i => i.LastPlayedAt ?? i.CreatedAt).ToList().AsReadOnly();
    }

    /// <inheritdoc />
    public async Task<MinecraftInstance?> GetAsync(string id, CancellationToken ct = default)
    {
        var metaPath = Path.Combine(_options.RootPath, "instances", id, "instance.json");
        if (!File.Exists(metaPath)) return null;

        try
        {
            var json = await File.ReadAllTextAsync(metaPath, ct);
            return JsonSerializer.Deserialize(json, VazJsonContext.CamelCase.MinecraftInstance);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to read instance {Id}", id);
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<MinecraftInstance> CreateVanillaAsync(string name, string minecraftVersion, CancellationToken ct = default)
    {
        var id = SanitizeId(name);
        var instancePath = Path.Combine(_options.RootPath, "instances", id);
        Directory.CreateDirectory(instancePath);

        _logger.LogInformation("Installing vanilla {Version} for instance {Id}", minecraftVersion, id);

        // Install vanilla version via CmlLib
        await _launcher.InstallAsync(minecraftVersion, ct);

        var instance = new MinecraftInstance
        {
            Id = id,
            Name = name,
            MinecraftVersion = minecraftVersion,
            LoaderType = "vanilla",
            LoaderVersion = null,
            LaunchVersionName = minecraftVersion,
            Path = instancePath,
            IconPath = null,
            CreatedAt = DateTimeOffset.UtcNow,
            LastPlayedAt = null
        };

        await SaveMetaAsync(instance, ct);
        _logger.LogInformation("Created vanilla instance {Id}", id);
        return instance;
    }

    /// <inheritdoc />
    public async Task<MinecraftInstance> CreateFabricAsync(string name, string minecraftVersion, string? fabricVersion = null, CancellationToken ct = default)
    {
        var id = SanitizeId(name);
        var instancePath = Path.Combine(_options.RootPath, "instances", id);
        Directory.CreateDirectory(instancePath);

        _logger.LogInformation("Installing Fabric {FabricVersion} for MC {MCVersion} on instance {Id}", fabricVersion ?? "latest", minecraftVersion, id);

        // Get Fabric loaders for this version
        var httpClient = _httpClientFactory.CreateClient();
        var fabricInstaller = new FabricInstaller(httpClient);
        var loaders = await fabricInstaller.GetLoaders(minecraftVersion);

        var targetLoader = fabricVersion != null
            ? loaders.FirstOrDefault(l => l.Version == fabricVersion)
            : loaders.FirstOrDefault(l => l.Stable) ?? loaders.FirstOrDefault();

        if (targetLoader == null)
        {
            throw new InvalidOperationException($"No Fabric loader found for Minecraft {minecraftVersion}");
        }

        // Install Fabric
        var loaderVersion = RequireLoaderVersion(targetLoader.Version, minecraftVersion);
        var versionName = await fabricInstaller.Install(minecraftVersion, loaderVersion, new MinecraftPath(instancePath));

        var instance = new MinecraftInstance
        {
            Id = id,
            Name = name,
            MinecraftVersion = minecraftVersion,
            LoaderType = "fabric",
            LoaderVersion = loaderVersion,
            LaunchVersionName = versionName,
            Path = instancePath,
            IconPath = null,
            CreatedAt = DateTimeOffset.UtcNow,
            LastPlayedAt = null
        };

        await SaveMetaAsync(instance, ct);
        _logger.LogInformation("Created Fabric instance {Id} with version {VersionName}", id, versionName);
        return instance;
    }

    /// <inheritdoc />
    public async Task<MinecraftInstance> CreateQuiltAsync(string name, string minecraftVersion, string? quiltVersion = null, CancellationToken ct = default)
    {
        var id = SanitizeId(name);
        var instancePath = Path.Combine(_options.RootPath, "instances", id);
        Directory.CreateDirectory(instancePath);

        _logger.LogInformation("Installing Quilt {QuiltVersion} for MC {MCVersion} on instance {Id}", quiltVersion ?? "latest", minecraftVersion, id);

        var httpClient = _httpClientFactory.CreateClient();
        var quiltInstaller = new QuiltInstaller(httpClient);
        var loaders = await quiltInstaller.GetLoaders(minecraftVersion);

        var targetLoader = quiltVersion != null
            ? loaders.FirstOrDefault(l => l.Version == quiltVersion)
            : loaders.FirstOrDefault(l => l.Stable) ?? loaders.FirstOrDefault();

        if (targetLoader == null)
        {
            throw new InvalidOperationException($"No Quilt loader found for Minecraft {minecraftVersion}");
        }

        var loaderVersion = RequireLoaderVersion(targetLoader.Version, minecraftVersion);
        var versionName = await quiltInstaller.Install(minecraftVersion, loaderVersion, new MinecraftPath(instancePath));

        var instance = new MinecraftInstance
        {
            Id = id,
            Name = name,
            MinecraftVersion = minecraftVersion,
            LoaderType = "quilt",
            LoaderVersion = loaderVersion,
            LaunchVersionName = versionName,
            Path = instancePath,
            IconPath = null,
            CreatedAt = DateTimeOffset.UtcNow,
            LastPlayedAt = null
        };

        await SaveMetaAsync(instance, ct);
        _logger.LogInformation("Created Quilt instance {Id} with version {VersionName}", id, versionName);
        return instance;
    }

    /// <inheritdoc />
    public async Task<MinecraftInstance> CreateNeoForgeAsync(string name, string minecraftVersion, string? neoforgeVersion = null, CancellationToken ct = default)
    {
        var svc = _neoForgeInstaller ?? new Loaders.NeoForgeInstaller(
            _httpClientFactory,
            NullLogger<Loaders.NeoForgeInstaller>.Instance,
            _optionsAccessor);

        var id = SanitizeId(name);
        var instancePath = Path.Combine(_options.RootPath, "instances", id);
        Directory.CreateDirectory(instancePath);

        var version = neoforgeVersion ?? await svc.ResolveLatestVersionAsync(minecraftVersion, ct);
        _logger.LogInformation("Installing NeoForge {Version} for MC {MC} on instance {Id}", version, minecraftVersion, id);

        var instance = new MinecraftInstance
        {
            Id = id,
            Name = name,
            MinecraftVersion = minecraftVersion,
            LoaderType = "neoforge",
            LoaderVersion = version,
            Path = instancePath,
            IconPath = null,
            CreatedAt = DateTimeOffset.UtcNow,
            LastPlayedAt = null
        };

        await SaveMetaAsync(instance, ct);
        await svc.InstallAsync(instance, null, ct);

        // NeoForge installer tự đặt tên version (folder versions/neoforge-*),
        // không trả tên về — quét đĩa sau cài để chốt tên version cho launch.
        var launchVersionName = DiscoverVersionName(instancePath);
        if (launchVersionName != null)
        {
            instance = instance with { LaunchVersionName = launchVersionName };
            await SaveMetaAsync(instance, ct);
        }

        _logger.LogInformation("Created NeoForge instance {Id} ({Version})", id, version);
        return instance;
    }

    /// <inheritdoc />
    public async Task<MinecraftInstance> CreateForgeAsync(string name, string minecraftVersion, string? forgeVersion = null, CancellationToken ct = default)
    {
        var svc = _forgeInstaller ?? new Loaders.ForgeInstaller(
            _httpClientFactory,
            NullLogger<Loaders.ForgeInstaller>.Instance,
            _optionsAccessor);

        var id = SanitizeId(name);
        var instancePath = Path.Combine(_options.RootPath, "instances", id);
        Directory.CreateDirectory(instancePath);

        var version = forgeVersion ?? await svc.ResolveLatestVersionAsync(minecraftVersion, ct);
        var fullVersion = version.StartsWith(minecraftVersion + "-", StringComparison.OrdinalIgnoreCase)
            ? version
            : $"{minecraftVersion}-{version}";
        _logger.LogInformation("Installing Forge {Version} for MC {MC} on instance {Id}", fullVersion, minecraftVersion, id);

        var instance = new MinecraftInstance
        {
            Id = id,
            Name = name,
            MinecraftVersion = minecraftVersion,
            LoaderType = "forge",
            LoaderVersion = fullVersion,
            Path = instancePath,
            IconPath = null,
            CreatedAt = DateTimeOffset.UtcNow,
            LastPlayedAt = null
        };

        await SaveMetaAsync(instance, ct);
        await svc.InstallAsync(instancePath, minecraftVersion, fullVersion, null, ct);

        var launchVersionName = DiscoverVersionName(instancePath);
        if (launchVersionName != null)
        {
            instance = instance with { LaunchVersionName = launchVersionName };
            await SaveMetaAsync(instance, ct);
        }

        _logger.LogInformation("Created Forge instance {Id} ({Version})", id, fullVersion);
        return instance;
    }

    /// <inheritdoc />
    public async Task DeleteAsync(string id, bool deleteFiles = false, CancellationToken ct = default)
    {
        var instance = await GetAsync(id, ct);
        if (instance == null) return;

        if (deleteFiles && Directory.Exists(instance.Path))
        {
            Directory.Delete(instance.Path, true);
        }

        var metaPath = Path.Combine(_options.RootPath, "instances", id, "instance.json");
        if (File.Exists(metaPath))
        {
            File.Delete(metaPath);
        }

        _logger.LogInformation("Deleted instance {Id}", id);
    }

    /// <inheritdoc />
    public async Task UpdateLastPlayedAsync(string id, CancellationToken ct = default)
    {
        var instance = await GetAsync(id, ct);
        if (instance == null) return;

        var updated = instance with { LastPlayedAt = DateTimeOffset.UtcNow };
        await SaveMetaAsync(updated, ct);
    }

    private async Task SaveMetaAsync(MinecraftInstance instance, CancellationToken ct)
    {
        var metaPath = Path.Combine(_options.RootPath, "instances", instance.Id, "instance.json");
        var json = JsonSerializer.Serialize(instance, VazJsonContext.CamelCase.MinecraftInstance);
        await File.WriteAllTextAsync(metaPath, json, ct);
    }

    private static string SanitizeId(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var id = string.Join("", name.Select(c => invalid.Contains(c) ? '_' : c));
        return id.ToLowerInvariant();
    }

    /// <summary>
    /// Quét {instancePath}/versions/*/ và trả về tên folder version đầu tiên
    /// có file json cùng tên (tên version CmlLib mà installer tự tạo). Trả về
    /// null nếu không tìm thấy.
    /// </summary>
    internal static string? DiscoverVersionName(string instancePath)
    {
        var versionsDir = Path.Combine(instancePath, "versions");
        if (!Directory.Exists(versionsDir)) return null;

        foreach (var dir in System.IO.Directory.EnumerateDirectories(versionsDir))
        {
            var name = System.IO.Path.GetFileName(dir);
            if (!string.IsNullOrEmpty(name) && File.Exists(System.IO.Path.Combine(dir, name + ".json")))
            {
                return name;
            }
        }
        return null;
    }

    internal static string RequireLoaderVersion(string? loaderVersion, string minecraftVersion)
    {
        if (string.IsNullOrWhiteSpace(loaderVersion))
        {
            throw new InvalidOperationException($"Fabric loader for Minecraft {minecraftVersion} has no version");
        }

        return loaderVersion;
    }
}
using System;
using System.IO;
using System.Net.Http;
using CmlLib.Core;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Vazer.Core.Abstractions;
using Vazer.Core.Auth;
using Vazer.Core.GameOptions;
using Vazer.Core.Http;
using Vazer.Core.Instances;
using Vazer.Core.Java;
using Vazer.Core.Launch;
using Vazer.Core.Loaders;
using Vazer.Core.Loaders.Optifine;
using Vazer.Core.Modpacks;
using Vazer.Core.Modrinth;
using Vazer.Core.Mods;
using Vazer.Core.Packs;
using Vazer.Core.Settings;
using Vazer.Core.Store;
using Vazer.Core.Versions;

namespace Vazer.Core.Extensions;

/// <summary>
/// Extension methods for registering Minecraft launcher services.
/// </summary>
public static class MinecraftServiceCollectionExtensions
{
    /// <summary>
    /// Adds Minecraft launcher services to the DI container.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <param name="configureOptions">Optional options configuration.</param>
    /// <returns>Service collection for chaining.</returns>
    public static IServiceCollection AddMinecraftLauncher(
        this IServiceCollection services,
        Action<MinecraftOptions>? configureOptions = null)
    {
        if (configureOptions != null)
        {
            services.Configure(configureOptions);
        }

        // Memory cache for AdoptiumClient (24h TTL)
        services.AddMemoryCache();

        // Options
        services.AddOptions<MinecraftOptions>()
            .Validate(o => !string.IsNullOrEmpty(o.RootPath), "RootPath is required")
            .Validate(o => o.MsalClientId.Length > 0 || o.OfflineDemoMode, "MsalClientId required unless OfflineDemoMode is true");

        // HTTP clients with timeout
        services.AddHttpClient<MsalAuthProvider>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        services.AddHttpClient<JavaResolver>(client =>
        {
            client.Timeout = TimeSpan.FromMinutes(10);
        });

        // Phase 2 - Modrinth / OptiFine / mod browser.
        // "optifine" phải AllowAutoRedirect = false: adloadx trả HTML chứa link
        // downloadx, không phải redirect. Bật redirect sẽ bypass bước parse.
        // Phase 2 Fix: Add connection pooling for modrinth-api to reduce TCP handshakes
        services.AddHttpClient("modrinth-api", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        })
        .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            PooledConnectionIdleTimeout = TimeSpan.FromMinutes(2),
            MaxConnectionsPerServer = 10,
            EnableMultipleHttp2Connections = true
        });

        services.AddHttpClient("modrinth-download", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(300);
        })
        .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            PooledConnectionIdleTimeout = TimeSpan.FromMinutes(2),
            MaxConnectionsPerServer = 5
        });

        services.AddHttpClient("optifine", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(60);
        })
        .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
        {
            AllowAutoRedirect = false
        });

        // Item 4: downloader dùng chung (gom 4 chỗ download trùng lặp).
        services.AddSingleton<IFileDownloader, FileDownloader>();

        // Core services
        services.AddSingleton<IAccountStore, AccountStore>();
        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<IAuthProvider, OfflineAuthProvider>();
        services.AddSingleton<IAuthProvider, MsalAuthProvider>();
        services.AddSingleton<CompositeAuthProvider>();
        services.AddSingleton<IAdoptiumClient, AdoptiumClient>();
        services.AddSingleton<IJavaVersionMapper, JavaVersionMapper>();
        services.AddSingleton<IJavaResolver, JavaResolver>();
        // Loader installers (Strategy pattern cho IInstanceCreationService).
        // NeoForgeInstaller cũng là INeoForgeInstaller (InstanceManager/MrpackImporter dùng).
        services.AddSingleton<VanillaInstaller>();
        services.AddSingleton<FabricInstaller>();
        services.AddSingleton<QuiltInstaller>();
        services.AddSingleton<NeoForgeInstaller>();
        services.AddSingleton<ForgeInstaller>();
        services.AddSingleton<ILoaderInstaller>(sp => sp.GetRequiredService<VanillaInstaller>());
        services.AddSingleton<ILoaderInstaller>(sp => sp.GetRequiredService<FabricInstaller>());
        services.AddSingleton<ILoaderInstaller>(sp => sp.GetRequiredService<QuiltInstaller>());
        services.AddSingleton<ILoaderInstaller>(sp => sp.GetRequiredService<NeoForgeInstaller>());
        services.AddSingleton<ILoaderInstaller>(sp => sp.GetRequiredService<ForgeInstaller>());
        services.AddSingleton<INeoForgeInstaller>(sp => sp.GetRequiredService<NeoForgeInstaller>());
        services.AddSingleton<IInstanceCreationService, InstanceCreationService>();
        services.AddSingleton<LoaderInstallerRegistry>(sp =>
        {
            var registry = new LoaderInstallerRegistry();
            registry.Register("neoforge", sp.GetRequiredService<NeoForgeInstaller>());
            registry.Register("forge", sp.GetRequiredService<ForgeInstaller>());
            return registry;
        });
        // Phase B: CreateInstanceViewModel cần IMinecraftVersionService (fetch Mojang/Fabric/Quilt/NeoForge metadata).
        services.AddSingleton<IMinecraftVersionService, MinecraftVersionService>();
        services.AddSingleton<IInstanceManager, InstanceManager>();
        services.AddSingleton<IInstanceMigrationService, InstanceMigrationService>();
        services.AddSingleton<IVersionManagementService, VersionManagementService>();
        services.AddSingleton<IGameLauncher, CmlGameLauncher>();

        // MinecraftLauncher singleton - shared instance for DI
        services.AddSingleton<MinecraftLauncher>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<MinecraftOptions>>().Value;
            var minecraftPath = new MinecraftPath(Path.Combine(options.RootPath, "instances"));
            return new MinecraftLauncher(minecraftPath);
        });

        // Phase 2 services
        services.AddSingleton<IModrinthClient, ModrinthClient>();
        services.AddSingleton<IModInstallService, ModInstallService>();
        services.AddSingleton<IPackManifestService, PackManifestService>();
        services.AddSingleton<IMrpackImporter, MrpackImporter>();
        services.AddSingleton<IGameOptionsService, GameOptionsService>();
        services.AddSingleton<IOptifineInstallerService>(sp => new OptifineInstallerService(
            sp.GetRequiredService<IHttpClientFactory>(),
            sp.GetRequiredService<IOptions<MinecraftOptions>>(),
            sp.GetRequiredService<ILogger<OptifineInstallerService>>(),
            sp.GetRequiredService<IModrinthClient>()));

        return services;
    }
}
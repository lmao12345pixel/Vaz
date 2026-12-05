using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Vaz.WinUI.Helpers;
using Vaz.WinUI.Services;
using Vaz.WinUI.ViewModels;
using Vaz.WinUI.Views;
using Vazer.Core.Extensions;
using Vazer.Core.Settings;

namespace Vaz.WinUI;

/// <summary>
/// Application entry point. Builds the DI container from Vazer.Core's
/// AddMinecraftLauncher plus UI services/viewmodels.
/// </summary>
public partial class App : Application
{
    /// <summary>Root service provider.</summary>
    public IServiceProvider Services { get; }

    /// <summary>Dispatcher of the UI thread (set in OnLaunched).</summary>
    public static DispatcherQueue Dispatcher { get; private set; } = null!; // Assigned in OnLaunched (WinUI lifecycle)

    /// <summary>Main window instance (set in OnLaunched). Needed for pickers.</summary>
    public static MainWindow MainWindow { get; private set; } = null!; // Assigned in OnLaunched (WinUI lifecycle)

    public App()
    {
        InitializeComponent();

        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .Build();

        var services = new ServiceCollection();

        services.AddLogging();
        services.AddMinecraftLauncher(opt => config.GetSection("Minecraft").Bind(opt));

        // UI services (singletons)
        services.AddSingleton<Vazer.Core.Services.NotificationHistoryStore>();
        services.AddSingleton<ActiveInstanceService>();
        services.AddSingleton<IModrinthSearchService, ModrinthSearchService>();
        services.AddSingleton<IModDownloadManager, ModDownloadManager>();
        services.AddSingleton<INotificationService, NotificationService>();
        services.AddSingleton<GpuTierDetector>();
        services.AddSingleton<JavaCompatibilityNotifier>();
        services.AddSingleton<Vazer.Core.Java.IJavaCompatibilityNotifier>(
            sp => sp.GetRequiredService<JavaCompatibilityNotifier>());
        services.AddSingleton<CoverImageCacheService>();
        services.AddSingleton<ILauncherDetectionService, LauncherDetectionService>();

        // ViewModels
        services.AddSingleton<MainViewModel>();
        services.AddTransient<InstancesViewModel>();
        services.AddTransient<ModBrowserViewModel>();
        services.AddTransient<ModrinthStyleBrowserViewModel>();
        services.AddTransient<ModrinthCatalogViewModel>();
        services.AddTransient<InstanceDetailViewModel>();
        services.AddTransient<AccountViewModel>();
        services.AddTransient<CreateInstanceViewModel>();
        services.AddTransient<SettingsViewModel>();

        // Pages / window
        services.AddTransient<InstancesPage>();
        services.AddTransient<InstanceDetailPage>();
        services.AddTransient<AccountPage>();
        services.AddTransient<SettingsPage>();
        services.AddSingleton<MainWindow>();

        Services = services.BuildServiceProvider();

        // Đợt 21: mọi control/code-behind đọc chung một instance detector (đã detect GPU 1 lần).
        GpuTierDetector.Current = Services.GetRequiredService<GpuTierDetector>();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        UnhandledException += (s, e) =>
        {
            // Ghi log TRƯỚC khi đặt Handled: nếu ghi log hỏng thì crash vẫn phải để lại dấu vết.
            // Trước đây toàn bộ khối nằm trong try/catch rỗng, nên khi ghi log thất bại
            // (thư mục chưa có, file bị khoá) app nuốt crash mà không còn dấu vết nào.
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Vazer");
            var errPath = Path.Combine(dir, "crash.txt");
            var exception = e.Exception;

            try
            {
                Directory.CreateDirectory(dir);

                // Rotate: nếu >1MB, rename thành crash-{timestamp}.txt, giữ tối đa 5 file cũ
                RotateCrashLog(errPath, dir);

                File.AppendAllText(errPath,
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [FATAL] {e.Message}: {exception}\n{exception?.StackTrace}\n\n");
                File.AppendAllText(Path.Combine(dir, "lifecycle.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [FATAL_EXCEPTION] {e.Message}: {exception?.GetType().Name}\n");
            }
            catch (Exception logFailure)
            {
                // Không nuốt im lặng: ghi đường lui ra Debug và %TEMP% để còn manh mối.
                Debug.WriteLine($"[FATAL] {e.Message}: {exception}");
                Debug.WriteLine($"[FATAL] Không ghi được crash.txt: {logFailure}");
                TryWriteFallbackCrashLog(e.Message, exception, logFailure);
            }

            e.Handled = true;
        };

        AppDomain.CurrentDomain.ProcessExit += (s, e) =>
        {
            try
            {
                var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Vazer");
                File.AppendAllText(Path.Combine(dir, "lifecycle.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [LIFECYCLE] ProcessExit (ExitCode={Environment.ExitCode})\n");
            }
            catch { }
        };

        try
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Vazer");
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "lifecycle.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [LIFECYCLE] App OnLaunched\n");
        }
        catch { }

        // P2.1b Approach 2: window hiện NGAY với default state, RỜI sau đó load settings async.
        // Không block UI thread; không chờ settings load để Activate.
        var window = Services.GetRequiredService<MainWindow>();
        MainWindow = window;
        window.Closed += (s, e) =>
        {
            try
            {
                var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Vazer");
                File.AppendAllText(Path.Combine(dir, "lifecycle.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [LIFECYCLE] MainWindow Closed\n");
            }
            catch { }
        };
        window.Activate();
        Dispatcher = DispatcherQueue.GetForCurrentThread();

        // Fire-and-forget: load settings + áp vào UI sau khi window đã hiện.
        // Safe because LoadAndApplySettingsAsync has try/catch fail-safe (app không crash).
        _ = LoadAndApplySettingsAsync();
    }

    /// <summary>
    /// P2.1b Approach 2: async load settings và áp UI sau khi window đã Activate.
    /// Load vào UI thread (không ConfigureAwait(false)) để gọi thực thi UI trực tiếp.
    /// </summary>
    private async Task LoadAndApplySettingsAsync()
    {
        try
        {
            var settingsService = Services.GetRequiredService<ISettingsService>();

            // Subscribe BEFORE loading: bỏ qua lần phát SettingsChanged do chính LoadAsync này sinh ra
            // (nếu không, settings được áp 2 lần: một từ lõi ở thread nền, một ở đây).
            var initialLoad = true;
            settingsService.SettingsChanged += ApplySettingsToWindow;

            var globalSettings = await settingsService.LoadAsync();

            // Chuyển theme/accent/reduce-motion từ file settings sang hiện tại.
            AppThemeManager.Initialize(globalSettings);

            // Lấy window hiện tại (có thể chưa Activate nếu chưa khỏi hằng) và áp settings.
            var window = MainWindow;
            if (window != null)
            {
                // Gắn shell theme nếu chưa gắn (có thể đã ở OnLaunched từ AttachShell)
                AppThemeManager.AttachShell((FrameworkElement)window.Content);
                window.ApplySettings(globalSettings);
            }
            initialLoad = false;

            // Initialize notifications (fire-and-forget)
            _ = Services.GetRequiredService<INotificationService>().InitializeAsync();

            void ApplySettingsToWindow(GlobalSettings s)
            {
                if (initialLoad)
                {
                    return;
                }

                // Lõi đọc/ghi settings trên thread nền và phát event từ chính thread đó. Áp UI
                // phải nằm trên UI thread, nếu không WinUI ném COMException 0x8001010E.
                var target = MainWindow;
                if (target == null)
                {
                    return;
                }

                if (Dispatcher is { } dispatcher && !dispatcher.HasThreadAccess)
                {
                    dispatcher.TryEnqueue(() => target.ApplySettings(s));
                    return;
                }

                target.ApplySettings(s);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"LoadAndApplySettingsAsync failed: {ex}");
            // Fail-safe: app dùng default settings, không crash.
        }
    }

    /// <summary>Rotate crash.txt khi >1MB. Giữ tối đa 5 file backup.</summary>
    /// <summary>
    /// Đường lui khi không ghi được crash.txt (ổ khoá, quyền, đĩa đầy).
    /// Không ném lỗi ra ngoài: hàm này chạy trong chính bộ xử lý lỗi toàn cục.
    /// </summary>
    private static void TryWriteFallbackCrashLog(string message, Exception? exception, Exception logFailure)
    {
        try
        {
            var fallbackPath = Path.Combine(Path.GetTempPath(), "vazer-crash-fallback.log");
            File.AppendAllText(fallbackPath,
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [FATAL] {message}: {exception}\n{exception?.StackTrace}\n" +
                $"--- Không ghi được crash.txt: {logFailure}\n\n");
            Debug.WriteLine($"[FATAL] Đã ghi đường lui vào {fallbackPath}");
        }
        catch (Exception fallbackFailure)
        {
            // Cùng đường thì thôi, nhưng vẫn phải phát ra Debug để còn thấy khi chạy debugger.
            Debug.WriteLine($"[FATAL] Không ghi được cả đường lui: {fallbackFailure}");
        }
    }

    private static void RotateCrashLog(string currentPath, string dir)
    {
        const long maxSize = 1_000_000; // 1MB
        const int maxBackups = 5;

        try
        {
            if (!File.Exists(currentPath)) return;
            var info = new FileInfo(currentPath);
            if (info.Length <= maxSize) return;

            // Rename current → crash-{timestamp}.txt
            var timestamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            var backupPath = Path.Combine(dir, $"crash-{timestamp}.txt");
            File.Move(currentPath, backupPath);

            // Xoá backup cũ nhất nếu >5
            var backups = Directory.GetFiles(dir, "crash-*.txt")
                .OrderByDescending(f => f)
                .Skip(maxBackups)
                .ToArray();
            foreach (var old in backups)
            {
                try { File.Delete(old); } catch { }
            }
        }
        catch { }
    }
}

using System.Diagnostics;
using System.Drawing.Imaging;
using System.Text;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Capturing;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;

namespace Vaz.UiTests;

/// <summary>
/// Khởi chạy ứng dụng thật (Vaz.WinUI.exe) một lần cho cả bộ smoke test,
/// chụp ảnh từng bước vào docs/evidence/ui-smoke/&lt;timestamp&gt;/ và sinh index.html.
/// </summary>
public sealed class UiSmokeFixture : IDisposable
{
    private readonly List<(string File, string Title)> _shots = new();
    private readonly long _crashLogLengthBefore;
    private int _shotIndex;

    public Application App { get; }
    public UIA3Automation Automation { get; }
    public Window Window { get; }
    public string EvidenceDir { get; }
    public string ExePath { get; }

    public UiSmokeFixture()
    {
        ExePath = LocateExe();
        var repoRoot = FindRepoRoot();
        EvidenceDir = Path.Combine(repoRoot, "docs", "evidence", "ui-smoke",
            DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(EvidenceDir);

        KillRunningInstances();
        _crashLogLengthBefore = CrashLogLength();

        App = Application.Launch(ExePath);
        Automation = new UIA3Automation();

        var window = App.GetMainWindow(Automation, TimeSpan.FromSeconds(45))
            ?? throw new InvalidOperationException(
                $"Không tìm thấy cửa sổ chính sau 45 giây. Tiến trình còn sống: {!App.HasExited}. " +
                $"Xem {Path.Combine(EvidenceDir, "launch-error.txt")}.");

        Window = window;
        WaitUntilResponsive();
    }

    /// <summary>
    /// Đợi cửa sổ trả lời được: đọc thuộc tính UIA lặp lại, nếu không lỗi là UI thread còn sống.
    /// (FlaUI 5.0.0 không có WaitUntilResponding trên Window.)
    /// </summary>
    public void WaitUntilResponsive(TimeSpan? timeout = null)
    {
        var deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(20));
        Exception? last = null;
        do
        {
            try
            {
                _ = Window.Properties.Name.ValueOrDefault;
                return;
            }
            catch (Exception ex)
            {
                last = ex;
                Thread.Sleep(250);
            }
        } while (DateTime.UtcNow < deadline);

        throw new InvalidOperationException(
            "Cửa sổ chính không trả lời UIA trong thời gian chờ — UI thread có thể đang bị chặn.", last);
    }

    // ---------- tiện ích cho test ----------

    /// <summary>
    /// Chụp ảnh cửa sổ hiện tại, lưu vào thư mục evidence.
    /// Phải đưa cửa sổ lên trước: FlaUI chụp theo vùng màn hình, cửa sổ bị che sẽ ra ảnh của app khác.
    /// </summary>
    public string Shot(string title, string slug)
    {
        _shotIndex++;
        var file = $"{_shotIndex:00}-{slug}.png";
        var path = Path.Combine(EvidenceDir, file);

        try
        {
            BringToFront();
            using var image = FlaUI.Core.Capturing.Capture.Element(Window);
            image.Bitmap.Save(path, ImageFormat.Png);
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(EvidenceDir, $"{_shotIndex:00}-{slug}-capture-error.txt"), ex.ToString());
        }

        _shots.Add((file, title));
        return path;
    }

    /// <summary>Đưa cửa sổ app lên trước và bỏ thu nhỏ, để ảnh chụp đúng app.</summary>
    public void BringToFront()
    {
        try
        {
            var windowPattern = Window.Patterns.Window.PatternOrDefault;
            windowPattern?.SetWindowVisualState(WindowVisualState.Normal);
        }
        catch
        {
            // không phải cửa sổ chuẩn — vẫn thử focus
        }

        try { Window.Focus(); } catch { }
        try { Window.SetForeground(); } catch { }
        Thread.Sleep(250);
    }

    /// <summary>Tìm phần tử theo tên hiển thị (Name của UIA).</summary>
    public AutomationElement? FindByName(string name, TimeSpan? timeout = null)
    {
        var deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(10));
        do
        {
            var found = Window.FindFirstDescendant(cf => cf.ByName(name));
            if (found is not null && !found.IsOffscreen) return found;
            Thread.Sleep(200);
        } while (DateTime.UtcNow < deadline);

        return Window.FindFirstDescendant(cf => cf.ByName(name));
    }

    public AutomationElement RequireByName(string name, string screenLabel, TimeSpan? timeout = null)
    {
        var element = FindByName(name, timeout);
        if (element is null)
        {
            Shot($"{screenLabel} — KHÔNG tìm thấy: {name}", $"fail-{Slug(screenLabel)}");
            throw new Xunit.Sdk.XunitException(
                $"Màn hình '{screenLabel}': không tìm thấy phần tử tên '{name}'. " +
                $"Ảnh và danh sách phần tử: {EvidenceDir}");
        }

        return element;
    }

    /// <summary>Bấm một mục điều hướng bên trái (Instances / Accounts / Settings).</summary>
    public void ClickNav(string label)
    {
        var item = RequireByName(label, "điều hướng");
        try
        {
            var selection = item.Patterns.SelectionItem.PatternOrDefault;
            if (selection is not null) { selection.Select(); return; }
        }
        catch
        {
            // rơi xuống click chuột
        }

        item.Click();
    }

    /// <summary>Đợi tới khi một phần tử theo tên không còn hiển thị (dùng để biết đã chuyển trang).</summary>
    public void WaitUntilGone(string name, TimeSpan timeout, string failureMessage)
    {
        var deadline = DateTime.UtcNow + timeout;
        do
        {
            var found = Window.FindFirstDescendant(cf => cf.ByName(name));
            if (found is null || found.IsOffscreen) return;
            Thread.Sleep(300);
        } while (DateTime.UtcNow < deadline);

        Shot($"KHÔNG chuyển trang — vẫn thấy: {name}", "fail-navigation");
        throw new Xunit.Sdk.XunitException(failureMessage + $" Ảnh: {EvidenceDir}");
    }

    /// <summary>Dừng một chút để animation/binding kịp hoàn tất.</summary>
    public static void Settle(int ms = 700) => Thread.Sleep(ms);

    /// <summary>Đọc phần crash.txt phát sinh trong lúc chạy test.</summary>
    public string ReadNewCrashLog()
    {
        var path = CrashLogPath();
        if (!File.Exists(path)) return string.Empty;
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        if (stream.Length <= _crashLogLengthBefore) return string.Empty;
        stream.Seek(_crashLogLengthBefore, SeekOrigin.Begin);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    // ---------- hạ tầng ----------

    private static string CrashLogPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Vazer", "crash.txt");

    private static long CrashLogLength()
    {
        var path = CrashLogPath();
        return File.Exists(path) ? new FileInfo(path).Length : 0;
    }

    private static void KillRunningInstances()
    {
        foreach (var process in Process.GetProcessesByName("Vaz.WinUI"))
        {
            try
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit(5000);
            }
            catch
            {
                // tiến trình đã thoát hoặc không đủ quyền — bỏ qua
            }
        }
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Vaz.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName
               ?? throw new InvalidOperationException("Không tìm thấy Vaz.sln từ " + AppContext.BaseDirectory);
    }

    private static string LocateExe()
    {
        var root = FindRepoRoot();
        var candidate = Path.Combine(root, "src", "Vaz.WinUI", "bin", "x64", "Debug",
            "net8.0-windows10.0.26100.0", "win-x64", "Vaz.WinUI.exe");
        if (File.Exists(candidate)) return candidate;

        throw new FileNotFoundException(
            "Chưa build bản Debug của app. Chạy trước: dotnet build Vaz.sln -c Debug. Đã tìm: " + candidate);
    }

    private static string Slug(string text)
    {
        var sb = new StringBuilder();
        foreach (var ch in text)
        {
            if (char.IsLetterOrDigit(ch)) sb.Append(char.ToLowerInvariant(ch));
            else if (ch is ' ' or '-' or '_') sb.Append('-');
        }

        var slug = sb.ToString().Trim('-');
        while (slug.Contains("--")) slug = slug.Replace("--", "-");
        return slug.Length > 60 ? slug[..60] : slug;
    }

    private void WriteIndexHtml()
    {
        var html = new StringBuilder();
        html.AppendLine("<!DOCTYPE html><html lang=\"vi\"><head><meta charset=\"utf-8\">");
        html.AppendLine("<title>Vaz UI smoke — " + Path.GetFileName(EvidenceDir) + "</title>");
        html.AppendLine("""
            <style>
            body{font-family:Segoe UI,sans-serif;background:#14161a;color:#e8eaed;margin:0;padding:32px}
            h1{font-size:22px;font-weight:600;margin:0 0 4px}
            .meta{color:#9aa0a6;font-size:13px;margin-bottom:24px}
            .card{background:#1d2025;border:1px solid #2b2f36;border-radius:10px;margin-bottom:20px;overflow:hidden}
            .cap{padding:10px 14px;font-size:13px;color:#c8ccd1;border-bottom:1px solid #2b2f36}
            img{display:block;width:100%;height:auto}
            </style></head><body>
            """);
        html.AppendLine("<h1>Vaz UI smoke</h1>");
        html.AppendLine($"<div class=\"meta\">Chạy lúc {DateTime.Now:yyyy-MM-dd HH:mm:ss} · exe: {ExePath}</div>");

        foreach (var (file, title) in _shots)
        {
            html.AppendLine("<div class=\"card\">");
            html.AppendLine($"<div class=\"cap\">{title}</div>");
            html.AppendLine($"<img src=\"{file}\" alt=\"{title}\">");
            html.AppendLine("</div>");
        }

        html.AppendLine("</body></html>");
        File.WriteAllText(Path.Combine(EvidenceDir, "index.html"), html.ToString());
    }

    public void Dispose()
    {
        try { WriteIndexHtml(); } catch { /* không được che lỗi test bằng lỗi báo cáo */ }

        try { App.Close(); } catch { }
        try { App.Dispose(); } catch { }
        try { Automation.Dispose(); } catch { }
        KillRunningInstances();
    }
}

[CollectionDefinition("ui-smoke", DisableParallelization = true)]
public sealed class UiSmokeCollection : ICollectionFixture<UiSmokeFixture>
{
}

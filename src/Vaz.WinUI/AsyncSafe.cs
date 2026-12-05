using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace Vaz.WinUI;

/// <summary>
/// Chạy tác vụ bất đồng bộ từ chỗ buộc phải trả về void (event handler của XAML).
///
/// Lý do tồn tại: một <c>async void</c> mà ném exception thì exception thoát khỏi mọi
/// <c>try/catch</c> của người gọi và giết tiến trình. Toàn bộ handler trong project
/// chuyển sang mẫu <c>void Handler(...) =&gt; AsyncSafe.Fire(() =&gt; HandlerAsync(...));</c>
/// để không còn <c>async void</c> nào trong mã nguồn.
/// </summary>
internal static class AsyncSafe
{
    /// <summary>Chạy tác vụ, không chờ. Exception được ghi log thay vì làm sập app.</summary>
    public static void Fire(Func<Task> action) => _ = RunAsync(action);

    private static async Task RunAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            LogHandled(ex);
        }
    }

    /// <summary>
    /// Ghi lại lỗi đã bắt được. Cố ý không ném tiếp: đây là chốt chặn cuối của event handler.
    /// Ghi cả vào Debug (khi chạy debugger) và crash.txt (khi chạy bản phát hành).
    /// </summary>
    private static void LogHandled(Exception ex)
    {
        Debug.WriteLine($"[HANDLED] {ex}");

        try
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Vazer");
            Directory.CreateDirectory(dir);
            File.AppendAllText(
                Path.Combine(dir, "crash.txt"),
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [HANDLED] {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}\n\n");
        }
        catch (Exception logFailure)
        {
            Debug.WriteLine($"[HANDLED] Không ghi được crash.txt: {logFailure}");
        }
    }
}

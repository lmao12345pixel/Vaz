using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Capturing;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;
using Xunit.Sdk;

namespace Vaz.UiTests;

/// <summary>
/// Khởi chạy ứng dụng thật (Vaz.WinUI.exe) một lần cho cả bộ smoke test,
/// chụp ảnh từng bước vào docs/evidence/ui-smoke/&lt;timestamp&gt;/ và sinh index.html.
/// </summary>
public class UiSmokeFixture : IDisposable
{
    private readonly List<(string File, string Title)> _shots = new();
    private readonly long _crashLogLengthBefore;
    private int _shotIndex;

    public Application App { get; }
    public UIA3Automation Automation { get; }
    public Window Window { get; private set; }
    public string EvidenceDir { get; }
    public string ExePath { get; }

    private static int _fixtureCount;

    public UiSmokeFixture()
    {
        ExePath = LocateExe();
        var repoRoot = FindRepoRoot();
        var suffix = _fixtureCount == 0 ? "" : $"-{++_fixtureCount}";
        EvidenceDir = Path.Combine(repoRoot, "docs", "evidence", "ui-smoke",
            DateTime.Now.ToString("yyyyMMdd-HHmmss") + suffix);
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
        CaptureBellRect();

        // Đợt 24.2: app có lúc khởi động ra kích thước sai (630-660px thay vì 700px).
        // Ép lại ngay sau khi launch và ghi log để evidence đáng tin.
        // KHÔNG dời vị trí ở bước này — app còn đang khởi tạo, dời cửa sổ lúc đó làm app tự đóng.
        EnsureWindowSize(1100, 700, allowMove: false);
    }

    /// <summary>Tọa độ nút chuông lưu từ lúc khởi động (cây UIA còn nguyên) — dùng để hồi phục cây.</summary>
    public System.Drawing.Rectangle BellRect { get; private set; }

    private void CaptureBellRect()
    {
        try
        {
            var bell = Window.FindFirstDescendant(cf => cf.ByAutomationId("NotificationBellButton"));
            if (bell is not null) BellRect = bell.BoundingRectangle;
        }
        catch { }
    }

    /// <summary>
    /// Hồi phục cây UIA nếu bị cắt: sau popup/đổi theme/chuyển bước wizard, Window scope
    /// có thể chỉ còn titlebar. Chu kỳ mở+đóng flyout thông báo làm WinUI đăng ký lại cây
    /// (kiểm chứng 2026-12-02: 3 phần tử → 157 phần tử). Không làm gì nếu cây còn sống.
    /// </summary>
    public bool RecoverTree(bool force = false)
    {
        var before = CountWindowButtons();
        var result = RecoverTreeCore(force);
        try
        {
            File.AppendAllText(Path.Combine(EvidenceDir, "recover-diag.txt"),
                $"{DateTime.Now:HH:mm:ss.fff} force={force} before={before} result={result}\n");
        }
        catch { }
        return result;
    }

    private int CountWindowButtons()
    {
        try { return Window.FindAllDescendants(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.Button)).Length; }
        catch { return -1; }
    }

    private bool RecoverTreeCore(bool force)
    {
        if (!force)
        {
            var probe = Window.FindFirstDescendant(cf => cf.ByName("Instances"))
                       ?? Window.FindFirstDescendant(cf => cf.ByName("Settings"))
                       ?? Window.FindFirstDescendant(cf => cf.ByName("Cài đặt"));
            if (probe is not null && !probe.IsOffscreen) return true; // cây còn sống
        }

        if (BellRect.IsEmpty) return false;

        BringToFront();
        var cx = (int)(BellRect.X + BellRect.Width / 2);
        var cy = (int)(BellRect.Y + BellRect.Height / 2);
        FlaUI.Core.Input.Mouse.Click(new System.Drawing.Point(cx, cy));
        Settle(900);
        CloseNotificationFlyout();
        Settle(400);
        return Window.FindFirstDescendant(cf => cf.ByName("Instances")) is not null;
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
    ///
    /// Đợt 24.2: trước khi chụp, ép lại kích thước cửa sổ về 1100x700 và chờ UIA
    /// báo đúng kích thước đó. Lý do: app có lúc chỉ cao 630-660px (đo được ở 3 lần chạy
    /// liên tiếp cùng code) → ảnh bị cắt đáy, không dùng làm bằng chứng được.
    /// </summary>
    public string Shot(string title, string slug)
    {
        _shotIndex++;
        var file = $"{_shotIndex:00}-{slug}.png";
        var path = Path.Combine(EvidenceDir, file);

        try
        {
            BringToFront();
            EnsureWindowSize(1100, 700);
            LogWin32Geometry();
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

    /// <summary>
    /// Ép cửa sổ về đúng kích thước + vị trí và chờ Win32 xác nhận đã đạt, tối đa 3 giây.
    ///
    /// Đợt 24.2: kiểm tra KÍCH THƯỚC thôi chưa đủ. Nguyên nhân thật của ảnh bị cắt đáy là
    /// cửa sổ nằm ở (164,186) trên màn 1366x768, nên ~110px đáy client tràn ra ngoài màn hình
    /// và ảnh chụp thiếu phần đó. Vì vậy phải kiểm tra cả gốc client phải nằm trong màn hình.
    ///
    /// LƯU Ý: chỉ dời cửa sổ khi nó thật sự tràn ra ngoài vùng làm việc. Dời cửa sổ lúc
    /// app vừa khởi động khiến app tự đóng (đo được: vòng lặp MoveWindow quá sớm làm app
    /// thoát sau ~2s). Vì vậy lần gọi đầu chỉ ép kích thước, không dời vị trí.
    /// </summary>
    public string EnsureWindowSize(int width, int height, bool allowMove = true)
    {
        var report = $"requested={width}x{height} move={allowMove}";
        try
        {
            var deadline = DateTime.UtcNow.AddSeconds(3);
            string last = report;

            do
            {
                TryResize(width, height, allowMove);
                Thread.Sleep(200);

                var hwnd = Window.Properties.NativeWindowHandle.ValueOrDefault;
                if (hwnd == IntPtr.Zero) break;

                if (!NativeMethods.GetWindowRect(hwnd, out var frame))
                {
                    last = report + " GetWindowRect failed";
                    continue;
                }

                NativeMethods.GetClientRect(hwnd, out var client);
                var pt = new NativeMethods.POINT { X = 0, Y = 0 };
                NativeMethods.ClientToScreen(hwnd, ref pt);

                int frameW = frame.Right - frame.Left;
                int frameH = frame.Bottom - frame.Top;
                int clientH = client.Bottom - client.Top;

                last = $"frame={frameW}x{frameH} client={client.Right}x{clientH} " +
                        $"clientOrigin={pt.X},{pt.Y}";

                // Đạt khi: đúng kích thước frame, và toàn bộ client nằm trong VÙNG LÀM VIỆC
                // (trừ taskbar) — nếu tràn ra ngoài vùng làm việc thì ảnh chụp sẽ bị cắt.
                var work = GetWorkArea();
                bool sizeOk = frameW == width && frameH == height;
                bool onScreen = pt.X >= work.x && pt.Y >= work.y &&
                                pt.X + client.Right <= work.x + work.w &&
                                pt.Y + clientH <= work.y + work.h;

                if (sizeOk && onScreen)
                {
                    LogWindowSize(report + " " + last + " OK");
                    return last;
                }
            } while (DateTime.UtcNow < deadline);

            LogWindowSize(report + " " + last + " MISMATCH");
            return last;
        }
        catch (Exception ex)
        {
            LogWindowSize(report + " exception=" + ex.GetType().Name);
            return report + " exception=" + ex.GetType().Name;
        }
    }

    private static int ScreenWidth => (int)NativeMethods.GetSystemMetrics(0);
    private static int ScreenHeight => (int)NativeMethods.GetSystemMetrics(1);

    private void TryResize(int width, int height, bool allowMove = true)
    {
        // FlaUI 5.0.0: IWindowPattern không có Move/Resize. Dùng Win32 trực tiếp —
        // MoveWindow đặt cả vị trí lẫn kích thước trong một lệnh.
        //
        // Đợt 24.2: MoveWindow(0,0) tưởng đã đủ, nhưng thực tế cửa sổ vẫn nằm ở (164,186)
        // trên màn 1366x768 → phần đáy client (692px cao) tràn ra ngoài màn hình, ảnh chụp
        // bị cắt. Phải ép vị trí VÀ kích thước, rồi chờ Win32 xác nhận đã đúng.
        //
        // Vị trí đặt theo VÙNG LÀM VIỆC (trừ taskbar), không phải (0,0) — đặt ở (0,0) thì
        // taskbar của Windows đè lên titlebar và đáy cửa sổ, ảnh chụp lại bị bẩn.
        try
        {
            var hwnd = Window.Properties.NativeWindowHandle.ValueOrDefault;
            if (hwnd == IntPtr.Zero) return;

            var (workX, workY, workW, workH) = GetWorkArea();

            // Chỉ dời khi cửa sổ thật sự tràn ra ngoài vùng làm việc.
            bool needsMove = false;
            if (NativeMethods.GetClientRect(hwnd, out var client))
            {
                var pt = new NativeMethods.POINT { X = 0, Y = 0 };
                NativeMethods.ClientToScreen(hwnd, ref pt);
                needsMove = pt.X < workX || pt.Y < workY ||
                            pt.X + client.Right > workX + workW ||
                            pt.Y + client.Bottom > workY + workH;
            }

            if (!allowMove && needsMove)
            {
                // Chỉ đặt kích thước, giữ nguyên vị trí.
                NativeMethods.SetWindowPos(hwnd, IntPtr.Zero, 0, 0, width, height,
                    NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE);
                return;
            }

            int x = workX;
            int y = workY;

            if (allowMove)
            {
                NativeMethods.MoveWindow(hwnd, x, y, width, height, true);
            }
            else
            {
                NativeMethods.SetWindowPos(hwnd, IntPtr.Zero, 0, 0, width, height,
                    NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE);
            }
        }
        catch
        {
            // không phải cửa sổ chuẩn — bỏ qua
        }
    }

    /// <summary>Vùng làm việc của màn hình (trừ taskbar).</summary>
    private (int x, int y, int w, int h) GetWorkArea()
    {
        try
        {
            var hwnd = Window.Properties.NativeWindowHandle.ValueOrDefault;
            var monitor = NativeMethods.MonitorFromWindow(hwnd, 2 /* MONITOR_DEFAULTTONEAREST */);
            if (monitor != IntPtr.Zero)
            {
                var mi = new NativeMethods.MONITORINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.MONITORINFO>() };
                if (NativeMethods.GetMonitorInfo(monitor, ref mi))
                {
                    return (mi.rcWork.Left, mi.rcWork.Top,
                            mi.rcWork.Right - mi.rcWork.Left,
                            mi.rcWork.Bottom - mi.rcWork.Top);
                }
            }
        }
        catch { }

        return (0, 0, ScreenWidth, ScreenHeight);
    }

    private static class NativeMethods
    {
        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
        [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
        public static extern bool MoveWindow(IntPtr hWnd, int x, int y, int nWidth, int nHeight, bool bRepaint);

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        public struct POINT
        {
            public int X, Y;
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
        [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
        [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
        public static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
        [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
        public static extern bool ClientToScreen(IntPtr hWnd, ref POINT lpPoint);

        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_NOMOVE = 0x0002;

        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
        [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter,
            int x, int y, int cx, int cy, uint uFlags);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        public static extern int GetSystemMetrics(int nIndex);

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        public struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public int dwFlags;
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        public static extern IntPtr MonitorFromWindow(IntPtr hwnd, int dwFlags);

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto)]
        [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
        public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);
    }

    private void LogWindowSize(string report)
    {
        try
        {
            File.AppendAllText(Path.Combine(EvidenceDir, "window-size.txt"), $"{DateTime.Now:HH:mm:ss.fff} {report}\n");
        }
        catch { }
    }

    /// <summary>
    /// Ghi lại kích thước thật của cửa sổ theo Win32: frame rect, client rect, và vị trí
    /// client trên màn hình. Dùng để phân biệt "cửa sổ nhỏ" với "ảnh bị cắt".
    /// </summary>
    private void LogWin32Geometry()
    {
        try
        {
            var hwnd = Window.Properties.NativeWindowHandle.ValueOrDefault;
            if (hwnd == IntPtr.Zero) return;

            if (!NativeMethods.GetWindowRect(hwnd, out var frame))
            {
                LogWindowSize("win32 GetWindowRect failed");
                return;
            }

            NativeMethods.GetClientRect(hwnd, out var client);

            var pt = new NativeMethods.POINT { X = 0, Y = 0 };
            NativeMethods.ClientToScreen(hwnd, ref pt);

            LogWindowSize(
                $"win32 frame={frame.Right - frame.Left}x{frame.Bottom - frame.Top} " +
                $"client={client.Right}x{client.Bottom} clientOrigin={pt.X},{pt.Y}");
        }
        catch (Exception ex)
        {
            LogWindowSize("win32 exception=" + ex.GetType().Name);
        }
    }

    /// <summary>
    /// Chụp vùng của một phần tử rồi phóng to (mặc định 3x) để soi chi tiết.
    /// Dùng khi cần xem rõ nét dấu/đường viền mà ảnh toàn cảnh không đủ.
    /// </summary>
    public string ShotZoom(AutomationElement target, string title, string slug, float scale = 3f)
    {
        _shotIndex++;
        var file = $"{_shotIndex:00}-{slug}.png";
        var path = Path.Combine(EvidenceDir, file);

        try
        {
            BringToFront();
            UiSmokeFixture.Settle(250);

            // Capture.Element trả bitmap đúng bằng vùng element, nên không cần cắt.
            // Chỉ phóng to toàn bộ bitmap lên — soi nét dấu, không quan tâm mép.
            using var region = FlaUI.Core.Capturing.Capture.Element(target);
            using var src = region.Bitmap;

            var w = src.Width;
            var h = src.Height;

            using var big = new Bitmap(
                Math.Max(1, (int)(w * scale)),
                Math.Max(1, (int)(h * scale)));

            using (var g = Graphics.FromImage(big))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                g.DrawImage(src, new Rectangle(0, 0, big.Width, big.Height));
            }

            big.Save(path, ImageFormat.Png);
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

    /// <summary>
    /// Lấy lại phần tử cửa sổ chính từ tiến trình. Sau khi flyout/popup WinUI mở rồi đóng,
    /// phần tử Window đã cache có thể trỏ vào cây UIA cũ — tra cứu theo TÊN trả về rỗng dù
    /// app hiển thị bình thường (tra cứu theo AutomationId vẫn chạy). Phải làm mới trước khi
    /// test kế tiếp dùng Window.
    /// </summary>
    public void RefreshWindow()
    {
        var fresh = App.GetMainWindow(Automation, TimeSpan.FromSeconds(10));
        if (fresh is not null) Window = fresh;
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
    public void ClickNav(string label, TimeSpan? timeout = null)
    {
        var item = RequireByName(label, "điều hướng", timeout);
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

    /// <summary>
    /// Đóng flyout thông báo bằng cú bấm chuột ra vùng trống của trang (light-dismiss).
    ///
    /// PHÁT HIỆN THỰC ĐO (probe 2026-12-02): khi flyout thông báo mở, cây UIA của cửa sổ
    /// chính sụp còn ~10 phần tử (popup + nút titlebar) — mọi tra cứu theo TÊN vào nội dung
    /// app trả về rỗng, kể cả nút chuông; Invoke chuông lần 2 KHÔNG đóng flyout. Chỉ cú bấm
    /// chuột ngoài flyout mới đóng được, và cây UIA hồi phục đầy đủ ngay sau đó.
    /// </summary>
    public void CloseNotificationFlyout()
    {
        try
        {
            var rect = Window.BoundingRectangle;
            // vùng trống bên trái trang, tránh đè nav item / thẻ instance
            var x = (int)(rect.X + rect.Width * 0.15);
            var y = (int)(rect.Y + rect.Height * 0.55);
            FlaUI.Core.Input.Mouse.Click(new System.Drawing.Point(x, y));
        }
        catch
        {
            // không click được theo tọa độ — thử phím ESC qua keyboard hook không đáng tin ở đây
        }

        Settle(800);
        RefreshWindow();
    }

    /// <summary>
    /// Chẩn đoán: đếm số phần tử UIA tra cứu được sau mỗi giây (dùng sau khi đổi theme/popup).
    /// Ghi kết quả ra file trong EvidenceDir để đọc sau khi chạy.
    /// </summary>
    public void DiagnoseTreeRecovery(string label, int seconds)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"$[{label}] — bắt đầu {DateTime.Now:HH:mm:ss}");
        for (var i = 1; i <= seconds; i++)
        {
            var comboCount = 0;
            var nameHit = false;
            try
            {
                comboCount = Window.FindAllDescendants(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.ComboBox)).Length;
                var probe = Window.FindFirstDescendant(cf => cf.ByName("Settings"));
                nameHit = probe is not null;
            }
            catch (Exception ex)
            {
                sb.AppendLine($"  t={i}s: EXCEPTION {ex.GetType().Name}");
                Thread.Sleep(1000);
                continue;
            }

            sb.AppendLine($"  t={i}s: combos={comboCount} byName(Settings)={nameHit} descendants={CountDescendants()}");
            Thread.Sleep(1000);
        }

        File.WriteAllText(Path.Combine(EvidenceDir, $"tree-diag-{Slug(label)}.txt"), sb.ToString());
    }

    private int CountDescendants()
    {
        try { return Window.FindAllDescendants(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.Button)).Length; }
        catch { return -1; }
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
[TestCaseOrderer("Vaz.UiTests.UiTestOrderer", "Vaz.UiTests")]
public sealed class UiSmokeCollection : ICollectionFixture<UiSmokeFixture>
{
}

[CollectionDefinition("ui-alone", DisableParallelization = true)]
public sealed class UiAloneCollection : ICollectionFixture<UiAloneFixture>
{
}

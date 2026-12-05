using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;

namespace Vaz.UiTests;

/// <summary>
/// Walkthrough 6 màn hình chính của Vaz, chạy trên app thật, chụp ảnh theo đúng thứ tự.
///
/// Chạy:  dotnet test tests/Vaz.UiTests/Vaz.UiTests.csproj
/// Ảnh:   docs/evidence/ui-smoke/&lt;timestamp&gt;/index.html
///
/// Cố ý gộp thành MỘT test: thứ tự bước là một phần của kết quả. xUnit không bảo đảm
/// thứ tự giữa các [Fact], nên tách ra sẽ cho gallery lộn xộn và che mất việc
/// "bấm vào instance có thật sự mở trang chi tiết hay không".
///
/// Đây KHÔNG thay thế việc Master nhìn bằng mắt. Nó chỉ trả lời: màn hình có mở được,
/// có đúng thành phần chính, có treo không, có phát sinh crash không.
/// </summary>
/// <summary>Fixture riêng cho walkthrough: app mới hoàn toàn, không bị state của test khác.</summary>
public sealed class UiAloneFixture : UiSmokeFixture
{
}

[Collection("ui-alone")]
[TestCaseOrderer("Vaz.UiTests.UiTestOrderer", "Vaz.UiTests")]
public sealed class UiSmokeTests
{
    private readonly UiSmokeFixture _ui;

    public UiSmokeTests(UiAloneFixture ui) => _ui = ui;

    private const string InstancesSubtitle = "Quản lý và khởi chạy các bản cài đặt Minecraft.";
    private const string AccountsSubtitle =
        "Quản lý tài khoản Microsoft và tài khoản Offline dùng để khởi chạy các phiên bản Minecraft.";

    private static readonly string[] LoaderLabels =
    {
        "Fabric Loader", "Minecraft Forge", "NeoForge", "Quilt Loader",
        "Vanilla (Gốc)", "Standard Instance", "Chưa chọn"
    };

    [Fact(DisplayName = "Walkthrough: 6 màn hình chính")]
    public void Walkthrough_All_Screens()
    {
        _ui.RecoverTree(force: true); // ép chu kỳ chuông: đảm bảo cây UIA đăng ký lại
        UiSmokeFixture.Settle(1500); // app có thể khởi động ngay trên Settings (lưu trang cuối) — đợi nạp xong
        _ui.RefreshWindow();

        // ---------- 1. Khởi động ----------
        Assert.False(_ui.App.HasExited, "Tiến trình thoát ngay sau khi khởi động.");
        _ui.WaitUntilResponsive(TimeSpan.FromSeconds(15));
        Assert.Contains("Vazer", _ui.Window.Title, StringComparison.OrdinalIgnoreCase);
        _ui.Shot("01. Cửa sổ chính sau khởi động", "main-window");

        // ---------- 2. Instances ----------
        // Lần điều hướng ĐẦU TIÊN có thể chậm: app lưu trang cuối (Settings) và đang bận
        // quét Java/versions lúc mới mở — cho wait dài hơn mặc định 10s.
        _ui.ClickNav("Instances", TimeSpan.FromSeconds(35));
        UiSmokeFixture.Settle(900);
        var grid = _ui.Window.FindFirstDescendant(cf => cf.ByAutomationId("InstanceGrid"));
        Assert.True(grid is not null, "Không tìm thấy InstanceGrid — trang Instances không render.");

        var cards = grid!.FindAllDescendants(cf => cf.ByControlType(ControlType.ListItem));
        Assert.True(cards.Length > 0,
            "InstanceGrid tồn tại nhưng 0 thẻ. Trang không nạp được danh sách instance.");
        _ui.Shot($"02. Instances — {cards.Length} instance", "instances");

        // ---------- 3. Chi tiết instance ----------
        var target = cards[0];
        var instanceName = target.Name;
        OpenItem(target);

        // Trang chi tiết phải thay chỗ trang danh sách: phụ đề Instances biến mất.
        _ui.WaitUntilGone(InstancesSubtitle, TimeSpan.FromSeconds(20),
            $"Bấm vào instance '{instanceName}' nhưng vẫn còn ở trang danh sách — " +
            "ItemClick không kích hoạt hoặc điều hướng hỏng.");

        // Và phải hiện nhãn loader — đây chính là chỗ vừa sửa (task.Wait → async).
        var loaderLabel = WaitForAnyName(LoaderLabels, TimeSpan.FromSeconds(20));
        Assert.True(loaderLabel is not null,
            $"Đã mở trang chi tiết '{instanceName}' nhưng không thấy nhãn loader nào " +
            $"({string.Join(", ", LoaderLabels)}). Nếu trang trắng hoặc đứng hình, " +
            "đây là hồi quy của phần sửa task.Wait().");
        _ui.Shot($"03. Chi tiết instance — {instanceName} · loader: {loaderLabel}", "instance-detail");

        // ---------- 4. Accounts ----------
        _ui.ClickNav("Accounts");
        _ui.RequireByName(AccountsSubtitle, "Accounts");
        _ui.Shot("04. Accounts", "accounts");

        // ---------- 5. Settings ----------
        _ui.ClickNav("Settings");
        _ui.RequireByName("Cài đặt", "Settings");
        _ui.Shot("05. Settings", "settings");

        // ---------- 6. Trung tâm thông báo ----------
        var bell = _ui.Window.FindFirstDescendant(cf => cf.ByAutomationId("NotificationBellButton"));
        Assert.True(bell is not null, "Không tìm thấy NotificationBellButton trên titlebar.");
        OpenItem(bell!);
        UiSmokeFixture.Settle(900);
        _ui.Shot("06. Trung tâm thông báo", "notification-center");

        // Flyout bắt buộc phải đóng trước khi test khác chạy: khi flyout mở, cây UIA
        // của cửa sổ chính bị cắt gọn và mọi tra cứu theo tên trả về rỗng.
        _ui.CloseNotificationFlyout();
        _ui.WaitUntilGone("Trung tâm thông báo", TimeSpan.FromSeconds(8),
            "Flyout thông báo không đóng được bằng cú bấm ra ngoài.");

        // ---------- 7. Không phát sinh crash ----------
        var crash = _ui.ReadNewCrashLog();
        if (!string.IsNullOrWhiteSpace(crash))
        {
            File.WriteAllText(Path.Combine(_ui.EvidenceDir, "new-crash-log.txt"), crash);
        }

        Assert.True(string.IsNullOrWhiteSpace(crash),
            $"Có lỗi mới ghi vào crash.txt trong lúc chạy. Xem {_ui.EvidenceDir}\\new-crash-log.txt");
    }

    /// <summary>
    /// Kích hoạt một phần tử: Invoke → LegacyIAccessible → chuột, mỗi bước bắt lỗi riêng
    /// (LegacyIAccessible.DoDefaultAction có thể ném InvalidOperationException tức thì).
    /// </summary>
    private static void OpenItem(AutomationElement element)
    {
        try
        {
            var invoke = element.Patterns.Invoke.PatternOrDefault;
            if (invoke is not null)
            {
                invoke.Invoke();
                return;
            }
        }
        catch
        {
            // rơi xuống phương án kế
        }

        try
        {
            var legacy = element.Patterns.LegacyIAccessible.PatternOrDefault;
            if (legacy is not null)
            {
                legacy.DoDefaultAction();
                return;
            }
        }
        catch
        {
            // rơi xuống phương án kế
        }

        element.Click();
    }

    private AutomationElement? WaitForAnyName(IEnumerable<string> names, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        do
        {
            foreach (var name in names)
            {
                var found = _ui.Window.FindFirstDescendant(cf => cf.ByName(name));
                if (found is not null && !found.IsOffscreen) return found;
            }

            Thread.Sleep(300);
        } while (DateTime.UtcNow < deadline);

        return null;
    }
}

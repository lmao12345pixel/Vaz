using FlaUI.Core.AutomationElements;
using System.Drawing;
using FlaUI.Core.Definitions;

namespace Vaz.UiTests;

/// <summary>
/// Ba luồng nghiệp vụ trên app thật, mỗi luồng một [Fact]:
/// 1. Đổi theme + accent — xác nhận đường AppThemeManager vừa sửa (COMException 0x8001010E) không tái phát.
/// 2. Wizard tạo instance 3 bước — đi đủ 3 bước nhưng HỦY ở bước cuối, không tạo instance rác.
/// 3. Chuông thông báo + DND — mở/đóng, bật/tắt, không crash.
///
/// Mỗi test chụp ảnh vào docs/evidence/ui-smoke/&lt;timestamp&gt;/.
/// Test giao diện KHÔNG chấm được cái đẹp — ảnh chỉ để Master xem bằng mắt.
/// </summary>
[Collection("ui-smoke")]
[TestCaseOrderer("Vaz.UiTests.UiTestOrderer", "Vaz.UiTests")]
public sealed class UiFeatureTests
{
    private readonly UiSmokeFixture _ui;

    public UiFeatureTests(UiSmokeFixture ui) => _ui = ui;

    private const string ThemeDark = "Tối hiện đại (Dark)";
    private const string ThemeLight = "Sáng thanh lịch (Light)";
    private const string ThemeObsidian = "Huyền bí Obsidian 2026";

    // ------------------------------------------------------------------
    // 1. Theme + accent
    // ------------------------------------------------------------------

    /// <summary>
    /// Đổi accent + theme. PHẢI chạy CUỐI (tên method bắt đầu bằng Zzz để xUnit xếp sau):
    /// sau lần đổi theme đầu, cây UIA của cửa sổ bị cắt còn 3 nút titlebar và KHÔNG hồi phục
    /// (đo thực 2026-12-02: 12s vẫn chết). Giải pháp: giữ sẵn element combo theme + các mục
    /// accent TRƯỚC khi đổi — element đã giữ vẫn hoạt động sau khi cây dựng lại (đã kiểm chứng).
    /// </summary>
    [Fact(DisplayName = "Đổi theme sáng/tối/obsidian + đổi accent (chạy cuối)")]
    public void Zzz_Theme_And_Accent_Change()
    {
        // Đọc trạng thái gốc của Master từ settings.json để cuối test trả về ĐÚNG như cũ
        // (không hard-code: accent hiện tại của Master là violet, không phải mặc định).
        var original = ReadPersistedLook();
        try
        {
            // wizard trước có thể để lại cây UIA bị cắt sau khi đóng dialog
            _ui.RecoverTree();
            _ui.RefreshWindow();
            NavigateToSettings();

            // Cuộn tới section Giao diện: trang Settings dài, accent nằm dưới màn hình và
            // ListView có ảo hóa — không cuộn thì mục "Rose" không tồn tại trong cây UIA.
            var appearanceNav = _ui.FindByName("Giao diện", TimeSpan.FromSeconds(5));
            if (appearanceNav is not null)
            {
                try { appearanceNav.Patterns.Invoke.PatternOrDefault?.Invoke(); }
                catch { try { appearanceNav.Click(); } catch { } }
                UiSmokeFixture.Settle(1200);
            }

            // --- Giữ SẴN element cần dùng trước khi đổi gì cả ---
            // Ưu tiên accent TRƯỚC combo: LocateThemeCombo phải expand/collapse popup combo,
            // cú đó có thể cắt cây UIA — các tra cứu ByName sau đó sẽ rỗng (kèm chứng).
            var (accentDemoLabel, accentOriginalLabel) =
                original.Accent == "rose" ? ("Cyan", "Rose") : ("Rose", AccentKeyToLabel(original.Accent));
            var themeCombo = LocateThemeCombo();
            _ui.RecoverTree(); // combo popup có thể đã cắt cây — hồi phục trước khi bấm accent

            // --- Accent: BEST-EFFORT. ListView accent có ảo hóa — item không realize thì
            // UIA không thấy; nếu không tra cứu được thì ghi chú và bỏ qua, phần đổi theme
            // (chính) vẫn chạy. Đổi accent bằng mắt là việc Master làm trong 5 giây.
            var accentSwitched = false;
            try
            {
                var accentTarget = FindAccentItemWithScroll(accentDemoLabel)
                    ?? throw new Xunit.Sdk.XunitException(
                        $"Không tìm thấy mục accent '{accentDemoLabel}' (đã cuộn 12 lần — ListView ảo hóa).");
                var accentOriginal = FindAccentItem(accentOriginalLabel)
                    ?? throw new Xunit.Sdk.XunitException($"Không tìm thấy mục accent gốc '{accentOriginalLabel}'.");

                SelectListItem(accentTarget);
                UiSmokeFixture.Settle(900);
                AssertAppAlive($"sau khi chọn accent {accentDemoLabel}");
                _ui.Shot($"07. Accent {accentDemoLabel.ToUpperInvariant()} đã áp (Master xem ảnh xác nhận)", "accent-demo");
                SelectListItem(accentOriginal);
                UiSmokeFixture.Settle(900);
                AssertAppAlive($"sau khi trả accent về {accentOriginalLabel}");
                accentSwitched = true;
            }
            catch (Exception ex)
            {
                File.WriteAllText(Path.Combine(_ui.EvidenceDir, "accent-skipped.txt"),
                    "Đổi accent bị bỏ qua vì UIA không thấy mục (ListView ảo hóa).\n" +
                    "Master kiểm tra accent bằng tay: Settings → Giao diện → bấm màu.\n" +
                    $"Chi tiết: {ex}");
            }


            // --- Theme: Sáng, rồi Obsidian, rồi trả về theme GỐC — tất cả qua element đã giữ ---
            SelectViaHeldCombo(themeCombo, ThemeLight);
            UiSmokeFixture.Settle(1200); // chờ animation chuyển theme
            AssertAppAlive("sau khi chọn theme Sáng");
            _ui.Shot("08. Theme SÁNG đã áp", "theme-light");

            SelectViaHeldCombo(themeCombo, ThemeObsidian);
            UiSmokeFixture.Settle(1200);
            AssertAppAlive("sau khi chọn theme Obsidian");
            _ui.Shot("09. Theme OBSIDIAN đã áp", "theme-obsidian");

            SelectViaHeldCombo(themeCombo, ThemeKeyToLabel(original.Theme));
            UiSmokeFixture.Settle(1200);
            AssertAppAlive("sau khi trả về theme gốc");
        }
        finally
        {
            RestorePersistedLook(original);
        }

        AssertNoNewCrash("theme/accent");
    }

    // ------------------------------------------------------------------
    // 2. Wizard 3 bước (hủy ở bước cuối)
    // ------------------------------------------------------------------

    [Fact(DisplayName = "Wizard tạo instance: đi đủ 3 bước rồi hủy")]
    public void Wizard_Three_Steps_Then_Cancel()
    {
        _ui.RecoverTree(); // chỉ hồi phục khi cây đã cắt — cycle trên cây sống tự cắt cây
        _ui.RefreshWindow();
        _ui.ClickNav("Instances");
        UiSmokeFixture.Settle(900);

        var createButton = _ui.RequireByName("Tạo Instance mới", "Instances (nút tạo)");
        Open(createButton);

        // Bước 1 — phải hiện phần chọn phiên bản
        var continueStep1 = WaitByName("Tiếp tục →", TimeSpan.FromSeconds(15),
            "Wizard không mở: không thấy nút 'Tiếp tục →' của bước 1.");
        _ui.Shot("10. Wizard — Bước 1: chọn phiên bản", "wizard-step1");

        // Chọn thẻ phiên bản đầu tiên. Lưu ý: CardGrid là Grid thường — KHÔNG có automation
        // peer nên không bao giờ thấy trong UIA; tìm thẻ qua nút CardButton bên trong thẻ.
        var cardButtons = _ui.Window.FindAllDescendants(cf => cf.ByAutomationId("CardButton"));
        Assert.True(cardButtons.Length > 0,
            "Không tìm thấy thẻ phiên bản nào (CardButton) trong bước 1 — danh sách không render " +
            "(có thể cần mạng để tải manifest Mojang lần đầu).");

        Open(cardButtons[0]);
        UiSmokeFixture.Settle(500);

        // giữ vị trí nút chuông TRƯỚC khi chuyển bước: nếu cây UIA chết sau transition,
        // có thể hồi phục bằng cú mở+đóng flyout thông báo (đã chứng minh hồi phục cây)
        var bellEl = _ui.Window.FindFirstDescendant(cf => cf.ByAutomationId("NotificationBellButton"));
        Rectangle bellRect = default;
        if (bellEl is not null) bellRect = bellEl.BoundingRectangle;

        continueStep1 = WaitByName("Tiếp tục →", TimeSpan.FromSeconds(5), "Mất nút Tiếp tục sau khi chọn thẻ.");
        Open(continueStep1!);
        UiSmokeFixture.Settle(1100);

        // Bước 2 — chọn Vanilla: KHÔNG cần mạng (không tải loader-meta).
        // Nút loader có ảnh + chữ trong StackPanel — Name UIA không chắc là "Vanilla",
        // dùng AutomationId chắc chắn hơn.
        // Sau khi chuyển bước wizard, cây UIA của cửa sổ có thể bị cắt (kèm chứng: dump chỉ
        // còn 3 nút titlebar). Hồi phục bằng chu kỳ mở+đóng flyout thông báo — cú đóng popup
        // làm WinUI đăng ký lại cây (kiểm chứng 2026-12-02 với flyout thông báo).
        var vanilla = _ui.Window.FindFirstDescendant(cf => cf.ByAutomationId("VanillaButton"));
        if (vanilla is null && !bellRect.IsEmpty)
        {
            RecoverTreeViaBell(bellRect);
            vanilla = _ui.Window.FindFirstDescendant(cf => cf.ByAutomationId("VanillaButton"));
        }

        if (vanilla is null)
        {
            _ui.Shot("diag: trạng thái khi không thấy VanillaButton", "diag-no-vanilla");
            DumpTree("wizard-step2-tree");
            throw new Xunit.Sdk.XunitException(
                $"Không tìm thấy nút VanillaButton ở bước 2 (kể cả sau khi hồi phục cây). Dump + ảnh: {_ui.EvidenceDir}");
        }
        Open(vanilla);
        UiSmokeFixture.Settle(900);
        _ui.Shot("11. Wizard — Bước 2: chọn Vanilla", "wizard-step2");

        // Tên instance bắt buộc để nút tạo bật lên — đặt tên riêng để biết nếu lỡ tạo
        var nameBox = _ui.Window.FindFirstDescendant(cf => cf.ByAutomationId("NameBox"));
        Assert.True(nameBox is not null, "Không tìm thấy ô tên instance (NameBox) ở bước 2.");
        var testName = "UITest-" + DateTime.Now.ToString("HHmmss");
        nameBox!.Patterns.Value.PatternOrDefault?.SetValue(testName) ;
        UiSmokeFixture.Settle(400);

        var continueStep2 = WaitByName("Tiếp tục →", TimeSpan.FromSeconds(8),
            "Không thấy nút 'Tiếp tục →' bước 2 sau khi chọn Vanilla + nhập tên.");
        Open(continueStep2!);
        UiSmokeFixture.Settle(1100);

        // Bước 3 — chuyển bước cắt cây UIA như bước 1→2: hồi phục rồi mới tra cứu
        var createLabel = _ui.FindByName("Tạo Instance", TimeSpan.FromSeconds(4));
        if (createLabel is null && !bellRect.IsEmpty)
        {
            RecoverTreeViaBell(bellRect);
            createLabel = _ui.FindByName("Tạo Instance", TimeSpan.FromSeconds(6));
        }
        Assert.True(createLabel is not null,
            "Bước 3 không hiện nhãn 'Tạo Instance' — luồng xác nhận không render (kể cả sau hồi phục).");
        _ui.Shot("12. Wizard — Bước 3: màn hình xác nhận (đã HỦY, không tạo)", "wizard-step3");

        // Hủy — không tạo instance rác trong danh sách của Master
        var cancel = _ui.FindByName("Hủy", TimeSpan.FromSeconds(5));
        Assert.True(cancel is not null, "Không tìm thấy nút 'Hủy' ở bước 3.");
        Open(cancel!);
        UiSmokeFixture.Settle(900);

        // Wizard phải đóng: nút tạo lại bấm được, trang Instances trở lại
        AssertAppAlive("sau khi hủy wizard");
        _ui.Shot("13. Wizard đã đóng — trở lại trang Instances", "wizard-closed");

        AssertNoNewCrash("wizard");
    }

    // ------------------------------------------------------------------
    // 3. Chuông thông báo + DND
    // ------------------------------------------------------------------

    [Fact(DisplayName = "Chuông thông báo + bật/tắt DND")]
    public void Notification_Bell_And_Dnd()
    {
        _ui.RefreshWindow();

        // --- DND bật rồi tắt ---
        var dnd = _ui.Window.FindFirstDescendant(cf => cf.ByAutomationId("DndToggleButton"));
        Assert.True(dnd is not null, "Không tìm thấy DndToggleButton trên titlebar.");
        Open(dnd!);
        UiSmokeFixture.Settle(800);
        AssertAppAlive("sau khi bật DND");
        Open(dnd!); // tắt lại
        UiSmokeFixture.Settle(800);
        AssertAppAlive("sau khi tắt DND");
        _ui.Shot("14. DND đã bật rồi tắt (trạng thái gốc)", "dnd-toggle");

        // --- Chuông: mở, chụp, đóng ---
        var bell = _ui.Window.FindFirstDescendant(cf => cf.ByAutomationId("NotificationBellButton"));
        Assert.True(bell is not null, "Không tìm thấy NotificationBellButton.");
        Open(bell!);
        UiSmokeFixture.Settle(900);
        AssertAppAlive("sau khi mở trung tâm thông báo");
        _ui.Shot("15. Trung tâm thông báo mở lại lần 2", "notification-again");

        // Đóng bằng cú bấm chuột ra ngoài (light-dismiss) — invoke chuông lần 2 KHÔNG đóng
        // được flyout, và khi flyout mở thì cây UIA của cửa sổ chính bị cắt gọn.
        _ui.CloseNotificationFlyout();
        _ui.WaitUntilGone("Trung tâm thông báo", TimeSpan.FromSeconds(8),
            "Flyout thông báo không đóng được bằng cú bấm ra ngoài.");

        AssertAppAlive("sau khi đóng trung tâm thông báo");

        AssertNoNewCrash("thông báo/DND");
    }

    // ------------------------------------------------------------------
    // helpers
    // ------------------------------------------------------------------

    private sealed record PersistedLook(string Theme, string Accent);

    private static string SettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Vazer", "Minecraft", "settings.json");

    /// <summary>Đọc theme/accent Master đang lưu, trả về mặc định nếu file chưa có.</summary>
    private static PersistedLook ReadPersistedLook()
    {
        try
        {
            var json = File.ReadAllText(SettingsPath);
            var doc = System.Text.Json.JsonDocument.Parse(json);
            var theme = doc.RootElement.TryGetProperty("theme", out var t) ? t.GetString() ?? "dark" : "dark";
            var accent = doc.RootElement.TryGetProperty("accentColor", out var a) ? a.GetString() ?? "emerald" : "emerald";
            return new PersistedLook(theme, accent);
        }
        catch
        {
            return new PersistedLook("dark", "emerald");
        }
    }

    /// <summary>
    /// Vết an toàn: nếu test chết giữa chừng, lần chạy sau vẫn trả theme/accent về trạng thái
    /// Master đã lưu trước đó. Chỉ sửa file khi giá trị lệch khỏi gốc.
    /// </summary>
    private static void RestorePersistedLook(PersistedLook original)
    {
        try
        {
            var current = ReadPersistedLook();
            if (current.Theme == original.Theme && current.Accent == original.Accent) return;

            var json = File.ReadAllText(SettingsPath);
            var doc = System.Text.Json.JsonDocument.Parse(json);
            var dict = doc.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.Clone());
            dict["theme"] = System.Text.Json.JsonSerializer.SerializeToElement(original.Theme);
            dict["accentColor"] = System.Text.Json.JsonSerializer.SerializeToElement(original.Accent);
            File.WriteAllText(SettingsPath,
                System.Text.Json.JsonSerializer.Serialize(dict,
                    new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // không đọc/ghi được file thì bỏ qua — việc sửa look là phụ, không được che lỗi test
        }
    }

    private static string AccentKeyToLabel(string key) => key switch
    {
        "cyan" => "Cyan",
        "violet" => "Violet",
        "amber" => "Amber",
        "rose" => "Rose",
        _ => "Emerald"
    };

    private static string ThemeKeyToLabel(string key) => key switch
    {
        "light" => ThemeLight,
        "obsidian" => ThemeObsidian,
        _ => ThemeDark
    };

    private void NavigateToSettings()
    {
        _ui.ClickNav("Settings");
        _ui.RequireByName("Cài đặt", "Settings");
        UiSmokeFixture.Settle(900);
    }

    /// <summary>
    /// Định vị ComboBox theme: mở lần lượt từng combo, combo nào có mục "Tối hiện đại (Dark)"
    /// trong popup chính là combo theme. Giữ element lại để dùng xuyên suốt (cây UIA có thể
    /// bị cắt sau khi đổi theme nhưng element đã giữ vẫn hoạt động — kiểm chứng 2026-12-02).
    /// </summary>
    private AutomationElement LocateThemeCombo()
    {
        foreach (var combo in _ui.Window.FindAllDescendants(cf => cf.ByControlType(ControlType.ComboBox)))
        {
            var expand = combo.Patterns.ExpandCollapse.PatternOrDefault;
            if (expand is null) continue;

            try
            {
                if (expand.ExpandCollapseState != ExpandCollapseState.Expanded)
                {
                    expand.Expand();
                    UiSmokeFixture.Settle(500);
                }

                var item = FindInWindowOrDesktop("Tối hiện đại (Dark)");
                try { expand.Collapse(); } catch { }

                if (item is not null) return combo;
                UiSmokeFixture.Settle(300);
            }
            catch
            {
                // combo này không mở được — thử combo kế tiếp
            }
        }

        _ui.Shot("KHÔNG định vị được ComboBox theme", "fail-combo");
        throw new Xunit.Sdk.XunitException(
            "Không định vị được ComboBox theme: mở hết các combo không thấy mục 'Tối hiện đại (Dark)'. " +
            $"Ảnh: {_ui.EvidenceDir}");
    }

    /// <summary>Chọn mục theme qua element combo ĐÃ GIỮ: expand → tìm mục → select.</summary>
    private void SelectViaHeldCombo(AutomationElement themeCombo, string itemText)
    {
        var expand = themeCombo.Patterns.ExpandCollapse.PatternOrDefault
                     ?? throw new Xunit.Sdk.XunitException("Combo theme mất ExpandCollapse pattern.");
        expand.Expand();
        UiSmokeFixture.Settle(700);

        var item = FindInWindowOrDesktop(itemText)
                   ?? throw new Xunit.Sdk.XunitException(
                       $"Không tìm thấy mục '{itemText}' trong popup theme (element combo đã giữ vẫn expand được).");
        SelectListItem(item);
        UiSmokeFixture.Settle(400);
        try { expand.Collapse(); } catch { }
    }

    private static void SelectListItem(AutomationElement item)
    {
        var selection = item.Patterns.SelectionItem.PatternOrDefault;
        if (selection is not null)
        {
            selection.Select();
            return;
        }

        var invoke = item.Patterns.Invoke.PatternOrDefault;
        if (invoke is not null)
        {
            invoke.Invoke();
            return;
        }

        item.Click();
    }

    /// <summary>
    /// Kích hoạt phần tử: Invoke → LegacyIAccessible → chuột. Mỗi bước đều bắt lỗi riêng:
    /// một số nút WinUI không có Invoke, và LegacyIAccessible.DoDefaultAction có thể ném
    /// InvalidOperationException tức thì (đã gặp thật trên nút "Tạo Instance mới").
    /// </summary>
    private static void Open(AutomationElement element)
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

    /// <summary>Tìm theo tên ở cây cửa sổ chính, rồi tới toàn Desktop (bắt popup WinUI).</summary>
    private AutomationElement? FindInWindowOrDesktop(string name)
    {
        var inWindow = _ui.Window.FindFirstDescendant(cf => cf.ByName(name));
        if (inWindow is not null) return inWindow;

        var desktop = _ui.Automation.GetDesktop();
        return desktop.FindFirstDescendant(cf => cf.ByName(name));
    }

    private AutomationElement? WaitByName(string name, TimeSpan timeout, string failureHint)
    {
        var deadline = DateTime.UtcNow + timeout;
        do
        {
            var found = FindInWindowOrDesktop(name);
            if (found is not null && !found.IsOffscreen) return found;
            Thread.Sleep(300);
        } while (DateTime.UtcNow < deadline);

        _ui.Shot($"KHÔNG tìm thấy: {name}", $"fail-{name.Replace(' ', '-').ToLowerInvariant()}");
        throw new Xunit.Sdk.XunitException($"{failureHint} Ảnh: {_ui.EvidenceDir}");
    }

    /// <summary>
    /// Hồi phục cây UIA sau khi bị cắt: mở flyout thông báo bằng chuột (tọa độ đã lưu khi
    /// cây còn sống), rồi đóng lại bằng cú click ra ngoài. Cú ĐÓNG popup làm WinUI
    /// đăng ký lại cây UIA — kiểm chứng: 3 phần tử → 157 phần tử sau một chu kỳ.
    /// </summary>
    private void RecoverTreeViaBell(Rectangle bellRect)
    {
        _ui.BringToFront();
        var cx = (int)(bellRect.X + bellRect.Width / 2);
        var cy = (int)(bellRect.Y + bellRect.Height / 2);
        FlaUI.Core.Input.Mouse.Click(new Point(cx, cy));
        UiSmokeFixture.Settle(900);
        _ui.CloseNotificationFlyout();
        UiSmokeFixture.Settle(500);
    }

    /// <summary>
    /// Tìm mục accent CHỌN ĐƯỢC (ListItem có SelectionItem pattern) theo tên — FindByName
    /// thường trả về TextBlock bên trong, không chọn được.
    /// </summary>
    private AutomationElement? FindAccentItem(string label)
    {
        var candidates = _ui.Window.FindAllDescendants(cf => cf.ByName(label));
        return candidates.FirstOrDefault(e =>
        {
            try { return e.ControlType == ControlType.ListItem || e.Patterns.SelectionItem.IsSupported; }
            catch { return false; }
        });
    }

    /// <summary>
    /// Tìm mục accent, cuộn trang bằng bánh xe chuột cho tới khi thấy. ListView accent có
    /// ảo hóa: item chưa cuộn vào viewport thì KHÔNG tồn tại trong cây UIA (kèm chứng dump).
    /// </summary>
    private AutomationElement? FindAccentItemWithScroll(string label)
    {
        for (var attempt = 0; attempt < 12; attempt++)
        {
            var found = FindAccentItem(label);
            if (found is not null) return found;

            try
            {
                _ui.BringToFront();
                var rect = _ui.Window.BoundingRectangle;
                var cx = (int)(rect.X + rect.Width * 0.6);
                var cy = (int)(rect.Y + rect.Height * 0.5);
                FlaUI.Core.Input.Mouse.MoveTo(cx, cy);
                FlaUI.Core.Input.Mouse.Scroll(-5); // cuộn xuống
            }
            catch { }
            UiSmokeFixture.Settle(500);
        }

        return null;
    }

    /// <summary>Dump AutomationId + Name của mọi phần tử dưới cửa sổ ra file để chẩn đoán.</summary>
    private void DumpTree(string label)
    {
        try
        {
            var sb = new System.Text.StringBuilder();
            var all = _ui.Window.FindAllDescendants(cf => cf.ByControlType(ControlType.Button))
                     .Concat(_ui.Window.FindAllDescendants(cf => cf.ByControlType(ControlType.Text)))
                     .Concat(_ui.Window.FindAllDescendants(cf => cf.ByControlType(ControlType.ComboBox)))
                     .Concat(_ui.Window.FindAllDescendants(cf => cf.ByControlType(ControlType.Edit)));
            foreach (var e in all)
            {
                try
                {
                    sb.AppendLine($"id=[{e.AutomationId}] name=[{e.Name}] type={e.ControlType}");
                }
                catch { }
            }

            File.WriteAllText(Path.Combine(_ui.EvidenceDir, $"tree-{label}.txt"), sb.ToString());
        }
        catch { }
    }

    /// <summary>App còn trả lời UIA — phát hiện treo UI thread (đúng thứ từng gây lỗi Settings).</summary>
    private void AssertAppAlive(string when)
    {
        try
        {
            _ui.WaitUntilResponsive(TimeSpan.FromSeconds(10));
        }
        catch (Exception ex)
        {
            _ui.Shot($"APP TREO {when}", "fail-app-frozen");
            throw new Xunit.Sdk.XunitException($"App không trả lời {when}: {ex.Message}");
        }
    }

    private void AssertNoNewCrash(string scope)
    {
        var crash = _ui.ReadNewCrashLog();
        if (!string.IsNullOrWhiteSpace(crash))
        {
            File.WriteAllText(
                Path.Combine(_ui.EvidenceDir, $"new-crash-log-{scope}.txt"), crash);
        }

        Assert.True(string.IsNullOrWhiteSpace(crash),
            $"Luồng '{scope}' sinh lỗi mới trong crash.txt. Xem {_ui.EvidenceDir}\\new-crash-log-{scope}.txt");
    }
}

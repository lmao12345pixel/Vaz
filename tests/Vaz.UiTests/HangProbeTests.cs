using System.Diagnostics;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;

namespace Vaz.UiTests;

/// <summary>Fixture riêng cho probe: app mới, không dính test khác.</summary>
public sealed class UiProbeFixture : UiSmokeFixture
{
}

[CollectionDefinition("ui-probe", DisableParallelization = true)]
public sealed class UiProbeCollection : ICollectionFixture<UiProbeFixture>
{
}

/// <summary>
/// Probe đo lỗi "not responding" khi tạo instance Vanilla (đợt 23, mục 1).
///
/// CHỈ chạy khi đặt biến môi trường VAZ_HANG_PROBE=1 — không chạy trong bộ test thường
/// vì nó tạo instance thật và tải dữ liệu thật.
///
/// Cách đo: trong lúc tạo, mỗi 500ms đọc một thuộc tính UIA của cửa sổ. Nếu UI thread
/// bị chặn, lệnh đọc treo theo — thời gian một lần đọc &gt; 1.5s được tính là "đóng băng".
/// Kết quả ghi vào docs/evidence/&lt;ts&gt;/hang-probe.md.
/// </summary>
[Collection("ui-probe")]
public sealed class HangProbeTests
{
    private readonly UiProbeFixture _ui;

    public HangProbeTests(UiProbeFixture ui) => _ui = ui;

    private const string InstanceName = "_uitest-hang";

    [Fact(DisplayName = "HANG PROBE: tạo instance Vanilla")]
    public void Probe_Vanilla_Create_Hang()
    {
        if (Environment.GetEnvironmentVariable("VAZ_HANG_PROBE") != "1")
        {
            return; // chỉ chạy khi được gọi tường minh
        }

        try { _ui.Automation.TransactionTimeout = TimeSpan.FromSeconds(2); } catch { }
        _ui.RecoverTree();
        _ui.RefreshWindow();

        // ---------- mở wizard ----------
        _ui.ClickNav("Instances", TimeSpan.FromSeconds(35));
        UiSmokeFixture.Settle(900);

        var createButton = _ui.RequireByName("Tạo Instance mới", "Instances (nút tạo)");
        Open(createButton);
        WaitByName("Tiếp tục →", TimeSpan.FromSeconds(20), "Wizard không mở.");

        // ---------- bước 1: chọn thẻ phiên bản đầu tiên ----------
        var cards = _ui.Window.FindAllDescendants(cf => cf.ByAutomationId("CardButton"));
        Assert.True(cards.Length > 0, "Không có thẻ phiên bản nào.");
        // chọn thẻ CUỐI (version cũ nhất) — thường chưa cài, buộc phải tải thật để thấy
        // thanh tiến trình theo byte chạy.
        Open(cards[^2]); // version release cũ, chưa cài → tải thật
        UiSmokeFixture.Settle(500);

        var bell = _ui.Window.FindFirstDescendant(cf => cf.ByAutomationId("NotificationBellButton"));
        var bellRect = bell?.BoundingRectangle ?? _ui.BellRect;

        var continue1 = WaitByName("Tiếp tục →", TimeSpan.FromSeconds(6), "Mất nút Tiếp tục bước 1.");
        Open(continue1!);
        UiSmokeFixture.Settle(1100);

        // ---------- bước 2: Vanilla + tên ----------
        var vanilla = _ui.Window.FindFirstDescendant(cf => cf.ByAutomationId("VanillaButton"));
        if (vanilla is null && !bellRect.IsEmpty)
        {
            ClickBellCycle(bellRect);
            vanilla = _ui.Window.FindFirstDescendant(cf => cf.ByAutomationId("VanillaButton"));
        }

        Assert.True(vanilla is not null, "Không thấy VanillaButton ở bước 2.");
        Open(vanilla!);
        UiSmokeFixture.Settle(700);

        var nameBox = _ui.Window.FindFirstDescendant(cf => cf.ByAutomationId("NameBox"));
        Assert.True(nameBox is not null, "Không thấy NameBox.");
        nameBox!.Patterns.Value.PatternOrDefault?.SetValue(InstanceName);
        UiSmokeFixture.Settle(300);

        // SetValue có thể không ăn (lần trước tên tự sinh "Vanilla 26.3 #5") → đọc lại,
        // rỗng thì focus + gõ phím.
        var typed = nameBox.Patterns.Value.PatternOrDefault?.Value.ValueOrDefault ?? "";
        if (!typed.Contains(InstanceName, StringComparison.OrdinalIgnoreCase))
        {
            nameBox.Focus();
            UiSmokeFixture.Settle(200);
            nameBox.AsTextBox().Text = InstanceName;
            UiSmokeFixture.Settle(300);
            typed = nameBox.AsTextBox().Text;
        }
        Assert.True(typed.Contains(InstanceName, StringComparison.OrdinalIgnoreCase),
            $"Ô tên không nhận giá trị (đang là '{typed}').");

        var continue2 = WaitByName("Tiếp tục →", TimeSpan.FromSeconds(8), "Không bật được Tiếp tục bước 2.");
        Open(continue2!);
        UiSmokeFixture.Settle(1100);

        var createLabel = _ui.FindByName("Tạo Instance", TimeSpan.FromSeconds(4));
        if (createLabel is null && !bellRect.IsEmpty)
        {
            ClickBellCycle(bellRect);
            createLabel = _ui.FindByName("Tạo Instance", TimeSpan.FromSeconds(6));
        }

        Assert.True(createLabel is not null, "Không thấy nút Tạo Instance ở bước 3.");

        // ---------- bấm Tạo và đo ----------
        var marks = new List<string>();
        var freezes = new List<(double StartSec, double DurationSec)>();
        var sw = Stopwatch.StartNew();

        Open(createLabel!);

        var frozenSince = -1.0;
        var worst = 0.0;
        var samples = 0;

        var nextShotAt = 15.0;
        while (sw.Elapsed.TotalSeconds < 300)
        {
            if (sw.Elapsed.TotalSeconds >= nextShotAt)
            {
                _ui.Shot($"probe: đang cài tại {sw.Elapsed.TotalSeconds:F0}s", $"probe-progress-{nextShotAt:F0}s");
                nextShotAt += 45.0;
            }

            var read = Stopwatch.StartNew();
            var timedOut = false;
            try
            {
                _ = _ui.Window.Properties.Name.ValueOrDefault;
            }
            catch
            {
                timedOut = true; // UI thread không trả lời kịp timeout giao dịch
            }

            read.Stop();
            samples++;
            var latency = read.Elapsed.TotalSeconds;
            var at = sw.Elapsed.TotalSeconds;
            worst = Math.Max(worst, latency);

            if (latency > 1.5 || timedOut)
            {
                if (frozenSince < 0) frozenSince = at;
                marks.Add($"{at,6:F1}s  ĐÓNG BĂNG  (đọc mất {latency:F2}s{(timedOut ? ", timeout" : "")})");
            }
            else if (frozenSince >= 0)
            {
                freezes.Add((frozenSince, at - frozenSince));
                marks.Add($"{at,6:F1}s  hồi phục sau {at - frozenSince:F1}s");
                frozenSince = -1;
            }

            // xong khi instance xuất hiện trong danh sách, hoặc wizard đã đóng
            if (TryFind(InstanceName) is not null)
            {
                marks.Add($"{at,6:F1}s  instance đã xuất hiện trong danh sách");
                break;
            }

            if (at > 20 && TryFind("Tạo instance mới") is null)
            {
                marks.Add($"{at,6:F1}s  wizard đã đóng (tạo xong hoặc lỗi)");
                break;
            }

            Thread.Sleep(500);
        }

        if (frozenSince >= 0) freezes.Add((frozenSince, sw.Elapsed.TotalSeconds - frozenSince));

        var totalFrozen = freezes.Sum(f => f.DurationSec);
        var report = new List<string>
        {
            "# Probe: tạo instance Vanilla — đo đóng băng UI",
            "",
            $"- Thời gian chạy: {sw.Elapsed.TotalSeconds:F1}s · số mẫu: {samples}",
            $"- Độ trễ đọc UIA lớn nhất: {worst:F2}s",
            $"- Số lần đóng băng (>1.5s): {freezes.Count}",
            $"- Tổng thời gian đóng băng: {totalFrozen:F1}s",
            "",
            "## Diễn biến",
            "```",
        };
        report.AddRange(marks);
        report.Add("```");
        report.Add("");
        report.Add($"Kết luận tự động: {(freezes.Count == 0 ? "KHÔNG đóng băng" : "CÓ đóng băng")}");

        File.WriteAllText(Path.Combine(_ui.EvidenceDir, "hang-probe.md"), string.Join(Environment.NewLine, report));
        _ui.Shot("probe: sau khi tạo xong", "probe-after-create");
    }

    // ---------- helpers ----------

    /// <summary>Tra cứu an toàn: COM timeout trong lúc app đóng băng không được làm chết probe.</summary>
    private AutomationElement? TryFind(string name)
    {
        try { return _ui.FindByName(name, TimeSpan.Zero); }
        catch { return null; }
    }

    private AutomationElement? WaitByName(string name, TimeSpan timeout, string failure)
    {
        var deadline = DateTime.UtcNow + timeout;
        do
        {
            var found = TryFind(name);
            if (found is not null && !found.IsOffscreen) return found;
            Thread.Sleep(300);
        } while (DateTime.UtcNow < deadline);

        _ui.Shot($"KHÔNG thấy: {name}", "probe-fail");
        throw new Xunit.Sdk.XunitException(failure + $" Ảnh: {_ui.EvidenceDir}");
    }

    private void ClickBellCycle(System.Drawing.Rectangle bellRect)
    {
        _ui.BringToFront();
        FlaUI.Core.Input.Mouse.Click(new System.Drawing.Point(
            (int)(bellRect.X + bellRect.Width / 2), (int)(bellRect.Y + bellRect.Height / 2)));
        UiSmokeFixture.Settle(900);
        _ui.CloseNotificationFlyout();
        UiSmokeFixture.Settle(400);
    }

    private static void Open(AutomationElement element)
    {
        try
        {
            var invoke = element.Patterns.Invoke.PatternOrDefault;
            if (invoke is not null) { invoke.Invoke(); return; }
        }
        catch { }

        try
        {
            var legacy = element.Patterns.LegacyIAccessible.PatternOrDefault;
            if (legacy is not null) { legacy.DoDefaultAction(); return; }
        }
        catch { }

        element.Click();
    }
}

using FlaUI.Core.AutomationElements;
using System.Drawing;
using System.Drawing.Imaging;

namespace Vaz.UiTests;

/// <summary>
/// Probe kiểm font: gõ dòng dấu tiếng Việt vào ô tìm kiếm của wizard rồi chụp ảnh.
/// Chỉ chạy khi VAZ_FONT_PROBE=1 — không nằm trong bộ test thường.
///
/// Mục đích: bằng chứng cho checklist đợt 24 mục 12 (font đủ dấu) — Master tự nhìn ảnh,
/// agent không tự kết luận.
///
/// Ba tầng bằng chứng vì ảnh 06 lần trước bị Master nghi ngờ thiếu chấm dưới:
///   1. Log TextBox.Text so với chuỗi gốc — loại trừ lỗi nhập/đọc, không phải lỗi render.
///   2. Chụp phóng to vùng ô nhập — soi từng nét dấu ở tỉ lệ lớn.
///   3. Dải TextBlock 14/20/32 cùng chuỗi — loại trừ chuyện chữ bị cắt đáy ô nhập.
/// </summary>
[Collection("ui-probe")]
public sealed class FontProbeTests
{
    private readonly UiProbeFixture _ui;

    public FontProbeTests(UiProbeFixture ui) => _ui = ui;

    private const string Diacritics = "Ắ Ề Ợ ữ Ặ Ỡ ằ ệ ộ";

    [Fact(DisplayName = "FONT PROBE: dòng dấu tiếng Việt")]
    public void Probe_Vietnamese_Diacritics()
    {
        if (Environment.GetEnvironmentVariable("VAZ_FONT_PROBE") != "1")
        {
            return;
        }

        var log = new List<string>();
        void Say(string line) { log.Add(line); Console.WriteLine(line); }

        _ui.RecoverTree();
        _ui.RefreshWindow();

        _ui.ClickNav("Instances", TimeSpan.FromSeconds(35));
        UiSmokeFixture.Settle(900);

        var create = _ui.RequireByName("Tạo Instance mới", "Instances");
        Open(create);
        UiSmokeFixture.Settle(1800);

        // Dải TextBlock 14/20/32: tìm theo AutomationId của TextBlock con (Border cha
        // không có AutomationId nên FindFirstDescendant theo id cha trả null).
        var probe32 = _ui.Window.FindFirstDescendant(cf => cf.ByAutomationId("FontProbe32"));
        var probe20 = _ui.Window.FindFirstDescendant(cf => cf.ByAutomationId("FontProbe20"));
        var probe14 = _ui.Window.FindFirstDescendant(cf => cf.ByAutomationId("FontProbe14"));
        Say($"[probe-strip] FontProbe14/20/32: " +
            $"{(probe14 is not null ? "có" : "KHÔNG")}/" +
            $"{(probe20 is not null ? "có" : "KHÔNG")}/" +
            $"{(probe32 is not null ? "có" : "KHÔNG")}");
        UiSmokeFixture.Settle(500);

        var search = _ui.Window.FindFirstDescendant(cf => cf.ByAutomationId("SearchBox"));
        Assert.True(search is not null, "Không thấy ô tìm kiếm của wizard.");

        // ---- Ảnh toàn cảnh: wizard có lưới version (chụp TRƯỚC khi gõ tìm kiếm,
        //      nếu gõ trước thì lưới bị lọc rỗng và ảnh không còn thấy lưới). ----
        UiSmokeFixture.Settle(1200);
        _ui.Shot("font: wizard lưới version", "font-wizard-grid");
        Say("[shot] wizard lưới version (trước khi gõ tìm kiếm)");

        search!.Focus();
        UiSmokeFixture.Settle(200);
        search.AsTextBox().Text = Diacritics;
        UiSmokeFixture.Settle(900);

        // ---- Tầng 1: so chuỗi trong ô với chuỗi gốc ----
        var actual = search.AsTextBox().Text ?? string.Empty;
        Say($"[textbox] gốc      = \"{Diacritics}\"");
        Say($"[textbox] nhập được= \"{actual}\"");
        Say($"[textbox] khớp     = {(actual == Diacritics ? "CÓ" : "KHÔNG")}");
        Say($"[textbox] độ dài   = gốc {Diacritics.Length} / nhập {actual.Length}");
        for (var i = 0; i < Math.Max(actual.Length, Diacritics.Length); i++)
        {
            var a = i < actual.Length ? actual[i].ToString() : "<hết>";
            var b = i < Diacritics.Length ? Diacritics[i].ToString() : "<hết>";
            Say($"[textbox] [{i}] nhập={a} (U+{ToCp(a)})  gốc={b} (U+{ToCp(b)})  {(a == b ? "=" : "≠")}");
        }

        // ---- Tầng 2: chụp phóng to vùng ô nhập ----
        var zoomPath = _ui.ShotZoom(search, $"font: phóng to ô nhập — {Diacritics}", "font-zoom-input");
        Say($"[shot] phóng to ô nhập: {zoomPath}");

        // ---- Tầng 3: dải TextBlock 14/20/32 ----
        foreach (var (el, label) in new[] { (probe14, "14"), (probe20, "20"), (probe32, "32") })
        {
            if (el is null) { Say($"[shot] bỏ qua dải cỡ {label}: không tìm thấy"); continue; }
            var p = _ui.ShotZoom(el, $"font: TextBlock cỡ {label} — {Diacritics}", $"font-size-{label}");
            Say($"[shot] dải cỡ {label}: {p}");
        }

        // ---- Ảnh toàn cảnh sau khi gõ: dòng dấu nằm trong ô ----
        _ui.Shot($"font: wizard sau khi gõ dòng dấu — {Diacritics}", "font-wizard-typed");

        // Ghi log ra file cạnh ảnh để Master đọc được cả khi không mở app.
        var logPath = Path.Combine(Path.GetDirectoryName(zoomPath)!, "font-probe-log.txt");
        File.WriteAllLines(logPath, log);
        Say($"[log] ghi: {logPath}");
    }

    private static string ToCp(string s) =>
        s.Length == 1 && char.IsHighSurrogate(s[0]) ? "-" : (s.Length == 1 ? ((int)s[0]).ToString("X4") : "-");

    /// <summary>Cố hiện một phần tử đang ẩn. FlaUI không có API set Visibility nên gọi pattern của WPF.</summary>
    private static void TrySetVisible(AutomationElement element) { }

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

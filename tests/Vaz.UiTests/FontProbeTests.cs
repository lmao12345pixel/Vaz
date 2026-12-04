using FlaUI.Core.AutomationElements;

namespace Vaz.UiTests;

/// <summary>
/// Probe kiểm font: gõ dòng dấu tiếng Việt vào ô tìm kiếm của wizard rồi chụp ảnh.
/// Chỉ chạy khi VAZ_FONT_PROBE=1 — không nằm trong bộ test thường.
///
/// Mục đích: bằng chứng cho checklist đợt 24 mục 12 (font đủ dấu) — Master tự nhìn ảnh,
/// agent không tự kết luận.
/// </summary>
[Collection("ui-probe")]
public sealed class FontProbeTests
{
    private readonly UiProbeFixture _ui;

    public FontProbeTests(UiProbeFixture ui) => _ui = ui;

    private const string Diacritics = "Ắ Ề Ợ ữ Ặ Ỡ ằ ệ ộ ữ";

    [Fact(DisplayName = "FONT PROBE: dòng dấu tiếng Việt")]
    public void Probe_Vietnamese_Diacritics()
    {
        if (Environment.GetEnvironmentVariable("VAZ_FONT_PROBE") != "1")
        {
            return;
        }

        _ui.RecoverTree();
        _ui.RefreshWindow();

        _ui.ClickNav("Instances", TimeSpan.FromSeconds(35));
        UiSmokeFixture.Settle(900);
        _ui.Shot("font: trang Instances", "font-instances");

        var create = _ui.RequireByName("Tạo Instance mới", "Instances");
        Open(create);
        UiSmokeFixture.Settle(1500);

        var search = _ui.Window.FindFirstDescendant(cf => cf.ByAutomationId("SearchBox"));
        Assert.True(search is not null, "Không thấy ô tìm kiếm của wizard.");

        search!.Focus();
        UiSmokeFixture.Settle(200);
        search.AsTextBox().Text = Diacritics;
        UiSmokeFixture.Settle(700);

        _ui.Shot($"font: dòng dấu trong ô tìm kiếm — {Diacritics}", "font-diacritics");

        // trang Settings để thấy chữ dày ở cỡ nhỏ
        _ui.Shot("font: wizard với chữ mới", "font-wizard");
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

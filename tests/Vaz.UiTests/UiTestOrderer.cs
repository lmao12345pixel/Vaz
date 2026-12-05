using System;
using System.Collections.Generic;
using System.Linq;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace Vaz.UiTests;

/// <summary>
/// Ép thứ tự chạy test UI: xUnit mặc định sắp theo thứ tự khai báo trong file (đo thực
/// 2026-12-02), làm test theme — test phá cây UIA nhất — chạy trước và hỏng mọi test sau.
/// Thứ tự an toàn: luồng đọc-only trước, luồng mở popup giữa, đổi theme CUỐI CÙNG.
/// </summary>
public sealed class UiTestOrderer : ITestCaseOrderer
{
    private static readonly string[] Order =
    {
        "Notification_Bell_And_Dnd",
        "Walkthrough_All_Screens",
        "Wizard_Three_Steps_Then_Cancel",
        "Zzz_Theme_And_Accent_Change",
    };

    public IEnumerable<TTestCase> OrderTestCases<TTestCase>(IEnumerable<TTestCase> testCases)
        where TTestCase : ITestCase
    {
        var byMethod = testCases.ToDictionary(t => t.TestMethod.Method.Name, t => t);
        foreach (var name in Order)
        {
            if (byMethod.TryGetValue(name, out var tc))
            {
                yield return tc;
            }
        }

        // test chưa liệt kê (nếu có) — giữ lại, đừng âm thầm bỏ mất
        foreach (var tc in testCases.Where(t => !Order.Contains(t.TestMethod.Method.Name)))
        {
            yield return tc;
        }
    }
}

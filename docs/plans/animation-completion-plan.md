# Animation Completion Plan — Vaz Launcher

> Ngày: 2026-11-08 | Dựa trên: UiAnimationHelper.cs (24 animations), motion-lab.html, MkVibe design tokens

---

## Hiện trạng

**Đã có:**
- 24 animation methods trong `UiAnimationHelper.cs` (1,227 dòng)
- Motion Lab HTML prototype (`motion-lab.html` + `motion-lab.js` + `motion-lab.css`)
- Design tokens MkVibe trong `MinecraftTheme.xaml`
- Reduce motion support (`AppThemeManager.SetReduceMotion`)
- GPU tier detection (Lite/Full)

**Còn thiếu:**
- Không có Playwright test cho từng animation riêng lẻ
- Chưa có performance budget (RAM/MB/frame time)
- Một số animation chưa được gắn vào UI thực tế
- Chưa có visual regression testing
- Motion Lab chưa cover tất cả 24 animations

---

## Phase 1: Animation Spec & HTML Test Harness (2-3 ngày)

### Mục tiêu
Mỗi animation có spec rõ ràng + HTML test page chạy độc lập + Playwright verify.

### Việc cần làm

| # | Việc | Output | Effort |
|---|------|--------|--------|
| 1.1 | Tạo `docs/contracts/animation-specs.contract.md` | Spec cho 24 animations: trigger, duration, easing, expected visual result, reduce-motion behavior | 0.5 ngày |
| 1.2 | Mở rộng `motion-lab.html` thêm section cho MỌI animation | Mỗi animation có interactive demo + controls (speed, easing, reduce-motion) | 1 ngày |
| 1.3 | Tạo `tests/web-e2e/animations.spec.ts` | Playwright test cho từng animation: verify CSS transform/opacity values at key timestamps | 1 ngày |
| 1.4 | Define animation performance budget | Max RAM per animation, max composite layers, frame time target | 0.5 ngày |

### Animation Performance Budget (đề xuất)

| Metric | Target | Lý do |
|--------|--------|-------|
| **Total animation memory** | ≤10MB overhead | Launcher base ~80MB, animations không được vượt 12% |
| **Composite layers** | ≤8 active layers | WinUI composition engine giới hạn; >8 layers gây jank trên Intel HD 4600 |
| **Frame time** | ≤16ms (60fps) | Mọi animation phải fit trong 1 frame budget |
| **Storyboard objects** | ≤20 concurrent | Mỗi Storyboard = heap allocation; GC pressure nếu quá nhiều |
| **Spring physics** | Chỉ GPU-tier Full | Lite tier dùng simple easing thay vì spring |
| **Connected Animation** | Max 1 active | Chuẩn bị + chạy đồng thời 2 connected anim gây flicker |
| **Backdrop blur** | Chỉ GPU-tier Full | Acrylic brush expensive trên low-end GPU |
| **Staggered entrance** | Max 12 items/batch | >12 items → virtualize, animate only visible viewport |

### Reduce Motion Behavior Matrix

| Animation | Normal | Reduce Motion |
|-----------|--------|---------------|
| A1 Press Scale | Spring/EaseOut 100ms | Instant (no animation) |
| A2 Hover Fill Sweep | Opacity 200ms | Instant opacity change |
| B1 Staggered Entrance | Slide+Fade 250ms × N | All appear instantly |
| B2 Card Hover Lift | Scale 1.02 + shadow 200ms | Border color change only |
| B6 Shine Sweep | Translate+Opacity 400ms | Disabled |
| C2 Tab Cross-fade | Fade+Slide 250ms | Instant swap |
| D1 Dialog Entrance | Scale+Slide+Fade 250ms | Fade only 100ms |
| E1 Toast Slide-in | Slide 60px + Fade 300ms | Fade only 150ms |
| G1 Connected Animation | Fly between elements | Cross-fade 150ms |
| G3 Spring Physics | SpringVector3 | EaseOutCubic equivalent |
| G5 Backdrop Blur | Acrylic brush | Solid semi-transparent |
| Empty State Float | Loop 2s | Static icon |

---

## Phase 2: Tối ưu RAM & Binary Size (1-2 ngày)

### RAM Optimization

| # | Technique | Tiết kiệm ước tính | Effort |
|---|-----------|-------------------|--------|
| 2.1 | **Object pooling cho Storyboard** | ~2-3MB (tránh GC churn) | 0.5 ngày |
| 2.2 | **Lazy attach animations** — chỉ attach khi element enters viewport | ~1-2MB (không attach cho off-screen cards) | 0.5 ngày |
| 2.3 | **Detach on unload** — remove handlers khi element rời visual tree | Prevent leak | 0.5 ngày |
| 2.4 | **ConditionalWeakTable đã dùng cho B6** — mở rộng pattern cho TẤT CẢ attach methods | Prevent duplicate handlers | 0.25 ngày |
| 2.5 | **GPU-tier gating** — skip spring/backdrop/shine trên Lite tier | ~3-5MB composition memory | 0.25 ngày |
| 2.6 | **Stagger cap** — max 12 items animate, rest instant | ~1-2MB với list 50+ items | 0.25 ngày |

### Implementation: Storyboard Pool

```csharp
// Thay vì new Storyboard() mỗi lần → reuse từ pool
internal static class StoryboardPool
{
    private static readonly ConcurrentBag<Storyboard> _pool = new();
    private const int MaxPoolSize = 32; // Cap để tránh unbounded growth

    public static Storyboard Rent() =>
        _pool.TryTake(out var sb) ? sb : new Storyboard();

    public static void Return(Storyboard sb)
    {
        sb.Stop();
        sb.Children.Clear();
        if (_pool.Count < MaxPoolSize)
            _pool.Add(sb);
    }
}
```

### Binary Size Optimization

| # | Technique | Tiết kiệm ước tính | Effort |
|---|-----------|-------------------|--------|
| 2.7 | **PublishReadyToRun=true** | Startup -30%, size +5-10MB (trade-off acceptable) | 0.25 ngày |
| 2.8 | **TrimMode=full** (thay vì partial) | ~5-10MB smaller binary | 0.5 ngày (cần test kỹ) |
| 2.9 | **SingleFile publish** | Giảm file count, slight size reduction | 0.25 ngày |
| 2.10 | **Remove unused XAML resources** | Audit MkVibe tokens, remove unused brushes | 0.5 ngày |

> ⚠️ TrimMode=full có thể break reflection-based code. Phải migrate IL2026 suppression trước (P0 item #3 trong CODEBASE_REVIEW).

---

## Phase 3: Gắn Animation Vào UI Thực Tế (2-3 ngày)

### Mapping: Animation → UI Location

| Animation | Nơi gắn | File | Status |
|-----------|---------|------|--------|
| A1 Press Scale | Tất cả Button trong app | Global style / Attached property | ❌ Chưa global |
| A2 Hover Fill Sweep | Mod cards, Instance cards | ModCard.xaml, InstancesPage.xaml | ❌ Chưa rõ |
| A4 Icon Micro-bounce | Sidebar nav icons | MainWindow.xaml | ❌ Chưa |
| B1 Staggered Entrance | Instance list, Mod search results | InstancesPage, ModBrowserView | ❌ Chưa rõ |
| B2 Card Hover Lift | Version cards (wizard step 1), Loader cards (step 2) | CreateInstanceDialog.xaml | ❌ Chưa rõ |
| B3 Delete Reflow | Instance delete, Mod uninstall | InstanceDetailPage, ModBrowserView | ❌ Chưa |
| B4 Insert Slide-in | New instance created, Mod installed | InstancesPage, ModBrowserView | ❌ Chưa |
| B6 Shine Sweep | Selected card highlight | Wizard steps | ❌ Chưa |
| C1 Tab Underline Slide | Settings tabs, Instance detail tabs | SettingsPage, InstanceDetailPage | ❌ Chưa |
| C2 Tab Cross-fade | Tab content switch | SettingsPage, InstanceDetailPage | ❌ Chưa |
| D1 Dialog Entrance | CreateInstanceDialog, OptifineInstallDialog, ProjectDetailDialog | respective .xaml.cs | ❌ Chưa rõ |
| D2 Content Stagger | Dialog inner content | All dialogs | ❌ Chưa |
| E1 Toast Slide-in | Notification toasts | NotificationService | ❌ Chưa rõ |
| E2 Success Check Draw | Install success badge | ModBrowserView | ❌ Chưa |
| E4 Progress Bar Smooth | Download/install progress | InstanceDetailPage | ❌ Chưa |
| F1 Label Float | Search input, Instance name input | CreateInstanceDialog, ModBrowserView | ❌ Chưa |
| F4 Search Icon Morph | Search box clear button | ModBrowserView, InstancesPage | ❌ Chưa |
| G1 Connected Animation | Cover thumbnail → Detail page | InstancesPage → InstanceDetailPage | ❌ Chưa |
| G2 Implicit Animations | ItemsRepeater reflow | InstancesPage, ModBrowserView | ❌ Chưa |
| G3 Spring Physics | Button press (upgrade from A1) | Global | ❌ Chưa |
| G5 Backdrop Blur | Dialog overlay, Catalog overlay | Dialogs | ❌ Chưa |
| Empty State Float | Empty library icon | InstancesPage | ❌ Chưa |
| Thumbnail Fade-in | Cover images load | ModCard, Instance cards | ❌ Chưa |
| Card Drop Bounce | Drag-drop mod/resource pack | InstanceDetailPage | ❌ Chưa |

### Ưu tiên gắn (theo user impact)

1. **B1 Staggered Entrance** cho instance list — first impression
2. **D1 Dialog Entrance** cho CreateInstanceDialog — wizard flow
3. **A1 Press Scale** global — tactile feedback everywhere
4. **E1 Toast Slide-in** — notification visibility
5. **C2 Tab Cross-fade** — navigation smoothness
6. **G1 Connected Animation** — premium feel cho cover → detail transition

---

## Phase 4: Testing Strategy (1-2 ngày)

### HTML-Level Testing (Playwright)

```typescript
// tests/web-e2e/animations.spec.ts
test.describe('Animation Specs', () => {
  test('A1 Press Scale: button scales to 0.95 on pointerdown', async ({ page }) => {
    await page.goto('/motion-lab.html');
    const btn = page.locator('#demo-a1-button');
    await btn.dispatchEvent('pointerdown');
    const transform = await btn.evaluate(el => getComputedStyle(el).transform);
    expect(transform).toContain('scale(0.95'); // Approximate match
  });

  test('B1 Staggered Entrance: items appear with 30ms delay each', async ({ page }) => {
    await page.goto('/motion-lab.html#b1');
    const items = page.locator('.demo-b1-item');
    const opacities = await items.evaluateAll(els =>
      els.map(el => parseFloat(getComputedStyle(el).opacity))
    );
    // At t=100ms: first 3 items should be visible, rest still fading
    expect(opacities[0]).toBeGreaterThan(0.8);
    expect(opacities[5]).toBeLessThan(0.5);
  });

  test('Reduce Motion: all animations disabled when toggle is ON', async ({ page }) => {
    await page.goto('/motion-lab.html');
    await page.click('#mlReduceMotionToggle');
    const btn = page.locator('#demo-a1-button');
    await btn.dispatchEvent('pointerdown');
    // Should have no transform (instant state change)
    const transform = await btn.evaluate(el => getComputedStyle(el).transform);
    expect(transform).toBe('none');
  });
});
```

### WinUI-Level Testing (Manual + Future Automation)

| Test Type | Tool | Coverage |
|-----------|------|----------|
| Visual smoke | Manual checklist | Every animation triggers correctly |
| Performance | Windows Performance Analyzer | Frame time ≤16ms, memory ≤ budget |
| Reduce motion | Toggle in Settings → verify | All animations respect setting |
| GPU tier | Override to Lite → verify | Spring/backdrop/shine disabled |
| Regression | Screenshot comparison (future) | Baseline screenshots per animation |

### Performance Measurement Script

```powershell
# scripts/bench-animation-perf.ps1
# Đo RAM + frame time khi chạy tất cả animations đồng thời
# Output: JSON report so sánh với budget
```

---

## Tổng Effort & Priority

| Phase | Effort | Priority | Dependencies |
|-------|--------|----------|--------------|
| Phase 1: Spec + HTML Test | 2-3 ngày | 🔴 Cao | None |
| Phase 2: RAM/Binary Opt | 1-2 ngày | 🟡 Trung bình | P0 #3 (source-gen migration) |
| Phase 3: Attach to UI | 2-3 ngày | 🔴 Cao | Phase 1 |
| Phase 4: Testing | 1-2 ngày | 🔴 Cao | Phase 1 + 3 |
| **Tổng** | **6-10 ngày** | | |

### Recommended Execution Order

```
Phase 1 (Spec + HTML) → Phase 3 (Attach top 6) → Phase 4 (Test top 6)
     ↓
Phase 2 (Optimize) → Phase 3 (Attach remaining) → Phase 4 (Full test)
```

Bắt đầu với Phase 1 vì nó tạo foundation cho mọi phase sau. Motion Lab HTML đã có sẵn, chỉ cần mở rộng + thêm Playwright tests.

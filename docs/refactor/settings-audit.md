# Settings Page Audit — Hybrid Redesign S1-S4

**Date:** 2026-11-17  
**Source:** `src/Vaz.WinUI/Views/SettingsPage.xaml` + `SettingsPage.xaml.cs` + `SettingsViewModel.cs`  
**Constraint:** read-only audit. No code change.

---

## 1. Hiện trạng

- **File chính:** `src/Vaz.WinUI/Views/SettingsPage.xaml` (761 dòng)
- **Code-behind:** `src/Vaz.WinUI/Views/SettingsPage.xaml.cs`
- **ViewModel:** `src/Vaz.WinUI/ViewModels/SettingsViewModel.cs`
- **Sections hiện tại:** 8 section (Border + StackPanel), mỗi section hiển thị theo category chip visibility converter.
- **Số controls ~:** 40 controls (ComboBox, ToggleSwitch, Slider, NumberBox, TextBox, Button, InfoBar, ListView, Image).
- **Số property bind ViewModel ~:** 30 (Languages, Themes, Accents, JvmPresets, ThreadOptions, Mirrors, BandwidthOptions, SelectedLanguage/LaunchAction/JvmPreset/Theme/Accent/DownloadThreads/Mirror/Bandwidth, plus ~20 observable settings + Categories + SelectedCategory).

### Category chips (hiện tại)
`SettingsViewModel.cs:64-75`
- `all`, `launcher`, `java`, `appearance`, `network`, `discord`, `storage`, `versions`, `about`

---

## 2. Critical Settings (KHÔNG ĐƯỢC XÓA)

| Property | XAML | Mô tả | Bắt buộc giữ |
|---|---|---|---|
| Language | ComboBox SelectedLanguage | Ngôn ngữ hiển thị | YES |
| LaunchAction | ComboBox SelectedLaunchAction | Hành vi khi khởi chạy | YES |
| CloseToTray | ToggleSwitch | Thu nhỏ khay | YES |
| AutoCheckUpdates | ToggleSwitch | Tự động check update | YES |
| JavaPath | TextBox + DetectJavaButton | Đường dẫn Java | YES |
| MinRamMb/Xmx | Slider+NumberBox | RAM Xms/Xmx | YES |
| JvmPreset | ComboBox | Preset cờ JVM | YES |
| JvmArgs | TextBox | Cờ JVM bổ sung | YES |
| WindowWidth/Height | NumberBox | Kích thước cửa sổ | YES |
| StartFullscreen | ToggleSwitch | Toàn màn hình | YES |
| Theme | ComboBox | Theme Dark/Light/Obsidian | YES |
| AccentColor | ListView | Màu accent | YES |
| GpuTier | ComboBox | GPU tier | YES |
| ReduceMotion | ToggleSwitch | Giảm chuyển động | YES |
| UiSoundEnabled | ToggleSwitch | Âm thanh xúc giác | YES |
| NotificationDndEnabled | ToggleSwitch | DND | YES |
| NotificationSoundEnabled | ToggleSwitch | Âm thanh TB | YES |
| NotificationShowSuccess/Error/Warning/Progress | ToggleSwitch x4 | Loại TB | YES |
| DownloadThreads | ComboBox | Luồng tải | YES |
| DownloadMirror | ComboBox | CDN | YES |
| BandwidthLimit | ComboBox | Băng thông | YES |
| DiscordRpc | ToggleSwitch | Discord RP | YES |
| DiscordStatus | TextBox | Trạng thái custom | YES |
| DiscordShowInstance | ToggleSwitch | Show instance | YES |
| AnonymousTelemetry | ToggleSwitch | Crash report | YES |
| DataPath/BackupPath | TextBox + Open buttons | Đường dẫn dữ liệu | YES |
| CacheSizeText | TextBlock + ClearCache button | Xóa cache | YES |
| VersionsTab | UserControl | Quản lý phiên bản | YES |
| OsSpec/CpuSpec/GpuSpec/RamSpec/JavaSpec | Spec Grid | Thông số máy | YES |
| CheckForUpdatesCommand | Button | Check update | YES |
| ExportDiagnostic | Button | Export JSON | YES |
| ResetCommand | Button | Reset default | YES |
| SaveCommand | Button | Lưu | YES |

---

## 3. MkVibe Tokens

### Có sẵn (đã dùng trong SettingsPage.xaml)
- `MkVibeSurfaceBrush` — đặt mặt nền
- `MkVibeMutedTextBrush` — chữ phụ
- `MkVibeAccentBrush` — chấm nhấn icon + button
- `VazAccentBrush` — chính là `#10B981` (alias accent)
- `VazAccentSubtleBrush` — chip active
- `VazAccentButtonStyle` — button style
- `VazRadiusSm` = 7, `VazRadiusMd` = 12
- `VazPaddingMd` = 16, `VazPaddingLg` = 24
- `MkVibeUiFont` — Segoe UI Variable Text (dùng ở loader/wizard, chưa dùng ở Settings section header)

### Cần thêm (cho Hybrid redesign)
- `MkVibeAccentBrush` key mới dành riêng section header (hiện `VazAccentBrush` dùng chung, OK nhưng nên đổi tên rõ hơn)
- `MkVibeSectionHeaderStyle` — TextBlock style (Segoe UI Variable Text, 14px, accent color)
- `MkVibeSidebarItemStyle` — RadioButton/Toggle style (active state)
- `MkVibeCardCorner` = 8 (hiện SettingsCardStyle dùng VazRadiusMd=12, đề xuất 8 cho hybrid mượt hơn)

---

## 4. Mockup Hybrid Layout

```
┌──────────────────────────────────────────────────────────────────┐
│  Cài đặt                                    [Lưu] [Mặc định]     │
│  Cấu hình toàn diện launcher, Java, giao diện...                  │
├────────────┬─────────────────────────────────────────────────────┤
│            │  Khởi chạy & Hệ thống                         [⌄]  │
│  ⚙ Chung   │  ┌──────────────────────────────────────────────┐ │
│  ☕ Java    │  │ Ngôn ngữ [Tiếng Việt ▾]                      │ │
│  🎨 GDC    │  │ Khi khởi chạy [Ẩn launcher ▾]                │ │
│  🌐 Mạng   │  │ [✓] Thu nhỏ khay hệ thống                     │ │
│  💬 Discord│  │ [✓] Tự động check update                      │ │
│  💾 Lưu trữ│  └──────────────────────────────────────────────┘ │
│  📦 Phiên bản                                             [⌄]  │
│  ℹ️ Thông tin│  ┌──────────────────────────────────────────────┐ │
│            │  │ Java đã phát hiện                              │ │
│            │  │ [Java 21 · Temurin] [Chọn]                     │ │
│            │  │ RAM Xms [2048 ████████░░] 2048MB               │ │
│            │  │ RAM Xmx [4096 ████████░░░░] 4096MB             │ │
│            │  └──────────────────────────────────────────────┘ │
└────────────┴─────────────────────────────────────────────────────┘
```

**Sidebar:** 200-240px, `VazPaneBackgroundBrush`, item có icon Fluent 20px + label, active = accent left border + bold.  
**Content:** padding 24px, section header Segoe UI Variable Text 14px accent, card MkVibeSurfaceBrush + border + radius 8 + padding 16.  
**Behavior:** click sidebar item → switch `SelectedCategoryKey` → visibility converter show/hide section. Mỗi section có nút collapse mũi tên `[⌄]` (optional S3).

---

## 5. Sidebar Items Đề xuất

| Key | Label | Icon | Mapping |
|---|---|---|---|
| `launcher` | Chung | `\uE770` | #1 Khởi chạy |
| `java` | Java & RAM | `\uE950` | #2 Java |
| `appearance` | Giao diện | `\uE790` | #3 GDC + #3.1 Notifications |
| `network` | Mạng & Tải | `\uE896` | #4 Mạng |
| `discord` | Discord | `\uE717` | #5 Discord |
| `storage` | Lưu trữ | `\uE8B7` | #6 Lưu trữ |
| `versions` | Phiên bản | `\uE8F1` | #7 Versions |
| `about` | Thông tin | `\uE946` | #8 About + disk/logs |

**Ghi chú:** Section Notifications (DND, sound, 4 category) đang nằm trong Appearance (#3) → giữ nguyên trong sidebar `appearance` để không phá binding. Không tách riêng.

---

## 6. Phân chia S1-S4

### S1 (P1) — Sidebar navigation skeleton
**Scope:**
- Thêm `NavigationView` hoặc `ListView` trái (200px) vào `SettingsPage.xaml`.
- Migrate `ItemsControl` category chips → `SelectedCategoryKey` bind vào sidebar `SelectedItem`.
- Mỗi section giữ nguyên content, chỉ thay đổi visibility trigger từ sidebar.
- Giữ nguyên tất cả binding ViewModel (`x:Bind` không đổi).

**Risk:** TB — move controls có thể hỏng binding nếu DataContext/ElementName thay đổi.  
**Test:** toggle tất cả setting sau khi mở sidebar mới, confirm bind work.  
**Rollback:** giữ nguyên `ItemsControl` cũ (ẩn đi), chỉ bật sidebar khi S1 done.

### S2 (P1) — Card sections + icon
**Scope:**
- Wrap mỗi section trong `Border` `SettingsCardStyle` (đã có sẵn).
- Thêm `FontIcon` mỗi row (20px, `VazAccentBrush`).
- Thêm subtitle cho mỗi control (CaptionTextBlockStyle, muted text).

**Risk:** Thấp — chỉ thêm visual, không đổi logic.  
**Test:** scroll settings, xem icon + subtitle hiện đúng.

### S3 (P2) — Vibe tokens + section header
**Scope:**
- Section header dùng `MkVibeUiFont` (Segoe UI Variable Text) size 14px, accent.
- Border/radius theo token: `VazRadiusMd` hoặc `MkVibeBlockCorner` mới (8).
- Sidebar active state: left border 3px accent + background `VazAccentSubtleBrush`.

**Risk:** Thấp — chỉ resource swap.  
**Test:** chuyển theme Dark/Light/Obsidian, section header đổi màu đúng.

### S4 (P2) — Info cards
**Scope:**
- **Version card:** `ViewModel.VersionLabel` + build date + commit hash (cần thêm property vào ViewModel).
- **Disk usage card:** instance size, cache size, log size (cần service đo disk usage, hiện có `CacheSizeText` chỉ cache).
- **Java card:** detected versions count + selected path.
- **Logs card:** button "Mở thư mục log" + "Xóa log cũ" (cần service/command mới).

**Risk:** TB — cần thêm code (properties, services).  
**Test:** card hiển thị đúng số liệu, button hoạt động.

---

## 7. MkVibe Tokens — Tổng hợp

### Đã có sẵn
- `MkVibeSurfaceBrush`, `MkVibeTextBrush`, `MkVibeMutedTextBrush`, `MkVibeGlintBrush`, `MkVibeFurnaceBrush`
- `MkVibePixelBorderBrush`, `MkVibeSlotHighlightBrush`, `MkVibeSlotSubtleBorderBrush`, `MkVibeWoodCardBorderBrush`
- `MkVibeOverlayDimBrush`, `MkVibeInputFloatingLabelBrush`
- `MkVibeUiFont` (Segoe UI Variable Text)
- `VazAccentBrush`, `VazAccentHoverBrush`, `VazAccentPressedBrush`, `VazAccentSubtleBrush`
- `VazRadiusSm`(7), `VazRadiusMd`(12), `VazRadiusLg`(16)
- `VazPaddingMd`(16), `VazPaddingLg`(24)

### Cần thêm
| Token | Giá trị | Mục đích |
|---|---|---|
| `MkVibeSectionHeaderStyle` | TextBlock style | Segoe UI Variable Text 14px, accent, spacing 4px |
| `MkVibeSidebarItemStyle` | RadioButton style | Active state + hover + focus |
| `MkVibeCardCorner` | CornerRadius 8 | Card border radius chuẩn hybrid |

---

## 8. Câu hỏi mở cho Master

1. Sidebar có cần collapsible (auto-hide khi window hẹp) không?
2. Section có cần expand/collapse (mũi tên `[⌄]`) không?
3. Disk usage card: instance size bao gồm mods? Chỉ world? Cả hai?
4. Logs card: xóa log cũ = xóa tất cả log hay chỉ log > 7 ngày?
5. Version card: hiển thị commit hash đầy đủ hay rút gọn 7 ký tự đầu?

---

## 9. Chia Phase Chi tiết

| Phase | Tên | Scope | Risk | Ước lượng |
|---|---|---|---|---|
| S1 | Sidebar nav skeleton | Thêm sidebar trái, bind SelectedCategoryKey, migrate visibility | TB | 1-2h |
| S2 | Card sections + icon | Wrap section trong Border, thêm icon mỗi row, subtitle | Thấp | 1h |
| S3 | Vibe tokens + header | Segoe UI Variable Text header, accent sidebar active, radius token | Thấp | 30p |
| S4 | Info cards | Version, disk, Java, logs cards + services | TB | 2-3h |

---

## 10. Commit

```bash
git add docs/refactor/settings-audit.md
git commit -m "docs(refactor): audit settings page for hybrid redesign S1-S4"
git log -1 --oneline
```

**Hash:** _(chạy commit để lấy)_

---

## 11. Tóm tắt

- **Sections:** 8 (launcher, java, appearance, network, discord, storage, versions, about)
- **Controls:** ~40
- **Bindings:** ~30
- **Critical settings:** 28 (liệt kê đầy đủ ở mục 2)
- **MkVibe tokens có sẵn:** 13 brush + 3 radius + 2 padding + 1 font
- **Cần thêm:** 3 token (style sidebar, style header, corner radius 8)
- **S1-S4:** đã chia rõ scope/risk/ước lượng
- **Câu hỏi mở:** 5 (mục 8)

# S1 — Settings Sidebar Skeleton Report
Date: 2026-11-17
HEAD before: 0b4e4d1

## Bước 1 — Audit XAML hiện trạng

### 8 Sections (file:line trước khi sửa)
| # | Section | Key | Line start | Visibility |
|---|---|---|---|---|
| 1 | Khởi chạy & Hệ thống | launcher | 152 | SettingsSectionVis |
| 2 | Java & Bộ nhớ RAM | java | 200 | SettingsSectionVis |
| 3 | Giao diện & Trải nghiệm | appearance | (tiếp) | SettingsSectionVis |
| 4 | Mạng & Tải xuống | network | 489 | SettingsSectionVis |
| 5 | Discord & Riêng tư | discord | 540 | SettingsSectionVis |
| 6 | Lưu trữ & Dữ liệu | storage | 627 | SettingsSectionVis |
| 7 | Phiên bản | versions | 670 | SettingsSectionVis (settings:VersionsTab) |
| 8 | Thông tin & Chẩn đoán | about | 675 | SettingsSectionVis |

### x:Name list (không đổi)
- SettingsRoot (Page), GpuTierCombo (ComboBox)

### Bindings giữ nguyên 100%
Tất cả {x:Bind ViewModel.X, Mode=TwoWay} giữ nguyên — chỉ thay visual structure.

## Bước 2 — Sidebar skeleton

Dùng RadioButton (GroupName="SettingsNav") với SettingsSidebarItemStyle skeleton.
8 items: launcher / java / appearance / network / discord / storage / versions / about.
Handler: CategoryChip_Loaded + CategoryChip_Checked (tái dùng handler cũ).
Sidebar đặt trong Grid Column=0 (200px fixed), content trong Column=1 (ScrollViewer).

## Bước 3 — Migration

Layout cũ: Grid 4-row (header + chips WrapPanel + sections ScrollViewer + status).
Layout mới: Grid 3-row (header + Grid 2-col [sidebar|content] + status).

Chips WrapPanel (ItemsControl ViewModel.Categories) đã được THAY bằng sidebar RadioButton tĩnh.
CategoryChip_Checked vẫn set ViewModel.SelectedCategory → SettingsSectionVis tự switch — không cần OnSidebarItemClick riêng.

SettingsSidebarItemStyle định nghĩa trong Page.Resources (skeleton đơn giản, style đẹp S2/S3).

## Bước 4 — Handler

Tái dùng CategoryChip_Loaded (set IsChecked từ ViewModel.SelectedCategoryKey) và CategoryChip_Checked (set ViewModel.SelectedCategory, trigger cross-fade animation).
GroupName="SettingsNav" (tách khỏi "SettingsCategory" của chips cũ nếu còn).

## Bước 5 — Gate

| Metric | Kết quả |
|---|---|
| Build Debug | 0 error, 0 warning |
| Build Release | 0 error, 0 warning |
| Test | 518/518 PASS |
| Sidebar 8 items | RadioButton tĩnh, GroupName="SettingsNav" |
| Content switch | SettingsSectionVis converter (đã verify App.xaml line 26) |
| Bindings giữ nguyên | 100% (không đổi path, Command, Click) |

### Critical settings (28 items) — compiler-verified
Build 0 error xác nhận tất cả x:Bind paths hợp lệ:
Language, LaunchAction, CloseToTray, AutoCheckUpdates,
JavaPath, DetectJavaCommand, HasJavaWarning, IsDetectingJava, DetectedJavaVersions, HasDetectedJava,
MinRamMb, RamMb, JvmPreset, JvmArgs, WindowWidth, WindowHeight, StartFullscreen,
Themes, SelectedTheme, Accents, SelectedAccent, GpuTier, ReduceMotion, UiSoundEnabled,
NotificationDndEnabled, NotificationSoundEnabled, NotificationShowSuccess, NotificationShowError,
NotificationShowWarning, NotificationShowProgress,
ThreadOptions, Mirrors, BandwidthOptions,
DiscordRpc, DiscordStatus, DiscordShowInstance, AnonymousTelemetry,
DataPath, BackupPath, CacheSizeText,
VersionsTab (settings:VersionsTab element),
VersionLabel, OsSpec, CpuSpec, GpuSpec, RamSpec, JavaSpec,
SaveCommand, ResetCommand, CheckForUpdatesCommand, ExportDiagnosticCommand,
ClearCacheCommand, OpenFolderCommand, LoadCommand.

## Files thay đổi
- src/Vaz.WinUI/Views/SettingsPage.xaml: layout sidebar skeleton S1
  (SettingsSidebarItemStyle định nghĩa trong Page.Resources)

## KHÔNG tag, KHÔNG push
Confirmed.

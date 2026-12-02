# STATE.md — Vaz (Vazer Launcher)

> Cập nhật: 2026-12-02. Số liệu đo trực tiếp trên máy: `dotnet build Vaz.sln` + `dotnet test Vaz.sln` + `dotnet test tests/Vaz.UiTests`.

## Đợt gần nhất

**v0.19.0** (2026-11-10) — xem CHANGELOG.

## Mốc test

| Chỉ số | Giá trị (đo 2026-12-02) | Nguồn |
|--------|---------|-------|
| Tổng test xUnit | **518/518 pass**, 0 skip | `dotnet test Vaz.sln` |
| CI floor (MIN_TESTS) | 460 (sàn, không phải số chính xác) | `.github/workflows/ci.yml` |
| Build warnings | **0** (Debug, `--no-incremental`) | `dotnet build Vaz.sln` |
| Static check | PASSED (build + test + agent config) | `scripts/check.ps1 -Scope static` |
| UI smoke (FlaUI) | **1/1 pass**, 6 ảnh | `dotnet test tests/Vaz.UiTests/Vaz.UiTests.csproj` |
| Playwright E2E | **HỎNG toàn bộ, không bảo vệ app** | `tests/web-e2e/` test trang HTML mẫu trong `docs/design-preview/`, không test WinUI |


## Việc còn mở

1. **TreatWarningsAsErrors cho Core** — ghi chú trong `Directory.Build.props`: "bật riêng cho Core ở phase sau (19.2)". Chưa bật. **`Vaz.WinUI` đã bật** (2026-12-02, cùng analyzer `Microsoft.VisualStudio.Threading`).
2. **IL2026 → source-gen migration** — `MinecraftVersionService` dùng reflection JSON, suppressed IL2026. Kế hoạch chuyển sang source-gen ở 19.2.
3. **Auto-cleanup `.bak` files** — `instance.json.bak` / `mods.json.bak` giữ lại sau Change Version, chưa có cơ chế dọn.
4. **Legacy Forge ≤1.12.2** — Bị chặn chủ động. Cần legacy Maven source riêng nếu muốn hỗ trợ.
5. **Runtime UI evidence cho Java section** — Screenshot/video bị chặn trong build env (GUI restricted); chỉ có manual script 10 bước.
6. **Contracts chưa triển khai** — 19 contract files trong `docs/contracts/` (cosmetics-shop, crash-analyzer, skin-cape-manager, worlds-manager, ...) chưa có code tương ứng trong src.
7. **Plans chưa thực hiện** — 4 plan files trong `docs/plans/` (accounts-auth-winui, mod-manager-winui, resource-packs-shaders-winui, settings-winui-round2).

## Lỗi đã biết

1. **Intel HD 4600 / driver 2016** — Forge/Fabric game exits silently sau GL/Mixin negotiation. Không thể verify "vào menu" trên máy test này.
2. **NeoForge installer exit code 1** — Đã fix error message rõ hơn, nhưng root cause có thể do environment cụ thể.
3. **Corrupt settings double-escape bug** — Đã fix trong 18.2c (atomic rewrite + .bak recovery).
4. **CmlLib version resolution** — Phải dùng `LaunchVersionName` (tên version CmlLib đã cài), không phải instance ID. Sai tham số → launch fail.
5. **4 hardcoded `1.21.1` fallbacks cũ** — Đã fix trong v0.18.0, thay bằng `Unknown` + wizard guards. Ghi nhận để tránh tái phạm.

## Design system status

- **Đợt 21:** Minecraft Vibe design tokens (`MkVibe*`) đã define trong `MinecraftTheme.xaml`.
- Light/Dark variants đầy đủ. Loader gradient colors đã có.
- Chưa rõ: font Minecraftia.ttf chưa được cung cấp, fallback "Segoe UI".

## Contracts vs Implementation gap

| Contract | Code trong src? | Ghi chú |
|----------|-----------------|---------|
| accounts-auth | ✅ Có | Auth/, Store/ |
| mod-manager | ✅ Có | Mods/, Modrinth/ |
| settings | ✅ Có | Settings/ |
| resource-packs-shaders | ✅ Một phần | InstanceDetailViewModel.ResourcePacksShaders.cs |
| cosmetics-shop | ❌ Chưa | Chỉ contract + feature spec |
| crash-analyzer | ❌ Chưa | Chỉ contract + feature spec |
| skin-cape-manager | ❌ Chưa | Chỉ contract + feature spec |
| worlds-manager | ❌ Chưa | Chỉ contract + feature spec |
| logs-viewer | ❌ Chưa | Chỉ contract + feature spec |
| screenshots-gallery | ❌ Chưa | Chỉ contract + feature spec |
| discover-servers-news | ❌ Chưa | Chỉ contract + feature spec |
| fluid-ui-animation | ❌ Chưa | Chỉ contract + feature spec |
| motion-integration | ❌ Chưa | Chỉ contract + feature spec |
| java-memory-manager | ❌ Chưa | Chỉ contract + feature spec |
| modpack-browser | ❌ Chưa | MrpackImporter tồn tại nhưng browser UI chưa có |

Tổng: 4/19 contracts đã có code, 15/19 chưa triển khai.

## Codebase metrics

| Metric | Giá trị |
|--------|---------|
| Core source files (.cs) | 91 files, 11,808 lines |
| WinUI source files (.cs) | 64 files |
| WinUI XAML files | 26 files |
| WinUI .cs + .xaml tổng | 26,900 lines |
| Unit test files | 43 files, 10,573 lines |
| UI test project | `tests/Vaz.UiTests` (ngoài `Vaz.sln`) |
| E2E test specs | 19 files, chỉ test trang HTML mẫu — không bảo vệ app |
| Automation scripts | 108 files (.ps1/.mjs) |
| Total .cs + .xaml (src + tests) | 221 files |
| Largest file | `InstanceDetailViewModel.cs` 1,805 + `InstanceDetailViewModel.ResourcePacksShaders.cs` 995 = 2,800 lines |
| Largest XAML | `InstanceDetailPage.xaml` 1,943 lines |
| Largest test | ModNetworkAndDependencyTests.cs (1,043 lines) |

## Theme & GPU status

- **AppThemeManager:** 3 themes (dark/light/obsidian), 5 accents (emerald/cyan/violet/amber/rose), reduce-motion support. Runtime mutation, no reload.
- **GpuTierDetector:** Registry-based detection. Intel HD 4600 → Lite; NVIDIA/AMD/Intel Arc → Full. User override supported via GpuTierStore.
- **MkVibe design tokens:** Đợt 21. Light/Dark variants complete. Loader gradients defined. Font Minecraftia.ttf chưa có (fallback Segoe UI).

## JSON serialization

Source-generated `VazJsonContext` (trim-safe). 4 contexts: CamelCase, Accounts, Settings, Plain. ~30 types registered. IL2026 suppression còn ở `MinecraftVersionService` (pending 19.2 migration).

## Evidence automation coverage

108 scripts trong `scripts/`:
- Screenshot capture: accounts, java, modpack, worlds, discover, logs, forge, DPI, animations, themes
- Video recording: wizard demo, forge flows, phase-d evidence
- UIA testing: button finding, dump tree, smoke tests
- Benchmark: animation stress test
- Verification: image integrity check

Evidence collection được tự động hóa cao. Manual testing chỉ cần cho runtime UI trên máy thật (GPU-dependent).

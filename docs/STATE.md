# STATE.md — Vaz (Vazer Launcher)

> Cập nhật: 2026-11-08. Dựa trên CHANGELOG.md, CI config, và evidence đã xác minh.

## Đợt gần nhất

**v0.18.0 "Multi-Version"** (2026-11-06)

Các phase đã hoàn thành trong đợt này:
- 18.1/18.2: Multi-version foundation (ILoaderInstaller Strategy, MinecraftVersionService)
- 18.3: Create Instance Wizard 3 bước
- 18.4: Forge support (headless ≥1.13)
- 18.5: Change Version in-place + rollback
- 18.6: Version Management (Settings tab)
- 18.7/18.7b/18.7c: Java Compatibility (mapper, resolver, Settings UI)
- 19.1: Quality Gate P1 (.editorconfig, Directory.Build.props, CI floor)

## Mốc test

| Chỉ số | Giá trị | Nguồn |
|--------|---------|-------|
| Tổng test xUnit | **463/463 pass** | CHANGELOG v0.18.0, README |
| CI floor (MIN_TESTS) | 460 | `.github/workflows/ci.yml` |
| Build warnings | **0** (Debug + Release) | CHANGELOG v0.18.0 |
| Static check | PASSED (build + test + agent config 12/12) | CHANGELOG v0.18.0 |
| Playwright E2E | Chưa rõ trạng thái hiện tại | `tests/web-e2e/` tồn tại, 20 spec files |

## Việc còn mở

1. **TreatWarningsAsErrors cho Core** — ghi chú trong `Directory.Build.props`: "bật riêng cho Core ở phase sau (19.2)". Chưa bật.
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
| Core source files (.cs) | ~80 files, ~10,087 lines |
| WinUI source files (.cs) | ~40 files, ~6,542 lines |
| WinUI XAML files | ~38 files |
| Unit test files | 39 files, ~9,089 lines |
| E2E test specs | 20 files, ~4,719 lines |
| Automation scripts | 55 files (.ps1/.mjs) |
| Total .cs + .xaml | 337 files |
| Largest file | InstanceDetailViewModel.cs (1,784 + 908 partial = 2,692 lines) |
| Largest test | ModNetworkAndDependencyTests.cs (1,043 lines) |

## Theme & GPU status

- **AppThemeManager:** 3 themes (dark/light/obsidian), 5 accents (emerald/cyan/violet/amber/rose), reduce-motion support. Runtime mutation, no reload.
- **GpuTierDetector:** Registry-based detection. Intel HD 4600 → Lite; NVIDIA/AMD/Intel Arc → Full. User override supported via GpuTierStore.
- **MkVibe design tokens:** Đợt 21. Light/Dark variants complete. Loader gradients defined. Font Minecraftia.ttf chưa có (fallback Segoe UI).

## JSON serialization

Source-generated `VazJsonContext` (trim-safe). 4 contexts: CamelCase, Accounts, Settings, Plain. ~30 types registered. IL2026 suppression còn ở `MinecraftVersionService` (pending 19.2 migration).

## Evidence automation coverage

55 scripts trong `scripts/`:
- Screenshot capture: accounts, java, modpack, worlds, discover, logs, forge, DPI, animations, themes
- Video recording: wizard demo, forge flows, phase-d evidence
- UIA testing: button finding, dump tree, smoke tests
- Benchmark: animation stress test
- Verification: image integrity check

Evidence collection được tự động hóa cao. Manual testing chỉ cần cho runtime UI trên máy thật (GPU-dependent).

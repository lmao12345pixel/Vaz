# PROJECT_MAP.md — Vaz (Vazer Launcher)

> Tạo ngày 2026-11-08. Chỉ ghi điều đã xác minh trong code.

## 1. Mục đích dự án

Vazer Launcher là ứng dụng desktop Windows (WinUI 3 / .NET 8) để quản lý và khởi chạy Minecraft.
Hỗ trợ 5 mod loader (Vanilla, Fabric, Quilt, NeoForge, Forge), quản lý instance, mod/modpack từ Modrinth,
và tự động ánh xạ Java 8–25 theo phiên bản MC. Dự án độc lập hoàn toàn với UltraPcOptimizer.

## 2. Cây thư mục chính

```
Vaz.sln                          # Solution: 3 project (Core, WinUI, Tests)
src/Vazer.Core/                  # Thư viện lõi: domain logic, không phụ thuộc UI
  Abstractions/                  # Interface + record cốt lõi (IGameLauncher, IInstanceManager, ...)
  Auth/                          # Microsoft MSAL + offline auth
  Extensions/                    # DI registration (AddMinecraftLauncher)
  GameOptions/                   # Đọc/ghi game options (settings.txt)
  Graphics/                      # GPU tier detection
  Http/                          # FileDownloader, retry policy
  Instances/                     # Tạo, xóa, change-version, migration instance
  Java/                          # Adoptium API, Java resolver, version mapper (8–25)
  Json/                          # JSON helpers
  Launch/                        # CmlLib-based game launcher
  Loaders/                       # Strategy: Vanilla/Fabric/Quilt/NeoForge/Forge/OptiFine installers
  Markdown/                      # Lightweight markdown parser
  Modpacks/                      # .mrpack import
  Modrinth/                      # Modrinth API client + models
  Mods/                          # Mod install service, JAR metadata reader
  Settings/                      # Global settings persistence
  Store/                         # Account store (JSON file)
  Versions/                      # Mojang + loader metadata, version management
src/Vaz.WinUI/                   # WinUI 3 desktop app (MVVM)
  ViewModels/                    # CommunityToolkit.Mvvm ViewModels
  Views/                         # XAML pages + code-behind
  Services/                      # UI-layer services (notification, cover cache, GPU)
  Resources/                     # MinecraftTheme.xaml, MinecraftStyles.xaml
  Controls/                      # Custom controls (WrapPanel)
  Models/                        # UI-specific models
tests/Vazer.Core.Tests/          # xUnit test suite (518 tests)
tests/Vaz.UiTests/               # FlaUI UI smoke walkthrough (not in Vaz.sln)
tests/web-e2e/                   # Playwright specs for the HTML prototype (red, not a gate)
docs/                            # Contracts, evidence, plans, design tokens
website/                         # Skin viewer site (static HTML/JS)
scripts/                         # PowerShell check scripts (static, web, runtime)
.github/workflows/ci.yml         # CI: build + test + verify test count ≥ 460
```

## 3. Kiến trúc & luồng dữ liệu

**Pattern:** Strategy (loaders) + Facade (instance creation) + MVVM (UI).

**DI container:** `AddMinecraftLauncher()` đăng ký tất cả service vào `IServiceCollection`.
WinUI `App.xaml.cs` build provider, inject vào ViewModel.

**Luồng tạo instance:**
```
CreateInstanceViewModel → IInstanceCreationService.CreateAsync()
  → LoaderInstallerRegistry chọn ILoaderInstaller theo loaderType
    → ILoaderInstaller.InstallAsync() (tải + cài loader)
  → InstanceManager ghi instance.json
  → Trả InstanceInfo
```

**Luồng launch:**
```
InstanceDetailViewModel → IGameLauncher.LaunchAsync(LaunchParameters)
  → CmlGameLauncher dùng CmlLib.Core để resolve version + start process
  → JavaResolver kiểm tra Java tương thích (warn, không chặn)
```

**Luồng mod:**
```
ModBrowserViewModel → IModrinthClient.SearchAsync() → hiển thị kết quả
  → IModInstallService.InstallAsync() → tải JAR + dependency resolution
  → JarMetadataReader đọc metadata từ JAR
```

## 4. 15 file quan trọng nhất

| # | File | Vai trò |
|---|------|---------|
| 1 | `src/Vazer.Core/Extensions/MinecraftServiceCollectionExtensions.cs` | DI root: đăng ký toàn bộ service |
| 2 | `src/Vazer.Core/MinecraftOptions.cs` | Cấu hình trung tâm (RootPath, Java range, timeouts) |
| 3 | `src/Vazer.Core/Instances/InstanceCreationService.cs` | Facade tạo instance, chọn loader strategy |
| 4 | `src/Vazer.Core/Instances/InstanceManager.cs` | CRUD instance, đọc/ghi instance.json |
| 5 | `src/Vazer.Core/Instances/InstanceMigrationService.cs` | Change version in-place + backup + rollback |
| 6 | `src/Vazer.Core/Launch/CmlGameLauncher.cs` | Launch Minecraft qua CmlLib |
| 7 | `src/Vazer.Core/Loaders/ILoaderInstaller.cs` | Strategy interface cho 5 loader |
| 8 | `src/Vazer.Core/Java/JavaVersionMapper.cs` | Ánh xạ MC version → Java 8/17/21 |
| 9 | `src/Vazer.Core/Java/JavaResolver.cs` | Tìm JDK trên máy (bundled, PATH, Adoptium, Microsoft) |
| 10 | `src/Vazer.Core/Versions/MinecraftVersionService.cs` | Fetch Mojang + loader metadata, cache 24h |
| 11 | `src/Vazer.Core/Mods/ModInstallService.cs` | Cài mod + dependency resolution |
| 12 | `src/Vazer.Core/Modrinth/ModrinthClient.cs` | Modrinth API client |
| 13 | `src/Vaz.WinUI/ViewModels/CreateInstanceViewModel.cs` | Wizard 3 bước tạo instance |
| 14 | `src/Vaz.WinUI/ViewModels/InstanceDetailViewModel.cs` | Trang chi tiết instance (67KB, lớn nhất) |
| 15 | `src/Vaz.WinUI/App.xaml.cs` | WinUI entry point, DI setup |

## 5. Lệnh build, test, kiểm tra tĩnh

```powershell
dotnet build Vaz.sln                # Build (0 warning, WinUI bật TreatWarningsAsErrors)
dotnet test Vaz.sln                 # Chạy 518 xUnit tests
dotnet test tests/Vaz.UiTests       # UI smoke trên app thật (cần desktop session, ngoài sln)
.\scripts\check.ps1 -Scope static   # Build + test + validate agent config
npm run check:web                   # Playwright E2E (cần npm install + chromium)
npm run check:all                   # static + web
```

CI (`ci.yml`): build Debug → test → verify tổng test ≥ 460 (MIN_TESTS).

## 6. Quy ước đặt tên & nơi đặt test mới

- **Namespace:** `Vazer.Core.<Folder>` cho core, `Vaz.WinUI.<Folder>` cho UI.
- **Interface:** tiền tố `I` (IGameLauncher, IInstanceManager).
- **Test:** đặt trong `tests/Vazer.Core.Tests/`, tên `<ClassName>Tests.cs`.
- **Test E2E web:** đặt trong `tests/web-e2e/`, tên `<feature>.spec.ts`.
- **Evidence:** báo cáo + screenshot lưu tại `docs/evidence/dot<N>/`.
- **Commit:** mỗi mục một commit riêng, đánh số theo đợt (ví dụ 18.3a.2).
- **Style:** `.editorconfig` quy định indent 4 spaces, LF, UTF-8, `var` preferred.
- **Nullable:** bật toàn solution (`<Nullable>enable</Nullable>`).

## 7. Dependencies chính (NuGet)

**Vazer.Core:**
| Package | Version | Vai trò |
|---------|---------|---------|
| CmlLib.Core | 4.0.6 | Minecraft launcher library (resolve version, launch process) |
| Microsoft.Identity.Client | 4.91.0 | MSAL OAuth (Microsoft → Xbox Live → Minecraft) |
| Microsoft.Identity.Client.Extensions.Msal | 4.91.0 | Token cache persistence |
| System.Text.Json | 10.0.12 | JSON serialization |
| Microsoft.Extensions.Http | 10.0.12 | IHttpClientFactory |
| Microsoft.Extensions.Options | 10.0.12 | Options pattern |
| Microsoft.Extensions.DependencyInjection.Abstractions | 10.0.12 | DI abstractions |
| Microsoft.Extensions.Logging.Abstractions | 10.0.12 | Logging abstractions |

**Vaz.WinUI:**
| Package | Version | Vai trò |
|---------|---------|---------|
| Microsoft.WindowsAppSDK | 1.5.250108004 | WinUI 3 runtime |
| Microsoft.Windows.SDK.BuildTools | 10.0.26100.4654 | WinUI build tools |
| CommunityToolkit.Mvvm | 8.3.2 | MVVM framework (ObservableObject, RelayCommand) |
| Microsoft.Extensions.Hosting | 8.0.1 | Generic host for DI |
| Microsoft.Extensions.Configuration.Json | 8.0.1 | appsettings.json binding |

**Dev:**
| Package | Version | Vai trò |
|---------|---------|---------|
| @playwright/test | 1.64.1 | Web E2E testing |

## 8. Design system

- **Design tokens:** `docs/design/tokens.json` — màu, spacing, typography cho web prototype.
- **WinUI theme:** `src/Vaz.WinUI/Resources/MinecraftTheme.xaml` — "MkVibe*" brushes/colors, Light/Dark variants.
- **WinUI styles:** `src/Vaz.WinUI/Resources/MinecraftStyles.xaml` — block-bordered styles.
- **Quy tắc:** Mọi nơi dùng `{ThemeResource MkVibe...}`, KHÔNG hard-code màu. Prefix `MkVibe*` để tránh đè key cũ (`Minecraft*`, `Vaz*`).
- **Loader gradient colors:** Mỗi loader có Top/Bottom color riêng (Vanilla=green/brown, Fabric=gold, Quilt=purple, NeoForge=red, Forge=gray).

## 9. Auth flow

```
MsalAuthProvider: MSAL OAuth → Xbox Live → XSTS → Minecraft profile
OfflineAuthProvider: UUID offline (demo/dev mode)
CompositeAuthProvider: Chọn provider dựa trên OfflineDemoMode flag
AccountStore: Lưu account list ra JSON file tại {RootPath}/accounts.json
```

## 10. Contracts & features chưa triển khai

19 contract files + 15 feature specs trong `docs/contracts/` và `docs/product/features/`:
- accounts-auth, cosmetics-shop, crash-analyzer, discover-servers-news
- fluid-ui-animation, java-memory-manager, library, logs-viewer
- mod-manager, modpack-browser, motion-integration, motion-system
- prototype-ui-polish, resource-packs-shaders, screenshots-gallery
- settings, skin-cape-manager, website-ui-polish, worlds-manager

Chỉ có accounts-auth, mod-manager, settings, resource-packs-shaders đã có code tương ứng trong src.
Các contract còn lại là kế hoạch tương lai, chưa có implementation.

## 11. Website (skin viewer)

`website/` là static site (HTML/JS/CSS) để xem skin Minecraft.
Không phụ thuộc .NET, chạy độc lập. Assets trong `website/assets/`.

## 12. Quy mô codebase (số liệu thực)

| Thành phần | Số file | Tổng dòng |
|------------|---------|-----------|
| Core (.cs) | ~80 | ~10,087 |
| WinUI (.cs) | ~40 | ~6,542 |
| WinUI (.xaml) | ~38 | chưa rõ |
| Unit tests (.cs) | 39 | ~9,089 |
| E2E tests (.spec.ts) | 20 | ~4,719 |
| Scripts (.ps1/.mjs) | 55 | — |
| **Tổng .cs + .xaml** | **259 + 78 = 337** | — |

**Top 5 file lớn nhất (Core):**
1. `ModInstallService.cs` — 822 dòng
2. `JarMetadataReader.cs` — 572 dòng
3. `MinecraftVersionService.cs` — 441 dòng
4. `JavaResolver.cs` — 404 dòng
5. `CmlGameLauncher.cs` — 388 dòng

**Top 5 ViewModel lớn nhất (WinUI):**
1. `InstanceDetailViewModel.cs` — 1,784 dòng (+ partial 908 dòng)
2. `ModBrowserViewModel.cs` — 1,090 dòng
3. `SettingsViewModel.cs` — 1,001 dòng
4. `MainViewModel.cs` — 551 dòng
5. `AccountViewModel.cs` — 348 dòng

## 13. JSON serialization strategy

`VazJsonContext.cs` dùng **source-generated** `JsonSerializerContext` (trim-safe cho publish):
- `CamelCase` — instance metadata, mods manifest, MSAL payloads
- `Accounts` — account file (camelCase + omit nulls)
- `Settings` — global settings (camelCase)
- `Plain` — Modrinth/mrpack payloads (explicit property names)

~30 types được đăng ký: `MinecraftInstance`, `MinecraftAccount`, `ModsManifest`, `InstalledMod`, `MrpackIndex`, `SearchResult`, `ModrinthProject`, `ProjectVersion`, auth models, `GlobalSettings`, ...

## 14. Theme & accent system (runtime)

`AppThemeManager.cs` quản lý theme/accent/reduce-motion ở runtime:
- **3 themes:** dark (mặc định), light, obsidian (dark sâu hơn)
- **5 accents:** emerald (mặc định), cyan, violet, amber, rose
- **Reduce motion:** tắt `Timeline.AllowDependentAnimations` khi bật
- Đổi màu bằng cách mutate brush instance trong App.xaml → UI cập nhật ngay, không reload
- Accent áp vào WinUI built-in brushes (`AccentFillColorDefaultBrush`, `FocusStrokeColorOuterBrush`, ...) để mọi control tự đổi theo
- Bỏ qua HighContrast dictionary (không ghi đè accessibility theme)

## 15. GPU tier detection

`GpuTierDetector.cs` đọc registry `DriverDesc` của tất cả display adapter:
- **Intel HD 4600 (driver 2016)** → `Lite` (tắt glint, gradient loop, backdrop)
- **NVIDIA / AMD / Intel Arc** → `Full`
- **Không xác định** → `Full` (an toàn)
- User có thể override qua Settings; lưu persistent qua `GpuTierStore`

## 16. Messaging (cross-ViewModel communication)

Dùng `WeakReferenceMessenger` (CommunityToolkit.Mvvm):
- `InstancesChangedMessage` — broadcast khi tạo/xóa instance
- `AccountsChangedMessage` — broadcast khi thêm/xóa account
- ViewModels subscribe để refresh UI mà không cần reference trực tiếp

## 17. Game options & shader support

- `IGameOptionsService` — đọc/ghi `options.txt` của instance Minecraft (parsed + raw mode)
- `GameOptionsPresets` — preset cấu hình game
- `ShaderLoaderResolver` — detect Iris/Oculus/OptiFine trong mod list, kiểm tra PackFormat tương thích MC version, resolve Iris download URL

## 18. Mrpack import flow

```
MrpackImporter.ImportAsync(path)
  → InspectAsync: đọc modrinth.index.json từ ZIP
  → Validate dependencies (minecraft version, loader)
  → Tạo instance mới hoặc merge vào existing
  → Tải overrides (mods, configs, resource packs)
  → Resolve + tải remote files từ Modrinth CDN
  → SHA-512 hash verification mỗi file
```

## 19. Evidence automation scripts

`scripts/` chứa 55 script PowerShell/Node.js tự động hóa evidence collection:
- **Screenshot capture:** `capture-*-screenshots.*` (accounts, java, modpack, worlds, discover, logs, forge, ...)
- **Video recording:** `record-*.ps1` (wizard demo, forge flows, phase-d evidence)
- **UIA testing:** `uia-lib.ps1`, `test-dump-uia.ps1`, `find-button-coords.ps1`
- **Smoke tests:** `smoke-detail-page.ps1`, `test-forge-flow.ps1`, `test-load-500.ps1`
- **Evidence generation:** `generate-all-evidence.ps1`, `verify-evidence-images.ps1`
- **Benchmark:** `bench-animation-stress.ps1`

## 20. Những chỗ dễ sai / bẫy đã biết

1. **WinUI chỉ build x64.** `Platforms=x64` trong csproj; AnyCPU sẽ fail vì WinAppSDK self-contained.
2. **Legacy Forge ≤1.12.2 bị chặn.** Artifact nằm trên Maven layout khác, chưa hỗ trợ.
3. **Intel HD 4600 (driver 2016)** không vào được menu game; Forge/Fabric launch verification phụ thuộc GPU.
4. **`instance.json.bak` / `mods.json.bak`** giữ lại sau Change Version, chưa có auto-cleanup.
5. **IL2026 suppression** trong `MinecraftVersionService` (reflection JSON); cần migrate sang source-gen ở 19.2.
6. **OptiFine HTTP client** phải `AllowAutoRedirect = false` — adloadx trả HTML chứa link, không phải redirect.
7. **CmlLib launch** cần `LaunchVersionName` (tên version đã cài), KHÔNG phải instance ID.
8. **Java mismatch chỉ warn, không chặn.** Auto-download Java đã tắt; user tự cài.
9. **`TreatWarningsAsErrors` chưa bật global.** Bật riêng cho Core ở phase 19.2 (theo comment trong Directory.Build.props).
10. **InstanceDetailViewModel.cs rất lớn (67KB).** Partial class tách ResourcePacksShaders; cẩn thận khi sửa.

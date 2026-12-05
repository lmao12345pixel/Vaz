# Đánh giá toàn diện Vaz Codebase + Phân tích Rust Migration

> Ngày: 2026-11-08 | Người đánh giá: Raez | Dựa trên: PROJECT_MAP.md, STATE.md, source code, docs/evidence
>
> **Đã lỗi thời một phần.** Số liệu dưới đây là của 2026-11-08. Bản mới nhất:
> [docs/evidence/audit-2026-12-02/report.md](evidence/audit-2026-12-02/report.md) — 518 test,
> WinUI đã bật `TreatWarningsAsErrors`, có UI smoke test. Giữ file này làm mốc so sánh.

---

## PHẦN 1: ĐÁNH GIÁ CODEBASE HIỆN TẠI

### 1. Chất lượng Code — Điểm: 8/10

**Điểm mạnh:**
- **Nullable bật toàn solution** (`<Nullable>enable</Nullable>`) — phòng chống null reference từ gốc
- **0 warning** ở cả Debug và Release (sau đợt 19.1) — baseline sạch
- **Source-generated JSON** (`VazJsonContext`) — trim-safe, tránh reflection overhead
- **Async discipline:** `.editorconfig` bật CS4014 + VSTHRD110 ở mức warning, chống fire-and-forget
- **Test coverage cao:** 463 unit tests cho ~10K dòng Core (~22 test/KLOC), test lớn nhất 1,043 dòng *(nay 518 test)*
- **Code comments bằng tiếng Việt rõ ràng**, giải thích "tại sao" chứ không chỉ "làm gì"

**Điểm yếu:**
- **InstanceDetailViewModel.cs quá lớn** (2,692 dòng kể cả partial) — vi phạm Single Responsibility, khó review/test
- **ModBrowserViewModel.cs** (1,090 dòng) và **SettingsViewModel.cs** (1,001 dòng) cũng quá tải
- **IL2026 suppression** trong `MinecraftVersionService` — nợ kỹ thuật, cần migrate sang source-gen
- **VSTHRD110 chưa có hiệu lực thực tế** — thiếu analyzer package, khai báo severity là no-op
- **`.editorconfig` đặt LF nhưng repo dùng CRLF** — chưa chạy `dotnet format`, tiềm ẩn diff lớn khi bật format gate
- **TreatWarningsAsErrors chưa bật** — chỉ là mục tiêu phase 19.2, hiện tại warning mới vẫn có thể lọt

### 2. Kiến trúc — Điểm: 8.5/10

**Điểm mạnh:**
- **Tách biệt Core/UI rõ ràng:** `Vazer.Core` là pure library, không phụ thuộc WinUI — có thể reuse hoặc swap UI
- **Strategy pattern cho loaders:** `ILoaderInstaller` + `LoaderInstallerRegistry` — thêm loader mới chỉ cần implement interface + register
- **Facade cho instance creation:** `IInstanceCreationService` che giấu complexity của loader selection + installation
- **DI-first design:** Mọi service đăng ký qua `AddMinecraftLauncher()`, test dễ dàng với fake/mock
- **MVVM đúng chuẩn:** CommunityToolkit.Mvvm, WeakReferenceMessenger cho cross-VM communication
- **Web-first validation pipeline:** WEB_SPEC → WEB_VALIDATED → APP_IMPLEMENTED → PARITY_VERIFIED — đảm bảo UI behavior khớp contract trước khi port
- **Unpackaged self-contained deployment** — không cần runtime installer trên máy đích

**Điểm yếu:**
- **Không có abstraction layer cho CmlLib** — `CmlGameLauncher` wrap trực tiếp CmlLib.Core, nếu muốn đổi launcher library sẽ phải sửa nhiều
- **WinUI E2E automation chưa có** — testing-strategy ghi rõ "chưa cài Appium/FlaUI", chỉ có manual smoke test
- **15/19 contracts chưa triển khai** — gap lớn giữa spec và implementation
- **Không có event sourcing / command pattern** — state mutation trực tiếp, khó audit/undo
- **GpuTierDetector dùng static singleton** (`Current` property) thay vì DI — khó test, khó mock

### 3. Hiệu năng — Điểm: 7.5/10

**Điểm mạnh:**
- **Self-contained publish** với `TrimMode=partial` — binary nhỏ hơn full framework
- **HTTP client pooling** qua `IHttpClientFactory` — tránh socket exhaustion
- **24h cache** cho Mojang/loader metadata — giảm API calls
- **FileDownloader tập trung** — gom 4 chỗ download trùng lặp, progress reporting thống nhất
- **SHA-512 verification** cho mrpack files — integrity check mà không hy sinh tốc độ

**Điểm yếu:**
- **Reflection-based JSON** trong `MinecraftVersionService` — chậm hơn source-gen, đặc biệt khi parse manifest lớn
- **InstanceDetailPage.xaml 139KB** — XAML khổng lồ, parse/render chậm lúc navigate
- **Không có lazy loading cho mod list** — ModBrowserViewModel 1,090 dòng suggest load tất cả cùng lúc
- **Không có background task queue** — các operation nặng (download, install) chạy trực tiếp trên UI thread risk
- **CoverImageCacheService** — chưa rõ eviction policy, có thể leak memory với nhiều instance
- **GPU tier detection đọc registry mỗi lần khởi động** — nên cache persistent (đã có GpuTierStore nhưng chưa verify frequency)

### 4. Khả năng bảo trì — Điểm: 7/10

**Điểm mạnh:**
- **Documentation xuất sắc:** CHANGELOG chi tiết, evidence reports có screenshot/video, BUILD-NOTES đầy đủ
- **Testing strategy rõ ràng:** 4-tier verification, evidence classification, anti-false-completion rules
- **Agent workflow formalized** — web-verifier/app-verifier separation, parity checklist
- **CI floor (MIN_TESTS=460)** — chặn regression test count
- **Evidence automation** (55 scripts) — giảm manual effort cho screenshot/video collection

**Điểm yếu:**
- **3 ViewModel >1,000 dòng** — onboarding người mới rất khó, refactor risk cao
- **19 contracts nhưng chỉ 4 implemented** — documentation drift risk, specs cũ không được cleanup
- **Không có code coverage threshold trong CI** — quality-gate-p1-report đề xuất ≥80% cho Core nhưng chưa implement
- **Không có automated formatting gate** — `dotnet format --verify-no-changes` chưa thêm vào CI
- **Phụ thuộc nặng vào CmlLib.Core** (external library) — nếu library abandon hoặc breaking change, migration cost cao
- **WinUI 3 ecosystem còn trẻ** — ít community resources, bug fixes chậm từ Microsoft
- **Không có API documentation** (XML doc comments có nhưng chưa generate docs site)

---

## PHẦN 2: ĐỀ XUẤT CẢI TIẾN (theo ưu tiên)

### P0 — Làm ngay (ngăn regression)

| # | Việc | Lý do | Effort |
|---|------|-------|--------|
| 1 | Bật `TreatWarningsAsErrors=true` cho `Vazer.Core.csproj` | Chặn warning mới lọt; Core ổn định trước, WinUI sau | 0.5 ngày |
| 2 | Thêm `Microsoft.VisualStudio.Threading.Analyzers` | VSTHRD110 hiện là no-op; async bugs có thể silently fail | 0.5 ngày |
| 3 | Migrate 5 DTO sang `VazJsonContext` source-gen | Xoá IL2026 suppression; cải thiện startup perf ~5-10% | 1-2 ngày |
| 4 | Thêm `dotnet format --verify-no-changes` vào CI | Chặn style drift; fix LF/CRLF một lần | 0.5 ngày |

### P1 — Làm trong đợt tới (cải thiện maintainability)

| # | Việc | Lý do | Effort |
|---|------|-------|--------|
| 5 | Tách `InstanceDetailViewModel` thành 4-5 partial classes theo feature tab | 2,692 dòng không review nổi; mỗi tab một file riêng | 2-3 ngày |
| 6 | Tách `ModBrowserViewModel` tương tự | 1,090 dòng; tách search/install/update thành services riêng | 1-2 ngày |
| 7 | Thêm code coverage threshold (Core ≥80%) vào CI | Hiện chỉ đếm số test, không đo coverage; test nhiều nhưng cover ít vẫn pass | 1 ngày |
| 8 | Abstract CmlLib behind interface | Giảm coupling; future-proof nếu cần đổi launcher backend | 2-3 ngày |
| 9 | Lazy loading cho mod/resource pack lists | Perf improvement cho instance detail page | 1-2 ngày |

### P2 — Làm khi có thời gian (tech debt + polish)

| # | Việc | Lý do | Effort |
|---|------|-------|--------|
| 10 | Chốt `AnalysisLevel` theo SDK version (ví dụ `8.0`) | Tránh CA warning mới khi nâng SDK | 0.5 ngày |
| 11 | WinUI E2E automation (Appium/FlaUI) | Manual smoke test không scale; blocking PARITY_VERIFIED | 1-2 tuần |
| 12 | Cleanup 15 contracts chưa triển khai hoặc tạo tracking issue | Documentation drift; specs cũ gây confusion | 1 ngày |
| 13 | Generate API docs (DocFX/Sandcastle) | Onboarding + external contributor support | 2-3 ngày |
| 14 | Background task queue cho heavy operations | Prevent UI freeze during download/install | 2-3 ngày |
| 15 | Memory profiling cho CoverImageCacheService | Prevent leak với nhiều instance | 1 ngày |

---

## PHẦN 3: PHÂN TÍCH RUST MIGRATION CHO MINECRAFT LAUNCHER

### 3.1 So sánh stack hiện tại (.NET 8 + WinUI 3) vs Rust

| Tiêu chí | .NET 8 + WinUI 3 (hiện tại) | Rust + egui/iced/slint |
|----------|---------------------------|----------------------|
| **Startup time** | ~1-2s (self-contained, trimmed) | ~100-300ms (native binary, no runtime) |
| **Memory footprint** | ~80-150MB (GC + WinUI runtime) | ~10-30MB (no GC, minimal runtime) |
| **Binary size** | ~30-50MB (self-contained) | ~3-8MB (stripped) |
| **Build time** | ~10-20s (incremental) | ~30-120s (clean), ~5-15s (incremental) |
| **GUI maturity** | WinUI 3: native Windows look, XAML designer, accessibility built-in | egui: immediate mode, custom styling; iced: Elm-like; slint: declarative. Tất cả kém mature hơn WinUI |
| **Windows integration** | Native (registry, WinRT, MSIX, DPI, theming) | FFI required; WinRT bindings tồn tại nhưng incomplete |
| **Minecraft ecosystem** | CmlLib.Core (mature, battle-tested); PrismLauncher/Fabric都用.NET或Java | Không có equivalent crate; phải tự implement version resolution, auth chain, mod metadata parsing |
| **HTTP/JSON** | System.Text.Json + HttpClient (source-gen, pooling) | reqwest + serde (excellent, zero-cost abstractions) |
| **Async** | async/await + Task (mature, GC-managed) | tokio/async-std (powerful nhưng steep learning curve, lifetime complexity) |
| **Testing** | xUnit + Moq + Playwright (rich ecosystem) | cargo test + mockall + wiremock (good but smaller ecosystem) |
| **Developer pool** | Large (.NET/C# developers) | Small (Rust developers); hiring/onboarding khó |
| **Learning curve** | Medium (C# familiar to Java/TS devs) | High (ownership, lifetimes, borrow checker) |
| **Cross-platform** | Windows-only (WinUI 3); MAUI/Avalonia cho cross-plat | Native cross-platform (Windows/Linux/macOS) |
| **Package management** | NuGet (mature, enterprise-grade) | crates.io (growing fast, less vetting) |

### 3.2 Lợi ích thực tế nếu chuyển sang Rust

1. **Performance:** Startup nhanh hơn 5-10x, memory thấp hơn 5-10x. Nhưng Minecraft launcher KHÔNG phải performance-critical app — user mở launcher 1 lần rồi chơi game. Launcher idle 99% thời gian.
2. **Binary size:** Nhỏ hơn 5-10x. Có ý nghĩa nếu distribute qua USB/portable, nhưng self-contained .NET đã chấp nhận được (~30-50MB).
3. **Safety:** Rust's ownership system ngăn data races + use-after-free at compile time. Nhưng C# nullable + analyzer đã cover phần lớn safety concerns trong launcher context.
4. **Cross-platform:** Rust native cross-plat. Nhưng Vaz hiện là Windows-only by design (WinUI 3). Nếu cần Linux/macOS, Avalonia (.NET) rẻ hơn rewrite toàn bộ.

### 3.3 Chi phí thực tế nếu chuyển sang Rust

1. **Rewrite effort:** ~10K dòng Core + ~6.5K dòng WinUI = ~16.5K dòng production code. Ước tính 3-6 tháng full-time cho 1 senior Rust dev, 6-12 tháng cho team不熟悉 Rust.
2. **CmlLib replacement:** Phải tự implement Mojang version manifest parsing, Fabric/Quilt/NeoForge/Forge metadata fetching, auth chain (MSAL→Xbox→XSTS→MC), JAR metadata reading, mrpack importing. Ước tính 2-3K dòng Rust + 2-3 tháng.
3. **GUI rewrite:** WinUI 3 XAML → egui/iced/slint. Mất native Windows look, accessibility, DPI handling, theming. Ước tính 3-4K dòng + 2-3 tháng.
4. **Test rewrite:** 463 unit tests + 20 E2E specs. Ước tính 1-2 tháng.
5. **Ecosystem gap:** Không có Modrinth API crate mature, không có Minecraft auth crate production-ready. Phải tự build + maintain.
6. **Team ramp-up:** Nếu team chưa biết Rust, 2-3 tháng learning trước khi productive.

### 3.4 Kết luận: Có nên chuyển sang Rust?

**KHÔNG NÊN, trừ khi:**
- Mục tiêu là cross-platform (Linux/macOS) VÀ không chấp nhận Avalonia/MAUI
- Team đã có Rust expertise VÀ sẵn sàng invest 6-12 tháng
- Performance/memory là business-critical requirement (không phải với launcher)
- Muốn build open-source launcher để compete với PrismLauncher/HMCL (community-driven, Rust là selling point)

**NÊN GIỮ .NET 8 + WinUI 3 vì:**
- Stack hiện tại đã mature, 463 tests pass, 0 warnings, documentation excellent
- CmlLib.Core là battle-tested library, rewrite = reinvent wheel + introduce bugs
- WinUI 3 cho native Windows experience mà Rust GUI frameworks chưa match được
- Development velocity cao hơn nhiều (C# productivity vs Rust ceremony)
- Team đã có momentum với stack này; switching cost >> marginal benefit
- Launcher là I/O-bound app (network, disk), không phải CPU-bound — Rust's zero-cost abstractions không shine ở đây

**Nếu muốn cải thiện performance mà không rewrite:**
- Bật `PublishReadyToRun=true` → startup nhanh hơn 30-50%
- Migrate remaining reflection JSON sang source-gen → startup nhanh hơn 5-10%
- Lazy loading + virtualization cho lists → UI responsiveness tốt hơn
- Profile-guided optimization (PGO) → 10-20% improvement cho hot paths

Đây là những cải tiến ROI cao hơn nhiều so với full rewrite sang Rust.

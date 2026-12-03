# Đánh giá toàn diện Vaz — 2026-12-02

> Người đánh giá: Raez · Phương pháp: đo thực tại chỗ + đọc source + đối chiếu git · Không sửa gì trong repo
> Phạm vi đã chốt với Master: chấm cả bản đã lưu (HEAD) và bản đang làm dở; **HEAD là bảng chính** dùng để kết luận phát hành.
> Mục đích: trả lời "đã đủ điều kiện phát hành v1.0 chưa, nếu chưa thì chặn ở đâu".

---

## 0. Kết luận

**CHƯA PHÁT HÀNH ĐƯỢC.** Có 4 lý do chặn, tất cả đều kiểm chứng được, không phải cảm nhận:

1. Tầng giao diện — nơi Master đặt mục tiêu số 1 — là tầng **không có một test nào** và đang có **80 cảnh báo async**.
2. Bộ xử lý lỗi toàn cục đang **che giấu crash** (`e.Handled = true` mà không ghi log đầy đủ), nên khi app chết Master không có dữ liệu để tìm nguyên nhân.
3. Tài liệu phát hành đang **nói sai số liệu** ("0 warning", "493 test", "463 test") — nếu phát hành kèm README này là công bố thông tin sai.
4. Cổng kiểm tra tự động **không chạy trên nhánh đang làm việc**, nên 5 commit gần nhất chưa từng qua bất kỳ cổng nào.

Điểm tổng bản đã lưu: **5.8/10**. Bản đang làm dở: **5.4/10** (thấp hơn vì có lỗi treo chưa commit).

Điều đáng nói nhất: **lõi xử lý (Vazer.Core) tốt hơn phần lớn dự án cùng quy mô** — 518 test đều pass, test viết về hành vi thật, build nghiêm ngặt. Vấn đề không nằm ở chất lượng code mà nằm ở **chỗ giáp ranh giữa lõi và giao diện**: đó là nơi không có test, không có cảnh báo bị chặn, và là nơi mọi lỗi người dùng nhìn thấy đều phát sinh.

---

## 1. Mốc chuẩn thực đo

Máy: SDK `8.0.419`. Chạy ngày 2026-12-02, trên cây làm việc hiện tại.

| Hạng mục | Lệnh | Kết quả thật | Tài liệu ghi |
|---|---|---|---|
| Build | `dotnet build Vaz.sln -c Debug` | 0 error, **80 warning**, 5m17s | "0 warning" (README:8, CHANGELOG) |
| Test | `dotnet test Vaz.sln --no-build` | **518 passed / 0 failed / 0 skipped** | 493 (README:8) và 463 (STATE:22) |
| E2E web | `npx playwright test` | **338 test / 19 file — fail 100%** | "20 spec, 4.719 dòng" (STATE:82) |
| Test tầng UI | — | **0** (63 file `.cs` WinUI, 11 ViewModel) | không ghi |
| CI | `.github/workflows/ci.yml:3-7` | chỉ chạy `main`/PR/thủ công | — |
| Contracts | `docs/contracts/` | **5 xong + 3 một phần + 11 chưa có** | "4/19" (STATE:72) |

Toàn bộ 80 warning là `VSTHRD100/101/105` — `async void`, `async lambda`. Đây không phải cảnh báo hình thức: `async void` làm exception thoát khỏi mọi `try/catch` và giết tiến trình. Chúng nằm đúng ở tầng không có test.

---

## 2. Bảng điểm chính — bản đã lưu (HEAD)

| # | Chiều | Điểm | Căn cứ |
|---|---|---|---|
| 1 | Đúng đắn / ổn định | **5.5** | Lõi 518 test pass, 0 skip. Nhưng UI 0 test; 80 warning async; `App.xaml.cs:102` đặt `e.Handled = true` che crash; `MsalAuthProvider.cs:88` chặn thread bằng `GetAwaiter().GetResult()` |
| 2 | Giao diện / UX | **5.0** (cấu trúc) · **chưa chấm được** (chất lượng nhìn) | Đầu tư thật: 3 theme × 5 accent, GPU tier gating, `UiAnimationHelper.cs` 1.232 dòng. Nhưng `InstanceDetailPage.xaml` 1.943 dòng + code-behind **1.448 dòng**, `InstanceDetailViewModel` **2.810 dòng / 3 partial** |
| 3 | Đầy đủ tính năng | **4.0** | Thiếu world manager, logs viewer, screenshots, server list, crash analyzer, cosmetics, skin/cape, modpack browser UI |
| 4 | Kiến trúc / dễ bảo trì | **7.0** | Core tách khỏi WinUI, DI gọn, constructor-injection đầy đủ. Trừ điểm: Core target `net8.0-windows10.0.26100.0` (không phải thư viện thuần); `LoaderInstallerRegistry` đăng ký nhưng không dùng |
| 5 | Kỷ luật quy trình | **5.0** | Có CHANGELOG, evidence, contract — rất tốt so với mặt bằng. Nhưng số liệu sai, README trỏ file đã xóa, CI không phủ nhánh làm việc |
| 6 | Hiệu năng | **6.5** | Có việc tối ưu thật: LRU cap 200 (`da74651`), xoay log `crash.txt`, giải phóng BitmapImage. Chưa có số đo khởi động hiện tại |
| 7 | Bảo mật | **7.5** | Token mã hóa DPAPI `CurrentUser` trước khi ghi đĩa (`AccountStore.cs:221`), plaintext bị null hóa. Không tìm thấy secret hard-code |
| | **Tổng (có trọng số)** | **5.8/10** | Trọng số: ổn định 25, giao diện 25, tính năng 15, kiến trúc 15, kỷ luật 10, hiệu năng 5, bảo mật 5 |

**Về chiều giao diện:** tôi cố ý tách làm hai. Phần "cấu trúc" chấm được bằng số dòng và số tầng. Phần "chất lượng nhìn" thì **không chấm được** — không có test tự động nào nói được giao diện đúng hay sai, và tôi không mở app để nhìn. Master test tay mới là kết luận.

---

## 3. Bảng phụ — bản đang làm dở (working tree)

`git status`: **289 mục** — 195 file bị xóa, 18 file sửa, 76 file chưa track. Nhánh `feat/browse-popular-mods`, **ahead 5 commit**, commit cuối 2026-11-18 (13 ngày trước).

| Thay đổi | Nội dung | Đánh giá |
|---|---|---|
| `src/` 18 file, +205/−50 | Sửa rải ở auth, java, instance, launch, settings, DI, UI, test | Trộn nhiều chủ đề trong một lần sửa — vi phạm quy tắc "mỗi mục một commit" |
| `Vazer.Core.csproj` | Bật `TreatWarningsAsErrors=true`, thêm analyzer `VS.Threading` | **Đây là 2 việc P0 của bản đánh giá 08/11 — đã làm nhưng chưa commit** |
| `Instances/LauncherDetection/` (6 file, chưa track) | Tính năng nhận diện launcher khác | Feature mới, chưa từng qua review/CI |
| `LauncherDetectionService.cs:53-54` | `task.Wait(); return task.Result` | **Lỗi treo UI**: gọi từ property getter `LauncherType` (`InstanceDetailViewModel.Launcher.cs:7`) đang bind trong XAML → chặn UI thread khi mở trang chi tiết |
| `docs/evidence` 195 file xóa | dot15, dot16, dot17, dot19, dot20, dot21, dot22 + các report | Mất toàn bộ dấu vết kiểm chứng của 7 đợt. Khôi phục được bằng `git restore`, nhưng hiện tại README:42 và CHANGELOG:88 trỏ vào file không tồn tại |
| 76 file chưa track | 50+ script `.ps1` debug dùng một lần, `build_result*.txt`, `.agent/*.txt` | Rác tích tụ; `.gitignore` chỉ chặn `*.log`, không chặn `*.txt` |

Điểm bản đang làm dở: **5.4/10** — thấp hơn HEAD vì thêm lỗi treo UI, nhưng cao hơn ở chiều kỷ luật nếu phần sửa được commit tử tế.

**Rủi ro cụ thể:** 205 dòng sửa + một feature mới đang chỉ tồn tại trên đĩa. Không commit, không push, không backup → hỏng ổ là mất trắng.

---

## 4. So với bản đánh giá 2026-11-08 (`docs/CODEBASE_REVIEW.md`)

| Điểm yếu bản cũ nêu | Trạng thái 2026-12-02 |
|---|---|
| `TreatWarningsAsErrors` chưa bật | **Đã sửa — nhưng chỉ trong cây làm việc, chưa commit** |
| VSTHRD110 là no-op, thiếu analyzer package | **Đã sửa — analyzer đã thêm, cũng chưa commit** |
| 3 ViewModel >1.000 dòng | **Tệ hơn**: `InstanceDetailViewModel` 2.810 dòng (bản cũ ghi 2.692 — đã lệch 118 dòng) |
| IL2026 suppression trong `MinecraftVersionService` | Chưa xử lý |
| Không có coverage threshold | Chưa xử lý |
| Không có E2E cho app thật | **Tệ hơn**: cổng Playwright hỏng 100% và vốn dĩ chỉ test prototype HTML |
| 15/19 contracts chưa triển khai | **Khá hơn**: còn 11/19 chưa có (bản cũ đếm sai, thực tế là 5 xong + 3 phần) |
| Không có formatting gate | Chưa xử lý |
| `InstanceDetailPage.xaml` 139KB | Vẫn 140KB, và code-behind còn lớn hơn XAML |

**Kết luận delta:** dự án **tiến về chất lượng code, đứng yên về quy trình, và lùi về tính toàn vẹn dữ liệu**. Hai việc sửa đúng nhất thì nằm ngoài git; còn dấu vết kiểm chứng của 7 đợt thì bị xóa khỏi đĩa.

---

## 5. Việc chặn phát hành (P0) — phải xong trước khi tag v1.0

| # | Việc | Vì sao chặn | Bằng chứng |
|---|---|---|---|
| 1 | Dọn 80 cảnh báo `async void`/`async lambda` trong WinUI, rồi bật `TreatWarningsAsErrors` cho `Vaz.WinUI` | `async void` nuốt exception và giết tiến trình; không dọn thì không bao giờ bật được cổng | Build 80 warning, toàn bộ VSTHRD100/101/105 |
| 2 | Sửa bộ xử lý lỗi toàn cục: ghi log đầy đủ **trước khi** `e.Handled = true` | Hiện tại crash bị nuốt, Master không có dữ liệu để báo lỗi hay tìm nguyên nhân | `App.xaml.cs:102` |
| 3 | Commit hoặc bỏ dứt điểm phần đang dở; **sửa `task.Wait()` trước khi commit** | Lỗi treo UI khi mở trang chi tiết; và 205 dòng đang mất nếu ổ hỏng | `LauncherDetectionService.cs:53-54`, `InstanceDetailViewModel.Launcher.cs:7` || 4 | Khôi phục 195 file evidence: `git restore docs/evidence` | Toàn bộ dấu vết kiểm chứng 7 đợt đang biến mất; README/CHANGELOG trỏ file không tồn tại | `git status` 195 mục `D` |
| 5 | Sửa số liệu trong README/STATE/CHANGELOG: 518 test, 80 warning, 5+3+11 contracts | Phát hành kèm tài liệu sai là công bố thông tin sai | README:8 vs đo thật |
| 6 | Xóa cổng Playwright (338 test, 19 spec, `playwright.config.ts`, `package.json` web deps) | Cổng chết, không test app thật, gây ảo giác đã có E2E | Fail 100%, `serve.mjs` trỏ `docs/design-preview/` |
| 7 | Cho CI chạy trên mọi nhánh push | 5 commit gần nhất chưa qua cổng nào | `ci.yml:3-7` |

**Mục 6 đã xóa ngày 2026-12-03** sau khi Master bấm go: `tests/web-e2e/` (19 spec), `playwright.config.ts`, `scripts/check-web.ps1`, `scripts/check-runtime.ps1`, `package-lock.json`; npm scripts web và devDependency `@playwright/test` đã gỡ. Khôi phục được từ git history nếu cần.

---

## 5b. Tiến độ thực hiện

| Mục | Trạng thái | Commit | Bằng chứng |
|---|---|---|---|
| P0 #1 — dọn 78 cảnh báo async + bật `TreatWarningsAsErrors` cho WinUI | **XONG** | `3535f47` | Build solution `--no-incremental`: **0 error, 78 → 0 warning**; test **518/518 pass**; 27 file, +323/−139 |
| P0 #2 — không nuốt crash khi ghi log thất bại | **XONG** | `b2ae700` | Build 0 error; log ghi **trước** `e.Handled`; có đường lui `%TEMP%\vazer-crash-fallback.log` |
| P0 #3 — sửa `task.Wait()`, commit phần launcher detection | **XONG** | `c0c6d1d` | Build 0 error, **80 → 78 warning** (`VSTHRD002` biến mất); test **518/518 pass**; 11 file, +248/−2 |
| P0 #4 — khôi phục 195 file evidence | **XONG** | (không cần commit) | `git restore docs/evidence` → **0 file xóa còn lại**, 110 thư mục evidence trở về, `dot19/quality-gate-p1-report.md` và ảnh README dùng đều tồn tại |
| **Thêm tool test UI** — bộ test giao diện tự động bằng FlaUI, chạy trên app WinUI thật | **XONG** | `543b3ec` + `6a7491c` | **4 test, 3 lần chạy liên tiếp 4/4 đạt**: walkthrough 6 màn hình + chuông/DND + wizard 3 bước (hủy ở bước cuối) + đổi theme; test nằm ngoài `Vaz.sln` |
| **Lỗi Settings** — banner đỏ "Không tải được cài đặt." mỗi lần mở app | **XONG** | `0ea984b` | Gốc rễ: `COMException 0x8001010E` (sai thread) khi áp theme; banner biến mất trên app thật; build 0 warning, test 518/518, UI smoke 1/1 |
| P0 #6 — xóa cổng Playwright | **XONG** | `(commit sau)` | 19 spec + config + 2 script + lock file đã xóa; `check.ps1 -Scope all` PASSED (build 0 warning, 518/518, agent 12/12, web skipped) |
| P0 #5 — sửa số liệu README/STATE/CHANGELOG/PROJECT_MAP | **XONG** | `e2d99fc` | 493/463 → **518**; STATE ghi Playwright là "chưa rõ" → **HỎNG, không phải cổng**; thêm mục `[Unreleased]` vào CHANGELOG; `check.ps1 -Scope static` PASSED |
| P0 #7 — cho CI chạy mọi nhánh | **XONG** | `456f45d` | `branches: [main, master]` → `branches-ignore: [demo/**, gh-readonly-queue/**]`; 5 commit gần nhất trên `feat/browse-popular-mods` từ nay được gác |

### Chi tiết P0 #1

78 cảnh báo thuộc 5 loại: `VSTHRD100` (async void), `VSTHRD101` (async lambda cho delegate void), `VSTHRD103` (`Cancel()` chặn), `VSTHRD105` (`ContinueWith` không chỉ định scheduler), `VSTHRD110` (không quan sát awaitable), cộng 3 `VSTHRD003` ở `WizardStep3Confirm`.

- Thêm `src/Vaz.WinUI/AsyncSafe.cs`: chạy `Func<Task>` từ handler `void`, bắt exception và ghi `crash.txt` với nhãn `[HANDLED]` thay vì để tiến trình chết.
- **58 handler `async void`** → `void Handler(...) => AsyncSafe.Fire(() => HandlerAsync(...));` + `async Task HandlerAsync(...)`. Thân hàm giữ nguyên.
- **11 async lambda** → bọc `AsyncSafe.Fire(...)`.
- **4 chỗ** `CancellationTokenSource.Cancel()` → `await ...CancelAsync()`.
- **2 chỗ** `ContinueWith` thiếu scheduler → `await` (WizardStep1Version) và `TaskScheduler.Default` (NotificationService).
- **1 chỗ** `Task.Run(...)` fire-and-forget → `_ = Task.Run(...)`.
- `WizardStep3Confirm`: `TaskCompletionSource` dùng `RunContinuationsAsynchronously`; `VSTHRD003` được suppress **kèm lý do** (TCS do chính control tạo, hoàn tất trên UI thread).
- `Vaz.WinUI.csproj`: thêm analyzer `Microsoft.VisualStudio.Threading.Analyzers`, bật `TreatWarningsAsErrors=true`.

**Nợ đã ghi nhận:** `ModBrowserView.xaml(.cs)` và `ModrinthStyleBrowserView.xaml(.cs)` có sẵn phần làm dở chưa commit (tách `Loaded`/`Unloaded`, khôi phục shimmer). Phần đó buộc phải vào cùng commit này vì cùng file chứa handler `async void`, và HEAD phải build được với `TreatWarningsAsErrors`. Đã ghi rõ trong commit message.

### Chi tiết P0 #3
- `ILauncherDetectionService`: bỏ hẳn `DetectLauncherType` (bản đồng bộ). Chỉ còn `DetectLauncherTypeAsync` → không thể tái phạm.
- `InstanceDetailViewModel.Launcher.cs`: `LauncherType` chuyển từ property tự tính sang field `[ObservableProperty]`, nạp một lần trong `LoadAsync` sau khi `Current` có giá trị.
- `InstanceDetailViewModel.cs`: bỏ `[NotifyPropertyChangedFor(nameof(LauncherType))]` trên `current`, thêm `await RefreshLauncherTypeAsync();`.
- `InstanceDetailPage.xaml`: giữ binding `{x:Bind ViewModel.LauncherType, Mode=OneWay}` — giờ bind vào field, không chạy code khi đọc.
- Commit gộp 11 file của **một** chủ đề (hiển thị loại launcher). Phần WIP còn lại (perf/DI/java/settings) **chưa** đụng tới.

**Cần Master test tay** (không tự ghi PASS): mở app → Instances → bấm một instance → trang chi tiết phải mở ngay, không đứng hình; header hiện tên loader đúng (Fabric/Forge/NeoForge/Vanilla).

### Chi tiết — lỗi Settings (banner đỏ mỗi lần mở app)

**Triệu chứng:** trang Settings hiện InfoBar đỏ *"Lỗi / Không tải được cài đặt."* ở mọi lần khởi động, dù app vẫn chạy.

**Đường gốc rễ (không phải `SettingsService.cs` đang sửa dở):** `Vazer.Core.Settings.SettingsService.LoadAsync` đọc `settings.json` trên **thread nền** rồi phát `SettingsChanged` ngay từ thread đó. Handler của `App` gọi `MainWindow.ApplySettings` → `AppThemeManager.SetTheme` → `Application.Current.Resources`. WinUI chỉ cho phép chạm ResourceDictionary trên UI thread, nên ném `COMException 0x8001010E` (`RPC_E_WRONG_THREAD`). `SettingsViewModel.LoadAsync` bắt exception đó và biến thành banner đỏ.

**Sửa:**
- `AppThemeManager.SetTheme` / `SetAccent` / `AttachShell`: nếu không ở UI thread thì dồn toàn bộ thao tác ResourceDictionary sang dispatcher. `SetTheme` gộp theme + accent vào **một** lượt để không bị đảo thứ tự.
- `App.LoadAndApplySettingsAsync`: đăng ký `SettingsChanged` **trước** lần nạp đầu nhưng bỏ qua chính lần đó → settings chỉ được áp đúng một lần thay vì hai lần; handler chuyển về UI thread.
- `SettingsViewModel`: lỗi nạp giờ ghi ra `Debug` thay vì file tạm trong `%TEMP%`.

**Bằng chứng:** chạy app thật + UIA — banner đỏ biến mất, trang Settings render đầy đủ (chỉ còn InfoBar xanh "Đã phát hiện 7 bản Java"); ảnh `docs/evidence/ui-smoke/20261202-093001/05-settings.png`.

**Bài học:** test UI xanh không bảo đảm app đúng — phải mở ảnh ra xem. Banner đỏ này tồn tại từ trước, chỉ lộ ra khi có tool chụp ảnh.

---

## 6. Việc tiếp theo, theo đúng thứ tự Master đã chốt

Master chốt: giao diện là mục tiêu số 1 của sản phẩm, **nhưng sửa lỗi treo trước rồi mới làm đẹp tiếp**. Thứ tự dưới đây phản ánh đúng điều đó.

**P1 — Giao diện (mục tiêu số 1, sau khi P0 xong)**

| # | Việc | Lý do |
|---|---|---|
| 8 | Tách `InstanceDetailPage.xaml.cs` (1.448 dòng) — code-behind chỉ còn bind, phần còn lại đưa vào ViewModel/service | Code-behind đang gọi `((App)Application.Current).Services.GetRequiredService<>()` (dòng 547) — service locator, không test được |
| 9 | Tách `InstanceDetailViewModel` (2.810 dòng) theo tab: mod / resource pack / shader / launch | Một file gánh 78 public member và 18 `RelayCommand` |
| 10 | Sửa rò rỉ bộ nhớ: `InstanceDetailViewModel.cs:258` subscribe `PropertyChanged` nhưng `Dispose()` (1795-1799) không gỡ | `MainViewModel` là singleton → giữ mọi ViewModel đã đóng. Mở/đóng instance nhiều lần sẽ phình bộ nhớ |
| 11 | Viết kịch bản test tay cho giao diện (vì 0 test tự động) | Không có test tự động nào nói được giao diện đúng/sai |

**P2 — Tính năng còn thiếu**

| # | Việc |
|---|---|
| 12 | World manager, logs viewer, screenshots gallery, server list, crash analyzer (5 contract đã đặc tả, chưa có code) |
| 13 | Modpack browser UI (`MrpackImporter` có, browser chưa có) |
| 14 | Dọn 11 contract chưa triển khai: hoặc làm, hoặc xóa khỏi `docs/contracts/` để hết nhiễu |

**P3 — Nợ kỹ thuật**

| # | Việc |
|---|---|
| 15 | Xử lý `LoaderInstallerRegistry` chết (`MinecraftServiceCollectionExtensions.cs:130` vs `InstanceCreationService.cs:31-33` — hai cơ chế registry song song) |
| 16 | Bỏ `GpuTierDetector.Current` static (19 chỗ dùng) → DI |
| 17 | 40+ `catch { }` rỗng, tập trung ở `UiAnimationHelper.cs` và `ResourcePacksShaders.cs` |
| 18 | Cân nhắc `net8.0-windows` cho Core: nếu muốn Core thật sự độc lập nền tảng thì phải hạ về `net8.0` |
| 19 | Xem lại `CmlLib.Core 4.0.6` (bản cũ) và `Microsoft.Extensions.* 10.0.12` trên `net8.0` |
| 20 | Xóa file mồ côi `src/Vaz.Core/Services/CmlGameLauncher.cs` (untracked, không có trong `.sln`, reference namespace không tồn tại) |

---

## 7. Điều tốt — đã kiểm chứng, không tô hồng

- **Lõi được test thật.** 518 test, 0 skip, 527 lệnh `Assert.Equal`/`Should.Be`, 69 `Assert.Throws`, **0 `Assert.NotNull`** — tức là test kiểm hành vi chứ không phải kiểm cho có. Hệ thống file dùng thư mục tạm có GUID, mạng dùng fake handler → không flaky vì lý do môi trường.
- **DI sạch.** `AddMinecraftLauncher` đăng ký đầy đủ, dùng `IHttpClientFactory` + `SocketsHttpHandler` pooling (`MinecraftServiceCollectionExtensions.cs:72-102`).
- **Bảo mật token đúng chuẩn.** DPAPI `CurrentUser`, plaintext bị null hóa trước khi serialize (`AccountStore.cs:194-232`).
- **Tách tầng thật.** `Vazer.Core` không reference WinUI; `GpuTierDetector` (đọc registry) nằm đúng ở WinUI.
- **Vòng đời tài nguyên có chỗ làm đúng.** `ResourcePacksShaders.cs:976-990` gỡ `FileSystemWatcher` và debounce timer đúng cách.
- **Kỷ luật tài liệu hiếm thấy.** CHANGELOG theo Keep a Changelog, có contract trước khi code, có evidence report cho từng đợt. Đây là điểm mạnh thật, không phải hình thức.

---

## 8. Chưa kiểm chứng được — nói thẳng

1. **Chất lượng giao diện bằng mắt.** Không mở app, không xem ảnh chụp. Mọi kết luận về UI ở trên là về **cấu trúc code**, không phải về việc giao diện có đẹp hay dùng được không.
2. **Hành vi treo UI.** Suy ra từ đường code (`property getter` → `task.Wait()`), chưa tái hiện bằng cách chạy app. Mức độ nghiêm trọng thật cần Master test tay.
3. **Số đo hiệu năng.** Không đo thời gian khởi động, không đo bộ nhớ. Điểm 6.5 dựa trên việc đọc các commit tối ưu, không dựa trên phép đo.
4. **Ai/cái gì xóa 195 file evidence.** Chỉ biết là xóa chưa stage và khôi phục được từ HEAD.
5. **Build trên máy sạch.** Build chạy trên máy này với SDK 8.0.419; chưa thử trên máy chưa có Windows App SDK.

---

## 9. Kịch bản test tay cho Master (P0)

Không tự ghi PASS. Master tích từng dòng.

| # | Bấm gì | Mong đợi |
|---|---|---|
| 1 | Mở app, vào Instances, bấm vào một instance có sẵn | Trang chi tiết mở trong dưới 1 giây, **không đứng hình** |
| 2 | Ở trang chi tiết, chuyển qua lại 5 tab (Mods / Resource Packs / Shaders / …) 10 lần | Không có tab nào trắng/trống, không treo |
| 3 | Đóng instance, mở lại 20 lần liên tiếp | Bộ nhớ không tăng liên tục (mở Task Manager xem cột Memory) |
| 4 | Vào Settings, đổi theme sáng/tối 5 lần | Không nháy trắng, không mất chữ |
| 5 | Tắt mạng rồi mở tab Mods | Hiện thông báo lỗi rõ ràng, không treo, không trắng trang |
| 6 | Cài một mod từ Modrinth | Có thanh tiến trình, kết thúc có thông báo, mod xuất hiện trong danh sách |
| 7 | Đóng app bằng nút X khi đang tải mod | App thoát sạch, không còn tiến trình trong Task Manager |

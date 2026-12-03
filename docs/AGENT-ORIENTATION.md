# AGENT-ORIENTATION.md — đọc 5 phút, làm việc được ngay

> Tài liệu này cho agent **mới vào dự án** một bức tranh đầy đủ trong một lần đọc:
> bản đồ hình cây, kiến trúc, luồng dữ liệu chính, hợp đồng làm việc với Master,
> và các cạm bẫy không có trong code. Chi tiết sâu nằm ở các tài liệu được trỏ tới —
> đọc khi nhánh công việc của bạn chạm tới, không đọc từ đầu.

---

## 1. Bản đồ cây — mỗi thư mục LÀM GÌ (không chỉ tên gọi)

```
Vaz.sln
├── src/
│   ├── Vazer.Core/                # DOMAIN THUẦN — không biết UI tồn tại
│   │   ├── Abstractions/          #   Interface public cho DI (IInstanceManager...)
│   │   ├── Settings/              #   GlobalSettings + SettingsService (settings.json)
│   │   ├── Instances/             #   InstanceManager: tạo/list/sửa/xóa instance
│   │   │   └── LauncherDetection/ #   Nhận diện Fabric/Forge/NeoForge/Vanilla
│   │   ├── Loaders/               #   Installer từng loader (Fabric, Forge, NeoForge, OptiFine)
│   │   ├── Versions/              #   Metadata Mojang, so sánh version, version đã cài
│   │   ├── Java/                  #   JavaResolver (map MC→Java 8/17/21), AdoptiumClient
│   │   ├── Launch/                #   CmlGameLauncher — khởi động tiến trình game
│   │   ├── Mods/ + Modrinth/      #   Tìm/cài mod + giải quyết dependency
│   │   ├── Modpacks/              #   Import .mrpack
│   │   ├── Auth/ + Store/         #   MSAL (Microsoft) + offline account
│   │   └── Extensions/            #   AddMinecraftLauncher(...) — điểm đăng ký DI
│   └── Vaz.WinUI/                 # GUI — MVVM, THAM CHIẾU 1 CHIỀU vào Core
│       ├── Views/                 #   XAML + code-behind mỏng (handler → ViewModel)
│       ├── ViewModels/            #   CommunityToolkit.Mvvm [ObservableProperty] [RelayCommand]
│       ├── Services/              #   LauncherDetectionService, NotificationService
│       ├── Helpers/               #   AppThemeManager (theme runtime), UiAnimationHelper
│       ├── Controls/              #   WizardStep1-3, NotificationToast...
│       └── Resources/             #   MinecraftTheme.xaml — token màu MkVibe
├── tests/
│   ├── Vazer.Core.Tests/          # 518 test logic — Ở TRONG Vaz.sln
│   └── Vaz.UiTests/               # 4 test FlaUI — NGOÀI sln, cần desktop session
├── docs/
│   ├── design-preview/            # Web prototype = EXECUTABLE SPEC cho feature UI
│   ├── contracts/ + plans/        # Spec feature chưa/đang triển khai
│   ├── evidence/<đợt>/            # Bằng chứng từng đợt (ảnh, báo cáo, test tay)
│   └── audit-2026-12-02/          # Đánh giá toàn diện mới nhất
├── scripts/                       # 108 script .ps1/.mjs (check, evidence, UIA dump)
└── website/                       # Skin viewer (static, tách khỏi app)
```

**Quy tắc vàng về phụ thuộc:** `Vaz.WinUI → Vazer.Core`, một chiều. Không có vòng ngược.
Nếu cần Core "biết" UI → sai kiến trúc, dùng event/callback (`SettingsChanged`) thay thế.

---

## 2. Kiến trúc & các điểm ghép nối

```
┌─────────────────── Vaz.WinUI (MVVM) ────────────────────┐
│  App.xaml.cs     ── DI compose + theme + crash log     │
│  MainWindow      ── NavigationView, chuông, DND         │
│  View ←→ ViewModel (binding TwoWay/OneWay)              │
│        ViewModel gọi Core qua interface (DI inject)     │
└───────────────────────┬─────────────────────────────────┘
                        │ interface chỉ (IInstanceManager, ISettingsService...)
┌───────────────────────▼─────────────────────────────────┐
│  Vazer.Core                                             │
│   SettingsService  ←→  %APPDATA%/Vazer/Minecraft/       │
│   InstanceManager  ←→   settings.json, instances/,      │
│   Modrinth/Java/...     accounts/, notifications.json   │
│                    ←→  HTTP: Mojang/Modrinth/Adoptium   │
└─────────────────────────────────────────────────────────┘

Điểm đăng ký DI duy nhất: Core/Extensions/MinecraftServiceCollectionExtensions.cs
App lấy service: App.Services.GetRequiredService<T>()
```

---

## 3. Ba luồng cần thuộc (đọc code theo luồng này là hiểu nhanh nhất)

**Luồng A — mở app và áp cài đặt** (vừa sửa lỗi thread, cẩn thận khi đụng):
```
App.OnLaunched → window.Activate() NGAY (không chờ settings)
  → LoadAndApplySettingsAsync (background đọc settings.json)
  → SettingsChanged event → marshal về UI thread → AppThemeManager.SetTheme
⚠ ResourceDictionary chỉ được chạm trên UI thread — sai thread = COMException 0x8001010E
```

**Luồng B — tạo instance (wizard 3 bước):**
```
InstancesPage "Tạo Instance mới" → CreateInstanceDialog
  Bước 1: chọn version (CardButton, cần manifest Mojang — có cache)
  Bước 2: chọn loader (Vanilla = không cần mạng) + tên → CreateButton.IsEnabled = mcOk && loaderOk && nameOk
  Bước 3: xác nhận → tạo qua InstanceManager → instance.json + thư mục
```

**Luồng C — cài mod từ Modrinth:**
```
ModBrowser search → ModrinthClient → chọn version/file → giải quyết dependency (đệ quy)
→ tải vào instances/<tên>/mods → manifest persistence (modrinth.json) → toast thông báo
```

---

## 4. Hợp đồng làm việc với Master (không có trong code — bắt buộc nhớ)

1. **Công việc chia theo "đợt" đánh số** (vd `18.3a.2`). Mỗi **mục một commit**, không gộp,
   không đánh số lại. Commit message ghi rõ because + evidence.
2. **Bằng chứng lưu `docs/evidence/<đợt>/`** — ảnh, báo cáo, log. Không có bằng chứng
   thì chưa xong. Nói "xong" mà không có bằng chứng = lỗi số 1 của agent.
3. **Không bao giờ tự ghi PASS cho test tay.** Chỉ Master được kết luận. Agent ghi rõ
   "cần Master test tay: <các bước>".
4. **Kịch bản test tay** viết cho Master tự tích — ngắn, từng bước, bấm được.
5. **Báo cáo ngắn, đi thẳng trọng tâm**, nhưng không bỏ rủi ro: điều chưa chắc, việc chưa làm
   phải nói. Mở rộng phạm vi = lỗi.
6. Số liệu (số test, số warning) **đo lại trước khi ghi vào tài liệu** — số cũ hay sai.
   `MIN_TESTS=460` trong CI là **sàn chống xóa test**, không phải số chính xác.
7. **Master giao việc bằng câu rất ngắn, viết tắt, thiếu chủ ngữ** ("tiwp", "lam p02 roi p01",
   "1" để chọn phương án). Đọc mơ hồ thì **hỏi lại đúng một lần** với các phương án rõ ràng —
   đừng đoán rồi làm sai hướng. Đề nghị kèm lý do, chọn sẵn phương án khuyên dùng.
8. **Nhật ký học việc nằm ở `.workbuddy-ai/memory/`** (workspace): mỗi ngày một file,
   ghi nguyên nhân gốc các lỗi đã sửa và bài học rút ra. Khi gặp lỗi lạ, tìm xem đã có ai
   gặp chưa trước khi mò từ đầu. Đó là tài sản chung, đừng ghi nội dung nhất thời vào đó.

---

## 5. Trạng thái repo NGAY LÚC BẠN VÀO (kiểm tra lại bằng `git status`)

- Nhánh làm việc: `feat/browse-popular-mods` — 9 commit mới nhất đã qua đầy đủ gate
  (build 0 warning, 518/518 test, UI smoke 4/4).
- **~10 file `src/` đang sửa dở CHƯA COMMIT** — chủ đề: hiệu năng (IHttpClientFactory
  pooling, DI `MinecraftLauncher` vào `InstanceManager`, song song hóa, Java/Adoptium).
  **Không trộn chúng vào commit của bạn.** Commit riêng theo chủ đề khi được giao.
- ~139 file untracked (script debug, build log) — bỏ qua, đừng dọn nếu không được giao.
- P0 còn mở duy nhất: **#6 xóa `tests/web-e2e/`** (338 test Playwright chết, chỉ test
  trang HTML mẫu, cần Master go vì không hoàn tác được). Chưa xóa thì đừng sửa nó.

Tài liệu trạng thái chi tiết: [`STATE.md`](STATE.md) — cập nhật 2026-12-02, số liệu đo trực tiếp.
Đánh giá điểm mạnh/yếu: [`evidence/audit-2026-12-02/report.md`](evidence/audit-2026-12-02/report.md).

---

## 6. Cạm bẫy đã trả giá (đừng học lại bằng cách đau)

| # | Cạm bẫy | Hậu quả nếu vi phạm |
|---|---|---|
| 1 | `Application.Current.Resources` chỉ chạm được trên **UI thread** | `COMException 0x8001010E` → banner lỗi; event từ thread nền phải marshal qua `Dispatcher` (xem `AppThemeManager`) |
| 2 | Flyout/popup WinUI mở → **cây UIA của cửa sổ bị cắt**; đổi theme cắt **vĩnh viễn** | Test UIA đọc nhầm; vượt bằng giữ sẵn element + chu kỳ mở/đóng flyout (chi tiết `tests/Vaz.UiTests/README.md`) |
| 3 | `Vaz.WinUI` bật `TreatWarningsAsErrors` + analyzer VSTHRD | Cảnh báo mới = **lỗi build**. `async void` bị cấm — dùng `AsyncSafe.Fire` |
| 4 | App **lưu trang cuối** — có thể mở ngay trang Settings | Lần điều hướng đầu chậm (đang quét Java); test UI chờ tới 35s |
| 5 | `Grid` thường không có automation peer | UIA không thấy — tìm nút con có peer (`CardButton`) thay vì container |
| 6 | `LegacyIAccessible.DoDefaultAction` ném lỗi tức thì trên một số nút | Helper `Open()` bắt lỗi từng bước: Invoke → Legacy → chuột |
| 7 | `MIN_TESTS` là sàn; `tests/web-e2e` ĐỎ và không phải gate | Đừng "sửa" CI cho khớp số; đừng cố làm web-e2e xanh |
| 8 | Web prototype = **executable spec** — feature UI chốt behavior trên web TRƯỚC khi port WinUI | Port trước spec = làm hai lần. Xem `agent-workflow.md` |
| 9 | Ảnh chụp UIA phải `BringToFront()` trước | Không làm → chụp nhầm app khác đang che — đã từng xảy ra |

Cẩm nang UIA đầy đủ: [`../tests/Vaz.UiTests/README.md`](../tests/Vaz.UiTests/README.md) §"Hiểu biết về WinUI UIA".

---

## 7. Lệnh chuẩn (bản lề mọi đợt)

```powershell
dotnet build Vaz.sln -c Debug          # phải 0 error, 0 warning
dotnet test Vaz.sln                    # 518/518 logic test
dotnet test tests/Vaz.UiTests/Vaz.UiTests.csproj   # UI smoke 4/4 (cần desktop)
.\scripts\check.ps1 -Scope static      # gate tổng: build + test + agent config 12/12
```

Đổi UI nhìn thấy được → chạy kèm UI smoke. Đổi luồng game/loader → Master test tay game thật.

Bắt đầu một đợt mới: chép [`CHECKLIST-TEMPLATE.md`](CHECKLIST-TEMPLATE.md) thành
`docs/evidence/<đợt>/checklist.md` rồi điền — phiếu này giữ đúng số mục, phạm vi, tiêu chí xong
và bước test tay. Quy trình đầy đủ nằm trong skill `.workbuddy-ai/skills/vaz-workflow/`
(tự nạp khi làm việc trong workspace này).

---

## 8. Muốn sâu hơn? Đọc theo nhánh công việc

| Bạn sắp làm gì | Đọc |
|---|---|
| Thêm/sửa feature UI | `agent-workflow.md` (dual-target WEB_SPEC→PARITY) + `contracts/` |
| Đụng instance/loader/Java | `PROJECT_MAP.md` §3, §13, §14 |
| Đụng theme/accent | `PROJECT_MAP.md` §14 + `AppThemeManager.cs` (comment giải thích cơ chế) |
| Viết test | `PROJECT_MAP.md` §6 (quy ước đặt test) |
| Hiểu nợ kỹ thuật / điểm yếu | `evidence/audit-2026-12-02/report.md` |
| Số liệu quy mô, phụ thuộc NuGet | `PROJECT_MAP.md` §7, §12 |

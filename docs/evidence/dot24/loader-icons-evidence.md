# 24.3 — Icon loader — bằng chứng

> Agent nộp bằng chứng. **Master kết luận, agent không tự ghi PASS.**
>
> Phạm vi 24.3 **chỉ icon loader**. Không đổi bố cục wizard, không sửa chuỗi `1.21.x`
> (đã tách sang 24.6).

## 1. File thay đổi

| File | Việc |
|---|---|
| `src/Vaz.WinUI/Assets/loaders/fabric-logo.png` | Giữ nguyên bản gốc official (52×56, MIT) |
| `src/Vaz.WinUI/Assets/loaders/quilt-logo.png` | Thay bằng bản `quilt_logo_transparent` 512×512 (CC0) để hợp nền gradient |
| `src/Vaz.WinUI/Assets/loaders/neoforge-logo.svg` | **Mới** — icon dự án NeoForged (cáo) 86×93 từ repo NeoForge (LGPL-2.1) |
| `src/Vaz.WinUI/Assets/loaders/neoforge-logo.png` | **Xoá** — ảnh đe xanh 420×420 không rõ nguồn |
| `src/Vaz.WinUI/Assets/loaders/forge-logo.png` | Giữ bản gốc official 589×94; **chưa dùng** vì ô nhỏ |
| `src/Vaz.WinUI/Views/Controls/WizardStep2Loader.xaml` | Gắn icon vào 5 ô loader; Forge dùng chữ `FORGE` |
| `src/Vaz.WinUI/Views/Controls/WizardStep2Loader.xaml.cs` | Nạp `SvgImageSource` cho NeoForge sau `InitializeComponent` |
| `src/Vaz.WinUI/Views/Controls/WizardStep3Confirm.xaml` | Thêm `LoaderLogoText` cho Forge |
| `src/Vaz.WinUI/Views/Controls/WizardStep3Confirm.xaml.cs` | Chọn Image hay Text theo loader |

Nguồn + license từng file: [`docs/THIRD_PARTY_ASSETS.md`](../../THIRD_PARTY_ASSETS.md).

## 2. Vì sao Forge dùng chữ, không dùng wordmark

Wordmark Forge là 589×94 (tỉ lệ ~6.3:1). Ô logo hiện tại là **64×64** ở cả wizard bước 2
và bước 3; thu wordmark vào 64px thì chữ chỉ còn ~10px cao, không đọc được. Theo Master:
ô nhỏ dùng chữ; wordmark để dành cho layout rộng (24.4). Trong ô Forge hiển thị
`FORGE` (12px, SemiBold, chữ trắng trên nền gradient tối).

## 3. NeoForge

Không tìm thấy icon **đe vuông** chính thức có license rõ. File `.idea/icon.svg` trong repo
NeoForge là icon dự án chính thức (mặt cáo), license LGPL-2.1 — dùng thay ảnh đe xanh cũ
không rõ nguồn. Nếu Master muốn giữ hình đe, cần một nguồn chính thức khác.

## 4. SvgImageSource

`SvgImageSource` có trong Windows App SDK 1.5 nhưng **không khai báo được trực tiếp trong
XAML** — XamlCompiler abort với `MSB3073` và không in lỗi. Đã nạp bằng code-behind:

```csharp
NeoForgeLogoImage.Source = new SvgImageSource(
    new Uri("ms-appx:///Assets/loaders/neoforge-logo.svg"));
```

## 5. Kiểm tra

```
dotnet build Vaz.sln -c Debug  → Build succeeded. 0 Warning(s) 0 Error(s)
dotnet test tests/Vaz.UiTests  → Passed! Failed: 0, Passed: 5, Skipped: 0, Total: 5
```

Runtime evidence (UI smoke 2026-12-04 19:34):

| Ảnh | Nội dung |
|---|---|
| `docs/evidence/ui-smoke/20261204-193414/04-wizard-step2.png` | Đủ 5 ô: Vanilla (grass), Fabric, Quilt, NeoForge (cáo), Forge (chữ FORGE) |
| `docs/evidence/ui-smoke/20261204-193414/05-wizard-step3.png` | Bước 3 với Vanilla (ảnh grass hiển thị đúng) |

UI smoke chọn Vanilla ở bước 2, nên **chưa có ảnh runtime cho Forge ở bước 3** — đường
code `LoaderLogoText` đã build pass nhưng Master cần test tay: chọn Forge → bước 3 phải
hiện chữ `FORGE`, không hiện ảnh.

## 6. Việc chưa làm

- Chưa dùng wordmark Forge (chờ layout rộng 24.4).
- Chưa xử lý nguồn/license của `vanilla-logo.png` (có từ trước, ngoài phạm vi 24.3).
- Chưa sửa chuỗi `1.21.x` — đã tách sang 24.6.

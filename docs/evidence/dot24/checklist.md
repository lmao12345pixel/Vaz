# Checklist đợt 24 — đại tu "Tạo instance" + "Chi tiết instance"

> Master chốt sau 3 vòng grilling (D1–D7, E1–E7, F1–F6). Giữ NGUYÊN 14 mục nghiệm thu.
> Agent chỉ nộp ảnh chụp + bằng chứng; **không tự ghi PASS**.

## Phạm vi

Chỉ 2 màn: **Tạo instance** (gồm chế độ Đổi phiên bản) và **Chi tiết instance**.
Font đổi ở token chung (toàn app) vì là token dùng chung.

## Nghiệm thu (Master test tay)

| # | Mục | Trạng thái |
|---|---|---|
| 1 | Kéo cửa sổ hẹp → chuyển 1 cột, vẫn thấy nút Tạo | ☐ |
| 2 | Có instance "ABC", gõ "abc " → báo đỏ, có link, nút Tạo tắt | ☐ |
| 3 | Tạo xong vào chi tiết, thấy "Đang cài…", Chơi tắt rồi tự bật; trang chi tiết ẩn nút CHƠI ở thanh dưới, nút Chơi trong hero là nút duy nhất | ☐ |
| 4 | Tắt mạng rồi mở màn tạo → báo không lấy được danh sách version + "Thử lại", không tạo instance | ☐ |
| 5 | Bật công tắc Release, tìm snapshot → thấy "N bản bị ẩn" | ☐ |
| 6 | Mods trên 50 mục vẫn nhảy tới được Resource Packs và Shaders | ☐ |
| 7 | Menu "⋯": Xóa cuối, màu đỏ, hỏi xác nhận | ☐ |
| 8 | Rê chuột hoặc Tab vào thẻ version → hiện ngày | ☐ |
| 9 | Đang cài thì đóng app (và kill Task Manager) → mở lại "Chưa hoàn tất" + "Cài tiếp", Chơi tắt; Cài tiếp không tải lại file đã đủ | ☐ |
| 10 | Gạt Release rồi đóng mở app → giữ nguyên; xóa settings.json → mặc định bật | ☐ |
| 11 | Ngắt mạng ở trang chi tiết → banner + "Thử lại"; bật mạng, Thử lại → xong | ☐ |
| 12 | Mọi màn một font; chữ có dấu tiếng Việt đủ, không bị cắt | ☑ Master kết luận: Đạt |
| 13 | Đổi phiên bản: không ô tên, nút "Đổi phiên bản", version hiện tại nhãn "Đang dùng"; **mặc định giữ nguyên mods và world; chỉ xoá mods khi chọn Xoá** + hộp xác nhận ghi rõ số mods sẽ bị xoá; dialog cũ không còn | ☐ |
| 14 | Gập Mods rồi vào lại hoặc đóng mở app → mọi khối mở | ☐ |

## Trạng thái các mục đã thi

| Mục | Trạng thái | Bằng chứng |
|---|---|---|
| 24.1 — Font toàn app | Master đã duyệt 24.1b | `docs/evidence/dot24/font-evidence.md` |
| 24.2 — Thang chữ + hệ card | **Nền đã duyệt — chỉ là nền, chưa phải UI cuối.** Hover card: Master test tay | `docs/evidence/dot24/type-card-evidence.md` |
| 24.3 — Icon loader | Đã thi, chờ Master test tay (Forge ở bước 3) | `docs/evidence/dot24/loader-icons-evidence.md` |
| 24.4 — Màn tạo instance (1 màn, 2 cột) + Đổi phiên bản | Chưa thi | —— |

## Pull request đang mở

- PR #1 `feat(mods): browse popular mods on empty query and protect stale requests` — OPEN, **không merge**.
- PR chỉ dùng cho CI; **không merge**.

### Commit của đợt 24.1

| Commit | Nội dung |
|---|---|
| `4d2816b` | 24.1 — thay font pixel bằng Segoe UI Variable, đổi tên token, xoá file font cũ |
| `b14a621` | 24.1b — gói bằng chứng: bản vẽ, ảnh màn hình, dòng token + grep |
| `0bf3655` | 24.1c — đánh dấu mục 12 checklist chờ Master kết luận |
| `fb9b1a4` | 24.1b vòng 2 — sửa 7 điểm Master nêu: 3 tầng bằng chứng dấu, ảnh wizard có lưới, so ảnh cũ cho lỗi cắt nút, token có fallback, grep thật, hoàn lại dot21 |
| `d3428d5` | 24.1b vòng 3 — sửa 2 chi tiết trong font-evidence (đường dẫn đầy đủ, 3 dòng dot21) |
| `89e3fbe` | 24.1b vòng 3 — ghi 2 hash mới vào checklist |

### Commit của đợt 24.2

| Commit | Nội dung |
|---|---|
| `f13f2ca` | 24.2 — sửa lỗi ảnh bị cắt đáy: cửa sổ nằm lọt ngoài màn hình (đo được clientOrigin 164,186 trên màn 1366x768) |
| `bf72802` | 24.2 — thang chữ 5 bậc + hệ card phẳng (bo 8, viền 1px, bóng nhẹ khi rê chuột) |
| `9835444` | 24.2 — gói bằng chứng + nâng bậc chữ nhỏ nhất lên 12px |
| `22c6938` | 24.2 — xoá dải probe font (XAML + code-behind + `FontProbeTests.cs`) |

### Commit của đợt 24.3

| Commit | Nội dung |
|---|---|
| `3aa04d0` | 24.3 — icon loader chính thức (Fabric, Quilt, NeoForge; Forge dùng chữ) |
| `dbef3d4` | 24.3b — Fabric ô lớn dùng chữ (message commit ghi "24.4: Fabric…" nhưng thuộc 24.3) |

## Quyết định còn áp dụng khi làm tiếp

- **Công tắc "Chỉ bản Release" mặc định BẬT ở CẢ HAI màn** (Tạo instance và Đổi phiên bản) — không có ngoại lệ.
- Font: token `MkVibeUiFont` = `Segoe UI Variable Text, Segoe UI`.
- Thang chữ: bậc nhỏ nhất **không dưới 12px** (Label và Caption cùng 12, khác weight).
- **24.4 known limitation:** cài lỗi sau khi ghi instance sẽ để lại instance không chơi được cho đến 24.5.
- **Nghiệm thu 24.4: `FontSize="(9|10|11)"` = 0 ở các file của 2 màn; toàn app không tăng quá 75.** Hiện có 75 occurrences pre-existing; phải không tăng và xử lý trong 2 màn.
- **accent: Master test tay, UI smoke 5/5 có phần bỏ qua** (accent-skipped.txt; accentSwitched không bị assert). 
- **UI smoke chập chờn: lần 1 hỏng, chạy lại qua, 2 lần liên tiếp, 2 test khác nhau** (wizard manifest và `Zzz_Theme_And_Accent_Change`). Không điều tra trong đợt 24.
- Hàng nút màn chi tiết bị cắt ("Insta…") là lỗi có sẵn từ trước đổi font, không phải do font — sửa khi làm lại trang chi tiết.
- **Lưới thẻ phiên bản trong wizard bị cắt hàng thứ hai là lỗi CÓ SẴN** (đã thấy ở ảnh 15:59, trước 24.2). Nguyên nhân: `CreateInstanceDialog` khai `MaxHeight=720` trong khi client cửa sổ chỉ cao 692px. Sửa ở bước làm lại màn tạo instance (24.4).

## Bằng chứng grep `1.21` (trước khi tách 24.3)

Lệnh và output thật, chạy 2026-12-04 trên `src/` (bỏ `obj/`, `bin/`):

```
$ rg -n --no-heading "1\.21" src -g "*.xaml" -g "*.cs"
src\Vazer.Core\Abstractions\InstanceInfo.cs:24:    /// <summary>Tên version CmlLib dùng để launch (VD: "fabric-loader-0.19.5-1.21.1").</summary>
src\Vazer.Core\Abstractions\IJavaResolver.cs:97:    /// <param name="minecraftVersion">Version Minecraft (ví dụ: "1.21.1").</param>
src\Vazer.Core\Graphics\ShaderLoaderResolver.cs:28:    /// Đối với Minecraft 1.21 / 1.21.1: PackFormat chuẩn là 34.
src\Vazer.Core\Graphics\ShaderLoaderResolver.cs:34:        if (mcVersion.StartsWith("1.21"))
src\Vazer.Core\Graphics\ShaderLoaderResolver.cs:57:        if (mcVersion.StartsWith("1.21")) return 34;
src\Vazer.Core\Graphics\ShaderLoaderResolver.cs:68:        // Default target cho Minecraft 1.21.1 Fabric
src\Vazer.Core\Graphics\ShaderLoaderResolver.cs:69:        if (mcVersion.StartsWith("1.21"))
src\Vazer.Core\Graphics\ShaderLoaderResolver.cs:72:                "1.7.5+1.21",
src\Vazer.Core\Graphics\ShaderLoaderResolver.cs:73:                "https://cdn.modrinth.com/data/YL57xq9U/versions/8U1iPcvT/iris-1.7.5%2B1.21.jar",
src\Vazer.Core\Graphics\ShaderLoaderResolver.cs:74:                "iris-1.7.5+1.21.jar"
src\Vazer.Core\Abstractions\IInstanceManager.cs:22:    /// Minecraft version (ví dụ: "1.21.1").
src\Vazer.Core\Abstractions\IInstanceManager.cs:37:    /// Tên version CmlLib đã cài cho instance (ví dụ: "1.21.1" cho vanilla,
src\Vazer.Core\Abstractions\IInstanceManager.cs:38:    /// "fabric-loader-0.19.5-1.21.1" cho Fabric; null cho instance cũ → launcher
src\Vazer.Core\Abstractions\IGameLauncher.cs:72:    /// Tên version CmlLib đã cài cho instance (ví dụ "fabric-loader-0.19.5-1.21.1").
src\Vaz.WinUI\Models\ModCatalogData.cs:102:            Versions = new[] { "1.21.1", "1.20.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:119:            Versions = new[] { "1.21.1", "1.20.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:136:            Versions = new[] { "1.21.1", "1.20.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:153:            Versions = new[] { "1.21.1", "1.20.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:170:            Versions = new[] { "1.21.1", "1.20.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:187:            Versions = new[] { "1.21.1", "1.20.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:204:            Versions = new[] { "1.21.1", "1.20.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:221:            Versions = new[] { "1.21.1", "1.20.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:238:            Versions = new[] { "1.21.1", "1.20.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:255:            Versions = new[] { "1.21.1", "1.20.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:272:            Versions = new[] { "1.21.1", "1.20.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:289:            Versions = new[] { "1.21.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:306:            Versions = new[] { "1.21.1", "1.20.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:323:            Versions = new[] { "1.21.1", "1.20.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:340:            Versions = new[] { "1.21.1", "1.20.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:357:            Versions = new[] { "1.21.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:374:            Versions = new[] { "1.21.1", "1.20.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:391:            Versions = new[] { "1.21.1", "1.20.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:408:            Versions = new[] { "1.21.1", "1.20.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:425:            Versions = new[] { "1.21.1", "1.20.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:442:            Versions = new[] { "1.21.1", "1.20.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:459:            Versions = new[] { "1.21.1", "1.20.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:476:            Versions = new[] { "1.21.1", "1.20.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:493:            Versions = new[] { "1.21.1", "1.20.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:510:            Versions = new[] { "1.21.1", "1.20.1" },
src\Vaz.WinUI\Models\ModCatalogData.cs:527:            Versions = new[] { "1.21.1", "1.20.1" },
src\Vazer.Core\Versions\MinecraftVersionService.cs:274:        // Loader version scheme: 1.21.1 -> prefix "21.1.". MC không hỗ trợ → không gọi HTTP.
src\Vaz.WinUI\Models\WizardState.cs:28:    /// <summary>MC version user đã chọn (vd "1.21.1"); null khi chưa chọn.</summary>
src\Vazer.Core\Versions\MinecraftVersionInfo.cs:10:    /// <summary>Version ID (VD: "1.21.1", "24w36a").</summary>
src\Vaz.WinUI\Models\ResourcePackShaderData.cs:17:    public int PackFormat { get; set; } = 34; // 1.21.x format
src\Vazer.Core\Versions\LoaderVersionInfo.cs:18:    /// <summary>Phiên bản Minecraft tương thích (VD: "1.21.1").</summary>
src\Vazer.Core\Loaders\NeoForgeInstaller.cs:66:    /// NeoForge scheme mirrors MC: 1.20.1 -> "20.1.", 1.21.1 -> "21.1.".
src\Vazer.Core\Mods\JarMetadataReader.cs:22:    /// <summary>Yêu cầu phiên bản Minecraft (ví dụ ">=1.21 <1.22", "~1.20.1", "1.20.1"). Rỗng khi không chỉ định.</summary>
src\Vazer.Core\Mods\JarMetadataReader.cs:395:    /// Hỗ trợ các biểu thức phổ biến: exact ("1.20.1"), range (">=1.21 <1.22", "<=1.20.4"), tilde ("~1.21"), wildcard ("*").
src\Vazer.Core\Versions\InstalledVersionInfo.cs:11:    /// <summary>ID của phiên bản (tên thư mục con trong versions/, VD: "1.20.1", "fabric-loader-0.19.5-1.21.1").</summary>
src\Vazer.Core\Loaders\INeoForgeInstaller.cs:16:    /// (scheme: "{mcMinor}.{mcPatch}.{build}", e.g. "21.1.169" for MC 1.21.1).
src\Vazer.Core\Loaders\INeoForgeInstaller.cs:18:    /// <param name="minecraftVersion">Minecraft version (e.g. "1.21.1").</param>
src\Vazer.Core\Loaders\ILoaderInstaller.cs:22:    /// <param name="mcVersion">Minecraft version (VD: "1.21.1").</param>
src\Vazer.Core\Launch\LaunchVersionResolver.cs:10:/// - vanilla: "1.21.1"
src\Vaz.WinUI\Views\InstanceDetailPage.xaml:1217:                                                <TextBlock Text="Tương thích hoàn toàn với Minecraft 1.21.x" FontSize="12" VerticalAlignment="Center" />
src\Vaz.WinUI\ViewModels\ModBrowserViewModel.cs:313:        { "Auto", "All", "1.21.1", "1.21", "1.20.1", "1.20", "1.19.4", "1.19.2", "1.18.2", "1.16.5" };
src\Vaz.WinUI\Views\OptifineInstallDialog.xaml:53:                        PlaceholderText="https://optifine.net/adloadx?f=OptiFine_1.21.1_HD_U_J1.jar"
src\Vaz.WinUI\Views\Controls\WizardStep3Confirm.xaml:60:                           Text="Minecraft 1.21.1"
src\Vaz.WinUI\Views\Controls\WizardStep3Confirm.xaml:79:                             Text="Fabric 1.21.1 #1"
src\Vaz.WinUI\Views\Controls\WizardVersionCover.xaml.cs:24:    /// <summary>Tên version (vd "1.21.1") — quyết định URL + text fallback.</summary>
src\Vaz.WinUI\Views\Controls\WizardVersionCover.xaml:10:                Text="1.21.1"
src\Vaz.WinUI\Views\Controls\WizardStep1Version.xaml:58:                    PlaceholderText="Tìm version (vd: 1.21, 26.3, snapshot)..."
src\Vaz.WinUI\Views\Controls\WizardStep3Confirm.xaml.cs:162:    /// Đặt tên mặc định auto-generated (ví dụ "Fabric 1.21.1 #1").
src\Vaz.WinUI\Views\Controls\WizardVersionCard.xaml:67:                <TextBlock Grid.Row="1" x:Name="VersionText" Text="1.21.1" FontSize="17"
```

63 dòng. Chuỗi cứng cần sửa ở màn chi tiết là
`InstanceDetailPage.xaml:1217` (`"Tương thích hoàn toàn với Minecraft 1.21.x"`) — **để 24.6**;
24.3 chỉ làm icon. Các kết quả còn lại là comment/tài liệu, dữ liệu mẫu hoặc logic so sánh
version (giữ nguyên).

## Thứ tự thi công

1. Nền: font (bỏ pixel font) + thang chữ + hệ card. — **xong 24.1 / 24.2**
2. Icon loader chính thức. — **xong 24.3**
3. **24.4** Màn tạo instance (1 màn, 2 cột) + chế độ Đổi phiên bản. Chỉ bước A–D + G; nghiệm thu mục 1,2,4,5,8,10,13. (Nhãn commit `dbef3d4` `24.3b`; `24.4` chưa bắt đầu.)
4. **24.5** Trạng thái cài: Đang cài → Lỗi/Chưa hoàn tất → Cài tiếp (dùng chung 2 lối vào). E–F.
5. **24.6** Trang chi tiết (scroll 1 trang, 3 khối gập được, hero 1 nút + menu "⋯"); hero-only `Chơi`, ẩn nút `CHƠI` thanh dưới; sửa chuỗi `"1.21.x"` cứng ở `InstanceDetailPage.xaml`. 
6. **24.7** Light theme. (Master đồng ý ghi thêm; chưa làm.)

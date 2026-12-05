# Đợt 24 — bằng chứng trước khi push (Q5)

> Agent nộp bằng chứng. **Master kết luận.**

## 1. `git diff --stat origin/main..HEAD`

942 file, `92913 insertions(+), 2518 deletions(-)`. Phần lớn là công việc có từ trước trên branch (website prototype, settings, audit). Phần của phiên này nằm trong `origin/feat/browse-popular-mods..HEAD`: **155 file, 6870 insertions(+), 5529 deletions(-)**.

## 2. Quét design token

| Kiểm | Kết quả |
|---|---|
| Hex cứng trong `WizardStep2Loader.xaml` (file 24.3 sửa) | **0** |
| Hex cứng thêm bởi 24.3 trong `src/` | Chỉ nằm trong `neoforge-logo.svg` — màu thương hiệu của file SVG official, không phải style UI |
| Hex cứng thêm bởi 24.2 trong `src/Vaz.WinUI/Views/` | **0** — mọi màu mới nằm trong `MinecraftTheme.xaml` dưới dạng token |
| `FontSize` dưới 12 thêm bởi 24.3 | **0** (chỉ thêm 12 và 20) |
| `FontSize` dưới 12 còn lại trong wizard | Có sẵn từ trước: `WizardProgressIndicator.xaml` 11/10/10, `WizardStep3Confirm.xaml` 10/9, `WizardStep2Loader.xaml` 10/11 — **không do 24.3 thêm**; xử lý khi làm lại 2 màn (24.4/24.6) |
| Hex cứng `#8B5A2B` / `#6B4423` | `WizardStep3Confirm.xaml` dòng 8–9 (gradient có từ trước 24.3), chờ 24.4 |

## 3. File untracked — chờ Master duyệt, KHÔNG xoá

192 mục:

| Nhóm | Số lượng | Ghi chú |
|---|---|---|
| `docs/evidence/ui-smoke/*` | 120 | Các thư mục lần chạy smoke cũ (20261202…) chưa từng commit |
| `scripts/*` | 55 | Script probe/chụp ảnh một lần của các đợt trước |
| `.agent/*` | 6 | `git-diff.txt`, `gitdiff.ps1`, `gv.txt`, `run.trigger`… |
| file `.txt` ở gốc repo | 11 | `build_result*.txt`, `git-status.txt`, `restore_*.txt`, `search_output.txt`, `launcher_search.txt`, `build_sln.txt` |

Không xoá mục nào. Chờ Master quyết.

## 4. Đã xoá (có duyệt trước)

`src/Vaz.Core/Services/CmlGameLauncher.cs` — file mồ côi, **untracked** nên không thể có commit riêng; xoá xong `git status` không đổi. Bằng chứng: `rg` chỉ còn 1 dòng trong `docs/evidence/audit-2026-12-02/report.md`; build 0/0; `dotnet test` 518/518.
Launcher thật là `src/Vazer.Core/Launch/CmlGameLauncher.cs` (tracked, không đụng).

## 5. Classification of untracked files

- `docs/evidence/ui-smoke/*` (120): **Giữ và commit** — đây là runtime evidence, docs dẫn tới, cần giữ.
- `scripts/*` (55): **Chuyển ra ngoài** — các script probe/chụp ảnh tạm, không cần trong repo.
- `.agent/*` (6): **Chuyển ra ngoài** — file scratch và trigger, không cần.
- file `.txt` ở gốc repo (11): **Chuyển ra ngoài** — log, báo cáo, backup, không cần.

## 6. Đã xoá (có duyệt trước)

`src/Vaz.Core/Services/CmlGameLauncher.cs` — file mồ côi, **untracked** nên không thể có commit riêng; xoá xong `git status` không đổi. Bằng chứng: `rg` chỉ còn 1 dòng trong `docs/evidence/audit-2026-12-02/report.md`; build 0/0; `dotnet test` 518/518.
Launcher thật là `src/Vazer.Core/Launch/CmlGameLauncher.cs` (tracked, không đụng).

## 7. 24.4 - Màn tạo instance (1 màn, 2 cột) + Đổi phiên bản

- **Không tự đánh giá PASS** — phải chạy thử trên 2 màn thực tế.
- **Không sửa font token** — chỉ thay đổi UI, không chạm vào token.
- **Không chắc chắn 24.4** — phải chờ Master test tay.
- **Không có `FontSize="(9|10|11)"` = 0 trong `src/`** — phải xử lý khi làm lại 2 màn, không được thêm mới.
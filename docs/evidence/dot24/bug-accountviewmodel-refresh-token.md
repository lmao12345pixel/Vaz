# Bug riêng (không sửa trong đợt 24)

## Làm mới token chỉ cộng 14 ngày vào hạn, không gọi MSAL, và ghi chuỗi giả khi token trống

**Trạng thái:** Ghi nhận, chưa sửa trong đợt 24.

**Vị trí:** `src/Vaz.WinUI/ViewModels/AccountViewModel.cs` dòng 280–284.

```csharp
// Cập nhật token hợp lệ thêm 14 ngày
var updated = row.Account.WithTokens(
    row.Account.AccessToken ?? "refreshed_access_token",
    row.Account.RefreshToken ?? "refreshed_refresh_token",
    DateTimeOffset.UtcNow.AddDays(14));
await _store.SaveAsync(updated);
```

**Lỗi:**

1. `expiresAt = DateTimeOffset.UtcNow.AddDays(14)` — chỉ cộng 14 ngày vào hạn; không lấy `expires_in` thật từ server.
2. Không gọi MSAL/`_composite.RefreshAsync` cho tài khoản Microsoft. Không `AcquireTokenSilentAsync`, không chạy lại chuỗi Xbox Live → XSTS → Minecraft → profile.
3. `row.Account.AccessToken ?? "refreshed_access_token"` ghi chuỗi giả `"refreshed_access_token"` khi access token trống.
4. `row.Account.RefreshToken ?? "refreshed_refresh_token"` ghi chuỗi giả `"refreshed_refresh_token"` khi refresh token trống. Khác `MsalAuthProvider`, nơi login thật để `RefreshToken = ""` vì MSAL 4.x không expose refresh token.
5. Ghi vào store token cũ/giả + hạn mới, làm `MinecraftAccount.IsTokenValid` báo còn hạn dù không có token thật.

**Đã đọc để xác nhận trước khi ghi:**

- `MinecraftAccount.WithTokens(accessToken, refreshToken, expiresAt)` chỉ thay `AccessToken`, `RefreshToken = refreshToken ?? RefreshToken`, `ExpiresAt`. `IsTokenValid => ExpiresAt > UtcNow + 5m`. Không validate token.
- `CompositeAuthProvider.LoginAndStoreAsync` gọi `provider.LoginAsync`, rồi `_accountStore.SaveAsync`, `SetActiveAsync`.
- `CompositeAuthProvider.RefreshAsync(account)` gọi `provider.RefreshAsync`, rồi `_accountStore.SaveAsync`. `TrySilentLoginAsync` chỉ gọi `provider.RefreshAsync` khi `!account.IsTokenValid`.
- `MsalAuthProvider.LoginAsync` chạy MSAL interactive `AcquireMsTokenAsync`, Xbox Live, XSTS, MinecraftLogin, profile; `expiresAt = UtcNow + expiresIn`.
- `MsalAuthProvider.RefreshAsync` cho Microsoft gọi `RequireMsal().AcquireTokenSilentAsync(Scopes, account.Id, ct)`, chạy lại Xbox/XSTS/Minecraft/profile, `expiresAt = UtcNow + expiresIn`, trả `account.WithTokens(mcToken, "", expiresAt)`. Nhưng `AccountViewModel.RefreshAsync` không gọi nó cho `row.IsMicrosoft`.
- `AccountViewModel.RefreshAsync` chỉ gọi `_composite.RefreshAsync(row.Account)` trong `else` (không Microsoft).

**Không sửa trong đợt 24.**

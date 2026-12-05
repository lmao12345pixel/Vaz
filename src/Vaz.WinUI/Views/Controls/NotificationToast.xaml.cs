using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using Vaz.WinUI.Models;
using Vaz.WinUI.Helpers;
using Windows.UI;

namespace Vaz.WinUI.Views.Controls;

public sealed partial class NotificationToast : UserControl
{
    private static readonly CubicEase EaseOutCubic = new() { EasingMode = EasingMode.EaseOut };
    private static readonly CubicEase EaseInCubic = new() { EasingMode = EasingMode.EaseIn };

    /// <summary>
    /// N1: tôn trọng giảm chuyển động của CẢ app (AppThemeManager.IsReduceMotion,
    /// nạp từ GlobalSettings.ReduceMotion) LẪN hệ thống (UISettings.AnimationsEnabled).
    /// Nếu một trong hai tắt animation → toast hiện/ẩn tức thì, không slide.
    /// </summary>
    private static bool ShouldReduceMotion()
    {
        if (AppThemeManager.IsReduceMotion) return true;

        try
        {
            return !new Windows.UI.ViewManagement.UISettings().AnimationsEnabled;
        }
        catch
        {
            // UISettings có thể không khả dụng (unpackaged / quyền hạn chế) → giữ animation thường.
            return false;
        }
    }

    public NotificationItem? Notification { get; private set; }
    public event Action<NotificationToast, NotificationItem>? DismissRequested;

    private Storyboard? _progressStoryboard;
    private DispatcherTimer? _dismissTimer;
    private DateTime _dismissStartTime;
    private int _remainingMs;
    private bool _isHovered;
    private bool _isDismissing;

    public NotificationToast()
    {
        InitializeComponent();
        Unloaded += (s, e) => CleanUp();
    }

    public NotificationToast(NotificationItem model) : this()
    {
        Initialize(model);
    }

    public void Initialize(NotificationItem model)
    {
        if (Notification != null)
        {
            Notification.PropertyChanged -= OnNotificationPropertyChanged;
        }

        Notification = model;
        Notification.PropertyChanged += OnNotificationPropertyChanged;

        TitleTextBlock.Text = model.DisplayTitle;
        MessageTextBlock.Text = model.Message;

        UpdateGroupBadge();
        UpdateRichMedia();
        ApplyTypeVisuals(model);

        // Action 1
        if (model.HasAction1)
        {
            ActionButton1.Content = model.ActionLabel1;
            ActionButton1.Visibility = Visibility.Visible;
        }
        else
        {
            ActionButton1.Visibility = Visibility.Collapsed;
        }

        // Action 2
        if (model.HasAction2)
        {
            ActionButton2.Content = model.ActionLabel2;
            ActionButton2.Visibility = Visibility.Visible;
        }
        else
        {
            ActionButton2.Visibility = Visibility.Collapsed;
        }

        // Accessibility LiveSetting
        var liveSetting = model.Priority >= NotificationPriority.High
            ? AutomationLiveSetting.Assertive
            : AutomationLiveSetting.Polite;
        AutomationProperties.SetLiveSetting(this, liveSetting);

        _remainingMs = model.AutoDismissMs;

        // Progress bar mode check
        if (model.IsProgressMode)
        {
            ProgressBarFill.Visibility = Visibility.Visible;
            ProgressScale.ScaleX = Math.Clamp(model.ProgressValue / 100.0, 0, 1.0);
        }
    }

    /// <summary>
    /// N1: áp lại icon + màu accent + màu nút action theo <see cref="NotificationItem.Type"/>.
    /// Tách riêng để <see cref="OnNotificationPropertyChanged"/> gọi lại khi
    /// NotificationService.CompleteProgress đổi Type (Progress → Success/Error).
    /// </summary>
    private void ApplyTypeVisuals(NotificationItem model)
    {
        var brush = new SolidColorBrush(ParseColor(model.TypeColorHex));

        TypeColorBar.Background = brush;
        TypeIcon.Glyph = model.IconGlyph;
        TypeIcon.Foreground = brush;
        ProgressBarFill.Fill = brush;
        ActionButton1.Foreground = brush;
    }

    private void OnNotificationPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (Notification == null) return;

        DispatcherQueue?.TryEnqueue(() =>
        {
            switch (e.PropertyName)
            {
                case nameof(NotificationItem.Type):
                    // CompleteProgress đổi Progress → Success/Error: cập nhật icon + màu.
                    // (Trước N1 không có case này nên toast giữ nguyên icon tải/màu cyan.)
                    ApplyTypeVisuals(Notification);
                    break;

                case nameof(NotificationItem.ProgressValue):
                    if (Notification.IsProgressMode)
                    {
                        ProgressBarFill.Visibility = Visibility.Visible;
                        ProgressScale.ScaleX = Math.Clamp(Notification.ProgressValue / 100.0, 0, 1.0);
                    }
                    else
                    {
                        // ProgressValue = -1 → đã hoàn tất. Chuyển thanh ngang sang
                        // chế độ đếm ngược tự ẩn (StartAutoDismissCountdown sẽ bật lại).
                        StartAutoDismissCountdown();
                    }
                    break;

                case nameof(NotificationItem.IsSticky):
                case nameof(NotificationItem.AutoDismissMs):
                    // CompleteProgress gỡ sticky + set AutoDismissMs = 5000 → phải
                    // khởi động lại timer, nếu không toast Progress bị kẹt vĩnh viễn.
                    StartAutoDismissCountdown();
                    break;

                case nameof(NotificationItem.Message):
                    MessageTextBlock.Text = Notification.Message;
                    break;
                case nameof(NotificationItem.GroupCount):
                    UpdateGroupBadge();
                    break;
                case nameof(NotificationItem.ImageSource):
                    UpdateRichMedia();
                    break;
            }
        });
    }

    private void UpdateGroupBadge()
    {
        if (Notification != null && Notification.HasGroupBadge)
        {
            GroupBadgeTextBlock.Text = Notification.GroupBadgeText;
            GroupBadgeBorder.Visibility = Visibility.Visible;
        }
        else
        {
            GroupBadgeBorder.Visibility = Visibility.Collapsed;
        }
    }

    private void UpdateRichMedia()
    {
        if (Notification != null && Notification.HasImage)
        {
            try
            {
                RichMediaImage.Source = new BitmapImage(new Uri(Notification.ImageSource!));
                RichMediaContainer.Visibility = Visibility.Visible;
            }
            catch
            {
                RichMediaContainer.Visibility = Visibility.Collapsed;
            }
        }
        else
        {
            RichMediaContainer.Visibility = Visibility.Collapsed;
        }
    }

    public void AnimateIn()
    {
        // N1: giảm chuyển động → hiện ngay, không slide/fade.
        if (ShouldReduceMotion())
        {
            Opacity = 1.0;
            ToastTranslate.X = 0.0;
            if (Notification != null && !Notification.IsProgressMode)
            {
                StartAutoDismissCountdown();
            }
            return;
        }

        Opacity = 0.0;
        ToastTranslate.X = 450.0;

        var sb = UiAnimationHelper.RentStoryboard();
        var duration = new Duration(TimeSpan.FromMilliseconds(350));

        var animX = new DoubleAnimation
        {
            From = 450.0,
            To = 0.0,
            Duration = duration,
            EasingFunction = EaseOutCubic
        };
        Storyboard.SetTarget(animX, ToastTranslate);
        Storyboard.SetTargetProperty(animX, nameof(TranslateTransform.X));
        sb.Children.Add(animX);

        var animOpacity = new DoubleAnimation
        {
            From = 0.0,
            To = 1.0,
            Duration = duration,
            EasingFunction = EaseOutCubic
        };
        Storyboard.SetTarget(animOpacity, this);
        Storyboard.SetTargetProperty(animOpacity, nameof(UIElement.Opacity));
        sb.Children.Add(animOpacity);

        sb.Completed += (_, _) => UiAnimationHelper.ReturnStoryboard(sb);
        sb.Begin();

        if (Notification != null && !Notification.IsProgressMode)
        {
            StartAutoDismissCountdown();
        }
    }

    private void StartAutoDismissCountdown()
    {
        // N1: CompleteProgress đổi 4 property liên tiếp (Type, ProgressValue,
        // IsSticky, AutoDismissMs) nên hàm này có thể được gọi nhiều lần.
        // Phải huỷ timer/storyboard cũ trước, nếu không timer của lần gọi trước
        // vẫn chạy và dismiss toast sớm hơn 5s.
        _dismissTimer?.Stop();
        _dismissTimer = null;
        _progressStoryboard?.Stop();
        _progressStoryboard = null;

        if (Notification == null || Notification.AutoDismissMs <= 0 || Notification.IsSticky)
        {
            // Sticky or manual-only
            if (Notification?.IsProgressMode != true)
            {
                ProgressBarFill.Visibility = Visibility.Collapsed;
            }
            return;
        }

        ProgressBarFill.Visibility = Visibility.Visible;
        _remainingMs = Notification.AutoDismissMs;
        _dismissStartTime = DateTime.UtcNow;

        _progressStoryboard = new Storyboard();
        var progressAnim = new DoubleAnimation
        {
            From = 1.0,
            To = 0.0,
            Duration = new Duration(TimeSpan.FromMilliseconds(_remainingMs))
        };
        Storyboard.SetTarget(progressAnim, ProgressScale);
        Storyboard.SetTargetProperty(progressAnim, nameof(ScaleTransform.ScaleX));
        _progressStoryboard.Children.Add(progressAnim);
        _progressStoryboard.Begin();

        if (_isHovered)
        {
            _progressStoryboard.Pause();
            return;
        }

        _dismissTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(_remainingMs)
        };
        _dismissTimer.Tick += (s, e) => AsyncSafe.Fire(async () => {
            _dismissTimer?.Stop();
            await RequestDismissAsync();
        });
        _dismissTimer.Start();
    }

    public async Task RequestDismissAsync()
    {
        if (_isDismissing) return;
        _isDismissing = true;

        CleanUp();

        await AnimateSlideOutAsync();
        DismissRequested?.Invoke(this, Notification ?? new NotificationItem());
    }

    public async Task AnimateSlideOutAsync()
    {
        // N1: giảm chuyển động → ẩn ngay, không chờ 250ms storyboard.
        if (ShouldReduceMotion())
        {
            Opacity = 0.0;
            return;
        }

        var tcs = new TaskCompletionSource<bool>();
        var sb = UiAnimationHelper.RentStoryboard();
        var duration = new Duration(TimeSpan.FromMilliseconds(250));

        var animX = new DoubleAnimation
        {
            To = 450.0,
            Duration = duration,
            EasingFunction = EaseInCubic
        };
        Storyboard.SetTarget(animX, ToastTranslate);
        Storyboard.SetTargetProperty(animX, nameof(TranslateTransform.X));
        sb.Children.Add(animX);

        var animOpacity = new DoubleAnimation
        {
            To = 0.0,
            Duration = duration,
            EasingFunction = EaseInCubic
        };
        Storyboard.SetTarget(animOpacity, this);
        Storyboard.SetTargetProperty(animOpacity, nameof(UIElement.Opacity));
        sb.Children.Add(animOpacity);

        sb.Completed += (s, e) =>
        {
            UiAnimationHelper.ReturnStoryboard(sb);
            tcs.TrySetResult(true);
        };
        sb.Begin();

        await tcs.Task;
    }

    private void ToastCard_PointerEntered(object sender, PointerRoutedEventArgs e)
    {
        _isHovered = true;
        AnimateScale(1.02);
        AnimateCloseButtonOpacity(1.0);

        // Pause countdown on hover
        if (_dismissTimer != null && _dismissTimer.IsEnabled)
        {
            _dismissTimer.Stop();
            _progressStoryboard?.Pause();
            var elapsedMs = (int)(DateTime.UtcNow - _dismissStartTime).TotalMilliseconds;
            _remainingMs = Math.Max(500, _remainingMs - elapsedMs);
        }
    }

    private void ToastCard_PointerExited(object sender, PointerRoutedEventArgs e)
    {
        _isHovered = false;
        AnimateScale(1.0);
        AnimateCloseButtonOpacity(0.0);

        // Resume countdown on exit
        if (!_isDismissing && Notification != null && Notification.AutoDismissMs > 0 && !Notification.IsSticky && _remainingMs > 0)
        {
            _dismissStartTime = DateTime.UtcNow;
            _progressStoryboard?.Resume();

            _dismissTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(_remainingMs)
            };
            _dismissTimer.Tick += (s, args) => AsyncSafe.Fire(async () => {
                _dismissTimer?.Stop();
                await RequestDismissAsync();
            });
            _dismissTimer.Start();
        }
    }

    private void ToastCard_PointerPressed(object sender, PointerRoutedEventArgs e) => AsyncSafe.Fire(() => ToastCard_PointerPressedAsync(sender, e));

    private async Task ToastCard_PointerPressedAsync(object sender, PointerRoutedEventArgs e)
    {
        // Ignore if clicked on CloseButton or ActionButtons
        if (e.OriginalSource is DependencyObject source)
        {
            var cur = source;
            while (cur != null)
            {
                if (cur == CloseButton || cur == ActionButton1 || cur == ActionButton2) return;
                cur = VisualTreeHelper.GetParent(cur);
            }
        }

        // Primary action callback on card tap
        if (Notification?.ActionCallback1 != null)
        {
            await Notification.ActionCallback1.Invoke();
            await RequestDismissAsync();
        }
    }

    private void ActionButton1_Click(object sender, RoutedEventArgs e) => AsyncSafe.Fire(() => ActionButton1_ClickAsync(sender, e));

    private async Task ActionButton1_ClickAsync(object sender, RoutedEventArgs e)
    {
        if (Notification?.ActionCallback1 != null)
        {
            await Notification.ActionCallback1.Invoke();
            await RequestDismissAsync();
        }
    }

    private void ActionButton2_Click(object sender, RoutedEventArgs e) => AsyncSafe.Fire(() => ActionButton2_ClickAsync(sender, e));

    private async Task ActionButton2_ClickAsync(object sender, RoutedEventArgs e)
    {
        if (Notification?.ActionCallback2 != null)
        {
            await Notification.ActionCallback2.Invoke();
            await RequestDismissAsync();
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => AsyncSafe.Fire(() => CloseButton_ClickAsync(sender, e));

    private async Task CloseButton_ClickAsync(object sender, RoutedEventArgs e)
    {
        await RequestDismissAsync();
    }

    private void AnimateScale(double target)
    {
        // N1: giảm chuyển động → set thẳng, không storyboard.
        if (ShouldReduceMotion())
        {
            ToastScale.ScaleX = target;
            ToastScale.ScaleY = target;
            return;
        }

        var sb = UiAnimationHelper.RentStoryboard();
        var duration = new Duration(TimeSpan.FromMilliseconds(200));

        var animX = new DoubleAnimation { To = target, Duration = duration, EasingFunction = EaseOutCubic };
        Storyboard.SetTarget(animX, ToastScale);
        Storyboard.SetTargetProperty(animX, nameof(ScaleTransform.ScaleX));
        sb.Children.Add(animX);

        var animY = new DoubleAnimation { To = target, Duration = duration, EasingFunction = EaseOutCubic };
        Storyboard.SetTarget(animY, ToastScale);
        Storyboard.SetTargetProperty(animY, nameof(ScaleTransform.ScaleY));
        sb.Children.Add(animY);

        sb.Completed += (_, _) => UiAnimationHelper.ReturnStoryboard(sb);
        sb.Begin();
    }

    private void AnimateCloseButtonOpacity(double target)
    {
        // N1: giảm chuyển động → set thẳng, không storyboard.
        if (ShouldReduceMotion())
        {
            CloseButton.Opacity = target;
            return;
        }

        var sb = UiAnimationHelper.RentStoryboard();
        var duration = new Duration(TimeSpan.FromMilliseconds(150));

        var anim = new DoubleAnimation
        {
            To = target,
            Duration = duration,
            EasingFunction = EaseOutCubic
        };
        Storyboard.SetTarget(anim, CloseButton);
        Storyboard.SetTargetProperty(anim, nameof(UIElement.Opacity));
        sb.Children.Add(anim);

        sb.Completed += (_, _) => UiAnimationHelper.ReturnStoryboard(sb);
        sb.Begin();
    }

    private void CleanUp()
    {
        _dismissTimer?.Stop();
        _dismissTimer = null;
        _progressStoryboard?.Stop();
        _progressStoryboard = null;

        // Giải phóng BitmapImage để tránh leak native memory
        RichMediaImage.Source = null;

        if (Notification != null)
        {
            Notification.PropertyChanged -= OnNotificationPropertyChanged;
        }
    }

    private static Color ParseColor(string hex)
    {
        if (string.IsNullOrWhiteSpace(hex)) return Color.FromArgb(255, 16, 185, 129);
        hex = hex.TrimStart('#');
        if (hex.Length == 6)
        {
            var r = Convert.ToByte(hex[..2], 16);
            var g = Convert.ToByte(hex.Substring(2, 2), 16);
            var b = Convert.ToByte(hex.Substring(4, 2), 16);
            return Color.FromArgb(255, r, g, b);
        }
        return Color.FromArgb(255, 16, 185, 129);
    }
}

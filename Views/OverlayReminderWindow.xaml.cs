using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Media;
using System.Windows.Threading;
using DesktopWarning.Helpers;
using DesktopWarning.Models;
using Forms = System.Windows.Forms;
using MediaColor = System.Windows.Media.Color;

namespace DesktopWarning.Views;

public partial class OverlayReminderWindow : Window
{
    private readonly ReminderRule _rule;
    private readonly int _displaySeconds;
    private readonly TaskCompletionSource<ReminderOverlayResult> _completionSource = new();
    private DispatcherTimer? _dismissTimer;
    private bool _closing;

    public OverlayReminderWindow(ReminderRule rule, int displaySeconds)
    {
        _rule = rule;
        _displaySeconds = Math.Max(2, displaySeconds);
        InitializeComponent();

        TitleTextBlock.Text = rule.Title;
        MessageTextBlock.Text = rule.Message;
        ModeBadgeTextBlock.Text = rule.Mode == ReminderDisplayMode.Light ? "轻提醒" : "标准提醒";
        HintTextBlock.Text = rule.Mode == ReminderDisplayMode.Light
            ? $"将在 {_displaySeconds} 秒后自动淡出，不会打断当前工作。"
            : "可以直接标记完成，或稍后再提醒一次。";
        ApplyVisualTheme();

        if (rule.Mode == ReminderDisplayMode.Light)
        {
            ButtonsPanel.Visibility = Visibility.Collapsed;
        }
    }

    public Task<ReminderOverlayResult> WaitForCompletionAsync()
    {
        return _completionSource.Task;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        PositionOnActiveScreen();
        BeginShowAnimation();
        StartDismissTimer();
    }

    private void PositionOnActiveScreen()
    {
        var screen = Forms.Screen.FromPoint(Forms.Control.MousePosition);
        var dpi = VisualTreeHelper.GetDpi(this);
        Width = screen.Bounds.Width / dpi.DpiScaleX;
        Height = screen.Bounds.Height / dpi.DpiScaleY;
        Left = screen.Bounds.Left / dpi.DpiScaleX;
        Top = screen.Bounds.Top / dpi.DpiScaleY;
    }

    private void StartDismissTimer()
    {
        var seconds = _rule.Mode == ReminderDisplayMode.Light
            ? _displaySeconds
            : Math.Max(_displaySeconds, 5);

        _dismissTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(seconds)
        };
        _dismissTimer.Tick += async (_, _) =>
        {
            _dismissTimer?.Stop();
            await CompleteAsync(_rule.Mode == ReminderDisplayMode.Light
                ? ReminderAction.Acknowledged
                : ReminderAction.Snoozed);
        };
        _dismissTimer.Start();
    }

    private void BeginShowAnimation()
    {
        var ease = new QuadraticEase { EasingMode = EasingMode.EaseOut };

        AmbientHalo.BeginAnimation(
            OpacityProperty,
            new DoubleAnimation(0, 0.72, TimeSpan.FromMilliseconds(260)) { EasingFunction = ease });
        CenterContent.BeginAnimation(
            OpacityProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260)) { EasingFunction = ease });

        RootScaleTransform.BeginAnimation(
            ScaleTransform.ScaleXProperty,
            new DoubleAnimation(0.96, 1.0, TimeSpan.FromMilliseconds(260)) { EasingFunction = ease });
        RootScaleTransform.BeginAnimation(
            ScaleTransform.ScaleYProperty,
            new DoubleAnimation(0.96, 1.0, TimeSpan.FromMilliseconds(260)) { EasingFunction = ease });

        RootTranslateTransform.BeginAnimation(
            TranslateTransform.YProperty,
            new DoubleAnimation(12, 0, TimeSpan.FromMilliseconds(260)) { EasingFunction = ease });
    }

    private async Task CompleteAsync(ReminderAction action)
    {
        if (_closing)
        {
            return;
        }

        _closing = true;
        _dismissTimer?.Stop();
        await BeginHideAnimationAsync();
        _completionSource.TrySetResult(new ReminderOverlayResult(action));
        Close();
    }

    private Task BeginHideAnimationAsync()
    {
        var completion = new TaskCompletionSource();
        var storyboard = new Storyboard
        {
            Duration = TimeSpan.FromMilliseconds(450)
        };

        var opacityAnimation = new DoubleAnimation(1, 0, storyboard.Duration.TimeSpan);
        Storyboard.SetTarget(opacityAnimation, CenterContent);
        Storyboard.SetTargetProperty(opacityAnimation, new PropertyPath(OpacityProperty));

        var glowAnimation = new DoubleAnimation(AmbientHalo.Opacity, 0, storyboard.Duration.TimeSpan);
        Storyboard.SetTarget(glowAnimation, AmbientHalo);
        Storyboard.SetTargetProperty(glowAnimation, new PropertyPath(OpacityProperty));

        var translateAnimation = new DoubleAnimation(0, -10, storyboard.Duration.TimeSpan);
        Storyboard.SetTarget(translateAnimation, RootTranslateTransform);
        Storyboard.SetTargetProperty(translateAnimation, new PropertyPath(TranslateTransform.YProperty));

        var scaleXAnimation = new DoubleAnimation(1.0, 0.98, storyboard.Duration.TimeSpan);
        Storyboard.SetTarget(scaleXAnimation, RootScaleTransform);
        Storyboard.SetTargetProperty(scaleXAnimation, new PropertyPath(ScaleTransform.ScaleXProperty));

        var scaleYAnimation = new DoubleAnimation(1.0, 0.98, storyboard.Duration.TimeSpan);
        Storyboard.SetTarget(scaleYAnimation, RootScaleTransform);
        Storyboard.SetTargetProperty(scaleYAnimation, new PropertyPath(ScaleTransform.ScaleYProperty));

        storyboard.Children.Add(opacityAnimation);
        storyboard.Children.Add(glowAnimation);
        storyboard.Children.Add(translateAnimation);
        storyboard.Children.Add(scaleXAnimation);
        storyboard.Children.Add(scaleYAnimation);
        storyboard.Completed += (_, _) => completion.SetResult();
        storyboard.Begin(this);

        return completion.Task;
    }

    private async void CompleteButton_Click(object sender, RoutedEventArgs e)
    {
        await CompleteAsync(ReminderAction.Completed);
    }

    private async void SnoozeButton_Click(object sender, RoutedEventArgs e)
    {
        await CompleteAsync(ReminderAction.Snoozed);
    }

    private async void SkipButton_Click(object sender, RoutedEventArgs e)
    {
        await CompleteAsync(ReminderAction.Skipped);
    }

    private void ApplyVisualTheme()
    {
        var (start, end) = GetAccentColors(_rule);

        IconBorder.Background = CreateGradientBrush(start, end);
        IconHalo.Fill = new SolidColorBrush(MediaColor.FromArgb(36, start.R, start.G, start.B));
        AmbientHalo.Fill = new SolidColorBrush(MediaColor.FromArgb(24, start.R, start.G, start.B));
        ModeBadgeBorder.Background = new SolidColorBrush(MediaColor.FromArgb(20, start.R, start.G, start.B));
        ModeBadgeBorder.BorderBrush = new SolidColorBrush(MediaColor.FromArgb(44, end.R, end.G, end.B));
        ModeBadgeTextBlock.Foreground = new SolidColorBrush(MediaColor.FromArgb(210, end.R, end.G, end.B));
        PrimaryActionButton.Background = CreateGradientBrush(start, end);
        PrimaryActionButton.BorderBrush = new SolidColorBrush(end);
    }

    private static LinearGradientBrush CreateGradientBrush(MediaColor start, MediaColor end)
    {
        return new LinearGradientBrush(start, end, 45);
    }

    private static (MediaColor Start, MediaColor End) GetAccentColors(ReminderRule rule)
    {
        return rule.Id switch
        {
            "drink-water" => (ColorFromHex("#06B6D4"), ColorFromHex("#22D3EE")),
            "stretch" => (ColorFromHex("#F97316"), ColorFromHex("#FB923C")),
            _ => (ColorFromHex("#2563EB"), ColorFromHex("#60A5FA"))
        };
    }

    private static MediaColor ColorFromHex(string hex)
    {
        return (MediaColor)System.Windows.Media.ColorConverter.ConvertFromString(hex);
    }
}

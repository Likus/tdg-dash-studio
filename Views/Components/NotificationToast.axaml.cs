// ============================================================================
// NotificationToast.axaml.cs
// ============================================================================
// Визуальный компонент уведомления-тоста.
// SlideIn при появлении, FadeOut по сигналу IsClosing от сервиса.
// 
// Автор: Likus
// 15.11.2026
// ============================================================================

using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Views.Components
{
    public partial class NotificationToast : UserControl
    {
        private TranslateTransform? _slide;
        private Notification? _notification;
        private bool _attached;

        public NotificationToast()
        {
            InitializeComponent();

            var border = this.FindControl<Border>("RootBorder");
            _slide = border?.RenderTransform as TranslateTransform;

            if (border is not null)
            {
                border.PointerEntered += (_, _) => _notification?.RequestPause();
                border.PointerExited += (_, _) => _notification?.RequestResume();
            }
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            _attached = true;
            SyncModelSubscription();

            Dispatcher.UIThread.Post(AnimateIn);
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            SyncModelSubscription();

            if (_attached)
            {
                if (_notification?.IsClosing == true)
                    AnimateOut();
                else
                    AnimateIn();
            }
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            _attached = false;
            _notification?.RequestResume();
            SyncModelSubscription();
            base.OnDetachedFromVisualTree(e);
        }

        private void SyncModelSubscription()
        {
            if (_notification is not null)
                _notification.PropertyChanged -= OnNotificationPropertyChanged;

            _notification = DataContext as Notification;

            if (_notification is not null)
            {
                _notification.PropertyChanged += OnNotificationPropertyChanged;
                ApplyStyle();
            }
        }

        private void OnNotificationPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(Notification.IsClosing)
                && _notification?.IsClosing == true)
            {
                AnimateOut();
            }
        }

        private void AnimateIn()
        {
            if (!_attached) return;

            Opacity = 1;
            if (_slide is not null)
                _slide.Y = 0;
        }

        private void AnimateOut()
        {
            Opacity = 0;
        }

        private void ApplyStyle()
        {
            if (_notification is null) return;

            var border = this.FindControl<Border>("RootBorder");
            var icon = this.FindControl<TextBlock>("IconText");
            if (border is null || icon is null) return;

            var (color, glyph) = _notification.Type switch
            {
                NotificationType.Success => ("#2ECC71", "✓"),
                NotificationType.Warning => ("#F39C12", "⚠"),
                NotificationType.Error   => ("#E74C3C", "✕"),
                _                        => ("#4A90E2", "ℹ")
            };

            border.BorderBrush = Brush.Parse(color);
            icon.Foreground = Brush.Parse(color);
            icon.Text = glyph;
        }

        private void CloseButton_Click(object? sender, RoutedEventArgs e)
        {
            _notification?.RequestClose();
        }
    }
}
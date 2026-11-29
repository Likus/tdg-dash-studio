// ============================================================================
// NotificationService.cs
// ============================================================================
// Сервис для управления уведомлениями-тостами.
// Уведомления живут 3-5 секунд, затем плавно исчезают.
// 
// Все методы вызываются из UI-потока: сервис использует DispatcherTimer
// и работает с коллекцией, привязанной к UI.
// 
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Avalonia.Threading;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Сервис для показа уведомлений-тостов.
    /// </summary>
    public class NotificationService : IDisposable
    {
        private static readonly TimeSpan FadeOutDuration = TimeSpan.FromMilliseconds(300);

        private readonly ObservableCollection<Notification> _notifications = new();
        private readonly ObservableCollection<Notification> _history = new();
        private readonly Dictionary<string, NotificationTimers> _timers = new();
        private bool _isDisposed;

        /// <summary>
        /// Коллекция активных уведомлений. Только для чтения извне.
        /// </summary>
        public ObservableCollection<Notification> Notifications => _notifications;

        /// <summary>
        /// Журнал сообщений: новые сверху, старые остаются после закрытия тоста.
        /// </summary>
        public ObservableCollection<Notification> History => _history;

        public void ShowInfo(string message)
            => Show(message, NotificationType.Info, TimeSpan.FromSeconds(3));

        public void ShowSuccess(string message)
            => Show(message, NotificationType.Success, TimeSpan.FromSeconds(3));

        public void ShowWarning(string message)
            => Show(message, NotificationType.Warning, TimeSpan.FromSeconds(5));

        public void ShowError(string message)
            => Show(message, NotificationType.Error, TimeSpan.FromSeconds(5));

        /// <summary>
        /// Плавно закрывает уведомление: сначала FadeOut, затем удаление.
        /// Повторные вызовы игнорируются.
        /// </summary>
        public void Dismiss(Notification notification)
        {
            if (_isDisposed || notification is null) return;
            if (notification.IsClosing) return;
            if (!_timers.TryGetValue(notification.Id, out var timers)) return;

            timers.Lifetime?.Stop();

            notification.IsClosing = true;

            var removal = new DispatcherTimer { Interval = FadeOutDuration };
            removal.Tick += (_, _) =>
            {
                removal.Stop();
                Remove(notification);
            };

            timers.Removal = removal;
            removal.Start();
        }

        private void Show(string message, NotificationType type, TimeSpan duration)
        {
            if (_isDisposed) return;

            var notification = new Notification(message, type);

            notification.CloseRequested += (_, _) => Dismiss(notification);
            notification.PauseRequested += (_, _) => Pause(notification);
            notification.ResumeRequested += (_, _) => Resume(notification);

            var lifetime = new DispatcherTimer { Interval = duration };
            lifetime.Tick += (_, _) =>
            {
                lifetime.Stop();
                Dismiss(notification);
            };

            _timers[notification.Id] = new NotificationTimers
            {
                Lifetime = lifetime,
                Remaining = duration,
                StartedAt = DateTime.UtcNow
            };
            _notifications.Add(notification);
            _history.Insert(0, notification);

            if (_history.Count > 200)
                _history.RemoveAt(_history.Count - 1);

            lifetime.Start();
        }

        /// <summary>
        /// Приостанавливает таймер жизни уведомления, сохраняя остаток.
        /// </summary>
        public void Pause(Notification notification)
        {
            if (_isDisposed || notification.IsClosing)
                return;

            if (!_timers.TryGetValue(notification.Id, out var timers) ||
                timers.IsPaused)
            {
                return;
            }

            timers.Lifetime?.Stop();
            timers.Remaining -= DateTime.UtcNow - timers.StartedAt;

            if (timers.Remaining < TimeSpan.Zero)
                timers.Remaining = TimeSpan.Zero;

            timers.IsPaused = true;
        }

        /// <summary>
        /// Возобновляет таймер жизни с сохранённым остатком.
        /// </summary>
        public void Resume(Notification notification)
        {
            if (_isDisposed || notification.IsClosing)
                return;

            if (!_timers.TryGetValue(notification.Id, out var timers) ||
                !timers.IsPaused)
            {
                return;
            }

            timers.IsPaused = false;

            if (timers.Remaining <= TimeSpan.Zero)
            {
                Dismiss(notification);
                return;
            }

            if (timers.Lifetime is null)
                return;

            timers.Lifetime.Interval = timers.Remaining;
            timers.StartedAt = DateTime.UtcNow;
            timers.Lifetime.Start();
        }

        private void Remove(Notification notification)
        {
            if (_timers.Remove(notification.Id, out var timers))
            {
                timers.Lifetime?.Stop();
                timers.Removal?.Stop();
            }

            _notifications.Remove(notification);
        }

        /// <summary>
        /// Очищает журнал сообщений.
        /// </summary>
        public void ClearHistory()
        {
            if (!_isDisposed)
                _history.Clear();
        }

        public void Dispose()
        {
            if (_isDisposed) return;
            _isDisposed = true;

            foreach (var timers in _timers.Values)
            {
                timers.Lifetime?.Stop();
                timers.Removal?.Stop();
            }

            _timers.Clear();
            _notifications.Clear();
            _history.Clear();
        }

        /// <summary>
        /// Два таймера на уведомление: срок жизни и отложенное удаление после FadeOut.
        /// </summary>
        private sealed class NotificationTimers
        {
            public DispatcherTimer? Lifetime { get; set; }
            public DispatcherTimer? Removal { get; set; }
            public TimeSpan Remaining { get; set; }
            public DateTime StartedAt { get; set; }
            public bool IsPaused { get; set; }
        }
    }
}
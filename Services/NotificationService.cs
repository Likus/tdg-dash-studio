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
// 10.2026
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
        // Должно совпадать с Duration анимации Opacity в NotificationToast.axaml.
        private static readonly TimeSpan FadeOutDuration = TimeSpan.FromMilliseconds(300);

        private readonly ObservableCollection<Notification> _notifications = new();
        private readonly Dictionary<string, NotificationTimers> _timers = new();
        private bool _isDisposed;

        /// <summary>
        /// Коллекция активных уведомлений. Только для чтения извне.
        /// </summary>
        public ObservableCollection<Notification> Notifications => _notifications;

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

            // Отменяем таймер автозакрытия: пользователь уже решил.
            timers.Lifetime?.Stop();

            // Запускаем анимацию в View.
            notification.IsClosing = true;

            // Удаляем из коллекции только после завершения анимации.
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

            // Кнопка "×" в View вызывает Notification.RequestClose(),
            // который приходит сюда — в единую точку закрытия.
            notification.CloseRequested += (_, _) => Dismiss(notification);

            var lifetime = new DispatcherTimer { Interval = duration };
            lifetime.Tick += (_, _) =>
            {
                lifetime.Stop();
                Dismiss(notification);
            };

            _timers[notification.Id] = new NotificationTimers { Lifetime = lifetime };
            _notifications.Add(notification);
            lifetime.Start();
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
        }

        /// <summary>
        /// Два таймера на уведомление: срок жизни и отложенное удаление после FadeOut.
        /// </summary>
        private sealed class NotificationTimers
        {
            public DispatcherTimer? Lifetime { get; set; }
            public DispatcherTimer? Removal { get; set; }
        }
    }
}
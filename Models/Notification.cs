// ============================================================================
// Notification.cs
// ============================================================================
// Модель уведомления для системы тостов.
// 
// Автор: Likus
// 10.2026
// ============================================================================

using System;

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Тип уведомления (определяет цвет и время показа).
    /// </summary>
    public enum NotificationType
    {
        Info,
        Success,
        Warning,
        Error
    }

    /// <summary>
    /// Модель уведомления для отображения в UI.
    /// </summary>
    public class Notification : ObservableObject
    {
        private bool _isClosing;

        public string Id { get; } = Guid.NewGuid().ToString("N");

        public string Message { get; }

        public NotificationType Type { get; }

        public DateTimeOffset CreatedAt { get; } = DateTimeOffset.UtcNow;

        /// <summary>
        /// Флаг начала закрытия. View реагирует на него запуском FadeOut.
        /// Сам элемент из коллекции в этот момент ещё не удалён.
        /// </summary>
        public bool IsClosing
        {
            get => _isClosing;
            set => SetProperty(ref _isClosing, value);
        }

        /// <summary>
        /// Запрос на закрытие от пользователя (клик по "×").
        /// Подписывается NotificationService.
        /// </summary>
        public event EventHandler? CloseRequested;

        public Notification(string message, NotificationType type)
        {
            Message = message;
            Type = type;
        }

        /// <summary>
        /// Запрашивает закрытие уведомления у сервиса.
        /// </summary>
        public void RequestClose() => CloseRequested?.Invoke(this, EventArgs.Empty);
    }
}
// ============================================================================
// Notification.cs
// ============================================================================
// Модель уведомления для системы тостов.
// 
// Автор: Likus
// 28.11.2026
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
        /// Время сообщения для журнала.
        /// </summary>
        public string TimeText =>
            CreatedAt.ToLocalTime().ToString("HH:mm:ss");

        /// <summary>
        /// Цвет значка по типу сообщения.
        /// </summary>
        public string SeverityColor => Type switch
        {
            NotificationType.Success => "#2ECC71",
            NotificationType.Warning => "#F39C12",
            NotificationType.Error => "#E74C3C",
            _ => "#4A90E2"
        };

        /// <summary>
        /// Значок по типу сообщения.
        /// </summary>
        public string SeverityGlyph => Type switch
        {
            NotificationType.Success => "✓",
            NotificationType.Warning => "⚠",
            NotificationType.Error => "✕",
            _ => "ℹ"
        };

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

        /// <summary>
        /// Курсор наведён на уведомление: таймер жизни нужно приостановить.
        /// </summary>
        public event EventHandler? PauseRequested;

        /// <summary>
        /// Курсор ушёл с уведомления: таймер жизни продолжается.
        /// </summary>
        public event EventHandler? ResumeRequested;

        public Notification(string message, NotificationType type)
        {
            Message = message;
            Type = type;
        }

        /// <summary>
        /// Запрашивает закрытие уведомления у сервиса.
        /// </summary>
        public void RequestClose() => CloseRequested?.Invoke(this, EventArgs.Empty);

        /// <summary>
        /// Приостанавливает таймер жизни, пока курсор на уведомлении.
        /// </summary>
        public void RequestPause() => PauseRequested?.Invoke(this, EventArgs.Empty);

        /// <summary>
        /// Возобновляет таймер жизни после ухода курсора.
        /// </summary>
        public void RequestResume() => ResumeRequested?.Invoke(this, EventArgs.Empty);
    }
}
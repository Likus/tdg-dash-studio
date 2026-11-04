// ============================================================================
// AutosaveService.cs
// ============================================================================
// Фоновый сервис для автоматического сохранения состояния проекта.
// Реализует паттерн debounce: сохраняет данные только после периода бездействия.
// 
// Автор: Likus
// 10.2026
// ============================================================================

using System;
using System.Threading;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Управляет автоматическим сохранением проекта с задержкой (debounce).
    /// </summary>
    public class AutosaveService : IDisposable
    {
        private readonly ProjectStorage _storage;
        private readonly Func<ProjectDocument> _getSnapshot;
        private readonly Timer _timer;
        private readonly TimeSpan _delay;
        private bool _isDisposed;

        /// <summary>
        /// Создаёт сервис автосохранения.
        /// </summary>
        /// <param name="storage">Сервис для работы с файлами.</param>
        /// <param name="getSnapshot">Функция, возвращающая текущее состояние документа.</param>
        /// <param name="delay">Время бездействия перед сохранением (например, 2 секунды).</param>
        public AutosaveService(ProjectStorage storage, Func<ProjectDocument> getSnapshot, TimeSpan delay)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _getSnapshot = getSnapshot ?? throw new ArgumentNullException(nameof(getSnapshot));
            _delay = delay;
            
            _timer = new Timer(OnTimerElapsed, null, Timeout.Infinite, Timeout.Infinite);
        }

        /// <summary>
        /// Вызывается при любом изменении в проекте. Сбрасывает таймер.
        /// </summary>
        public void Trigger()
        {
            if (_isDisposed) return;

            _timer.Change(_delay, Timeout.InfiniteTimeSpan);
        }

        /// <summary>
        /// Метод, выполняемый по истечении таймера (в фоновом потоке ThreadPool).
        /// </summary>
        private void OnTimerElapsed(object? state)
        {
            if (_isDisposed) return;

            try
            {
                var snapshot = _getSnapshot();

                _storage.SaveProjectJson(snapshot);

            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AUTOSAVE] Ошибка сохранения: {ex.Message}");
            }
        }

        /// <summary>
        /// Останавливает таймер и освобождает ресурсы.
        /// </summary>
        public void Dispose()
        {
            if (_isDisposed) return;
            _isDisposed = true;
            
            using var waitHandle = new ManualResetEvent(false);
            _timer.Dispose(waitHandle);
            waitHandle.WaitOne();
        }
    }
}
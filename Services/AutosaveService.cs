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
            
            // Timer с бесконечным периодом: мы будем перезапускать его вручную
            _timer = new Timer(OnTimerElapsed, null, Timeout.Infinite, Timeout.Infinite);
        }

        /// <summary>
        /// Вызывается при любом изменении в проекте. Сбрасывает таймер.
        /// </summary>
        public void Trigger()
        {
            if (_isDisposed) return;

            // Перезапускаем таймер: если он уже тикал, он сбросится и начнёт отсчёт заново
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
                // 1. Получаем снимок состояния
                var snapshot = _getSnapshot();

                // 2. Сохраняем JSON в рабочую папку
                _storage.SaveProjectJson(snapshot);

                // (Опционально) Здесь можно вывести лог для отладки:
                // Console.WriteLine($"[AUTOSAVE] Сохранено в {_delay.TotalSeconds}с после последнего изменения.");
            }
            catch (Exception ex)
            {
                // В production здесь стоит использовать логгер, а не Console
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
            
            // Останавливаем таймер и ждём завершения текущей операции, если она есть
            using var waitHandle = new ManualResetEvent(false);
            _timer.Dispose(waitHandle);
            waitHandle.WaitOne();
        }
    }
}
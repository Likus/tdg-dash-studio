// ============================================================================
// ObservableObject.cs
// ============================================================================
// Базовый класс
// Реализует INotifyPropertyChanged для поддержки двусторонней привязки данных (Binding).
// 
// Автор: Likus
// 20.10.2026
// ============================================================================

using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace tdg_dash_studio
{
    /// <summary>
    /// Базовый класс для ViewModel, обеспечивающий уведомление UI об изменениях свойств.
    /// </summary>
    public abstract class ObservableObject : INotifyPropertyChanged
    {
        /// <summary>
        /// Событие, на которое подписывается UI для получения уведомлений об изменениях.
        /// </summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>
        /// Вызывает событие PropertyChanged для указанного свойства.
        /// Благодаря [CallerMemberName], имя свойства подставляется автоматически.
        /// </summary>
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        /// <summary>
        /// Устанавливает новое значение поля и вызывает уведомление, если значение изменилось.
        /// Значительно сокращает код в свойствах ViewModel.
        /// </summary>
        /// <typeparam name="T">Тип значения</typeparam>
        /// <param name="field">Ссылка на приватное поле (backing field)</param>
        /// <param name="value">Новое значение</param>
        /// <param name="propertyName">Имя свойства (заполняется автоматически)</param>
        /// <returns>True, если значение было изменено; иначе False.</returns>
        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
            {
                return false; // Значение не изменилось, уведомлять не нужно
            }

            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }
    }
}
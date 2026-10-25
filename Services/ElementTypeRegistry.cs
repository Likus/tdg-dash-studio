// ============================================================================
// ElementTypeRegistry.cs
// ============================================================================
// Реестр типов элементов.
// 
// Автор: Likus
// 10.2026
// ============================================================================

using System.Collections.Generic;
using tdg_dash_studio.Models;

namespace tdg_dash_studio.Services
{
    /// <summary>
    /// Реестр типов элементов. 
    /// Может быть зарегистрирован в DI или создан как зависимость.
    /// </summary>
    public class ElementTypeRegistry
    {
        private readonly Dictionary<ElementType, ElementTypeDescriptor> _descriptors = new();

        public ElementTypeRegistry()
        {
            // Регистрация статических типов (Этап 4)
            Register(new ElementTypeDescriptor
            {
                Type = ElementType.Rectangle,
                DisplayName = "Прямоугольник",
                DefaultWidth = 100,
                DefaultHeight = 100,
                RequiresColor = true
            });

            Register(new ElementTypeDescriptor
            {
                Type = ElementType.Text,
                DisplayName = "Текст",
                DefaultWidth = 150,
                DefaultHeight = 30,
                RequiresFont = true,
                RequiresColor = true
            });

            Register(new ElementTypeDescriptor
            {
                Type = ElementType.Image,
                DisplayName = "Изображение",
                DefaultWidth = 100,
                DefaultHeight = 100,
                RequiresImage = true
            });

            Register(new ElementTypeDescriptor
            {
                Type = ElementType.Pictogram,
                DisplayName = "Пиктограмма",
                DefaultWidth = 100,
                DefaultHeight = 100,
                RequiresImage = true,
                RequiresColor = true
            });

            // Динамические типы пока регистрируем с базовыми значениями
            Register(new ElementTypeDescriptor { Type = ElementType.Arrow, DisplayName = "Стрелка", RequiresImage = true });
            Register(new ElementTypeDescriptor { Type = ElementType.BarT, DisplayName = "Бар (T)", RequiresImage = true });
            Register(new ElementTypeDescriptor { Type = ElementType.BarL, DisplayName = "Бар (L)", RequiresImage = true });
            Register(new ElementTypeDescriptor { Type = ElementType.BarS, DisplayName = "Бар (S)", RequiresColor = true });
            Register(new ElementTypeDescriptor { Type = ElementType.Digit, DisplayName = "Цифры", RequiresFont = true, RequiresColor = true });
            Register(new ElementTypeDescriptor { Type = ElementType.Ticks, DisplayName = "Шкала", RequiresImage = true, RequiresColor = true });
        }

        public void Register(ElementTypeDescriptor descriptor)
        {
            _descriptors[descriptor.Type] = descriptor;
        }

        public ElementTypeDescriptor GetDescriptor(ElementType type)
        {
            if (_descriptors.TryGetValue(type, out var descriptor))
                return descriptor;
            
            // Fallback на случай неизвестного типа
            return new ElementTypeDescriptor 
            { 
                Type = type, 
                DisplayName = type.ToString(), 
                DefaultWidth = 100, 
                DefaultHeight = 100 
            };
        }

        public IEnumerable<ElementTypeDescriptor> GetAllDescriptors() => _descriptors.Values;
    }
}
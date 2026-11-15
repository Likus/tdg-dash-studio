// ============================================================================
// ElementTypeRegistry.cs
// ============================================================================
// Реестр типов элементов.
// 
// Автор: Likus
// 14.11.2026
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
            Register(new ElementTypeDescriptor
            {
                Type = ElementType.Rectangle,
                DisplayName = "Прямоугольник",
                Icon = ElementTypeInfo.GetIcon(ElementType.Rectangle),
                IsImplemented = true,
                DefaultWidth = 100,
                DefaultHeight = 100,
                RequiresColor = true,
                RotationPolicy = RotationPolicy.Baked
            });

            Register(new ElementTypeDescriptor
            {
                Type = ElementType.Text,
                DisplayName = "Текст",
                Icon = ElementTypeInfo.GetIcon(ElementType.Text),
                IsImplemented = true,
                DefaultWidth = 150,
                DefaultHeight = 30,
                RequiresFont = true,
                RequiresColor = true,
                RotationPolicy = RotationPolicy.None
            });

            Register(new ElementTypeDescriptor
            {
                Type = ElementType.Image,
                DisplayName = "Изображение",
                Icon = ElementTypeInfo.GetIcon(ElementType.Image),
                IsImplemented = true,
                DefaultWidth = 100,
                DefaultHeight = 100,
                RequiresImage = true,
                RotationPolicy = RotationPolicy.Baked
            });

            Register(new ElementTypeDescriptor
            {
                Type = ElementType.Pictogram,
                DisplayName = "Пиктограмма",
                Icon = ElementTypeInfo.GetIcon(ElementType.Pictogram),
                IsImplemented = true,
                DefaultWidth = 100,
                DefaultHeight = 100,
                RequiresImage = true,
                RequiresColor = true,
                RotationPolicy = RotationPolicy.Baked
            });

            Register(new ElementTypeDescriptor
            {
                Type = ElementType.Arrow,
                DisplayName = "Стрелка",
                Icon = ElementTypeInfo.GetIcon(ElementType.Arrow),
                IsImplemented = true,
                DefaultWidth = 100,
                DefaultHeight = 100,
                RequiresImage = true,
                RotationPolicy = RotationPolicy.BakedBasePlusSignal
            });
            Register(new ElementTypeDescriptor
            {
                Type = ElementType.BarT,
                DisplayName = "Бар (T)",
                Icon = ElementTypeInfo.GetIcon(ElementType.BarT),
                IsImplemented = true,
                DefaultWidth = 300,
                DefaultHeight = 64,
                RequiresImage = true,
                RotationPolicy = RotationPolicy.None
            });
            Register(new ElementTypeDescriptor
            {
                Type = ElementType.BarL,
                DisplayName = "Бар (L)",
                Icon = ElementTypeInfo.GetIcon(ElementType.BarL),
                IsImplemented = true,
                DefaultWidth = 300,
                DefaultHeight = 32,
                RequiresImage = true,
                RotationPolicy = RotationPolicy.None
            });
            Register(new ElementTypeDescriptor
            {
                Type = ElementType.BarS,
                DisplayName = "Бар (S)",
                Icon = ElementTypeInfo.GetIcon(ElementType.BarS),
                IsImplemented = true,
                DefaultWidth = 12,
                DefaultHeight = 120,
                RequiresColor = true,
                RotationPolicy = RotationPolicy.AnglesOnly
            });
            Register(new ElementTypeDescriptor { Type = ElementType.Digit, DisplayName = "Цифры", Icon = ElementTypeInfo.GetIcon(ElementType.Digit), IsImplemented = true, DefaultWidth = 100, DefaultHeight = 40, RequiresFont = true, RequiresColor = true, RotationPolicy = RotationPolicy.None });
            Register(new ElementTypeDescriptor
            {
                Type = ElementType.Ticks,
                DisplayName = "Шкала",
                Icon = ElementTypeInfo.GetIcon(ElementType.Ticks),
                IsImplemented = true,
                DefaultWidth = 100,
                DefaultHeight = 100,
                RequiresImage = true,
                RequiresColor = true,
                RotationPolicy = RotationPolicy.None
            });
        }

        public void Register(ElementTypeDescriptor descriptor)
        {
            _descriptors[descriptor.Type] = descriptor;
        }

        public ElementTypeDescriptor GetDescriptor(ElementType type)
        {
            if (_descriptors.TryGetValue(type, out var descriptor))
                return descriptor;
            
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
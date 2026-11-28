// ============================================================================
// Element.cs
// ============================================================================
// Базовая модель элемента на холсте.
// Хранит только общие свойства; всё специфичное — в наследниках.
// 
// Автор: Likus
// 28.11.2026
// ============================================================================

using System;
using System.Text.Json.Serialization;

namespace tdg_dash_studio.Models
{
    /// <summary>
    /// Базовая модель визуального элемента на холсте редактора.
    /// </summary>
    public abstract class Element : ObservableObject
    {
        private string _name = "Element";
        private int _page = 1;
        private double _x;
        private double _y;
        private double _width = 100;
        private double _height = 100;
        private string _enableExpression = "HI";
        private string _group = "";
        private bool? _previewEnabled;

        /// <summary>
        /// Стабильный уникальный идентификатор элемента (без дефисов).
        /// </summary>
        public string Id { get; init; } = Guid.NewGuid().ToString("N");

        /// <summary>
        /// Тип элемента. Определяется наследником.
        /// </summary>
        public abstract ElementType Type { get; }

        /// <summary>
        /// Emoji-иконка типа для списков и палитр.
        /// </summary>
        [JsonIgnore]
        public string TypeIcon => ElementTypeInfo.GetIcon(Type);

        private bool _hasBrokenAssets;

        /// <summary>
        /// True, если элемент ссылается на отсутствующий ресурс.
        /// Вычисляется при загрузке и изменении библиотеки; не сохраняется.
        /// </summary>
        [JsonIgnore]
        public bool HasBrokenAssets
        {
            get => _hasBrokenAssets;
            set => SetProperty(ref _hasBrokenAssets, value);
        }

        /// <summary>
        /// Смысл координат X/Y у элемента.
        /// </summary>
        public virtual ElementAnchor Anchor => ElementAnchor.TopLeft;

        /// <summary>
        /// Номер страницы, к которой привязан элемент (1-10).
        /// </summary>
        public int Page
        {
            get => _page;
            set => SetProperty(ref _page, value);
        }

        /// <summary>
        /// Отображаемое имя элемента в списке и на холсте.
        /// </summary>
        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        /// <summary>
        /// Координата X левого верхнего угла элемента относительно холста.
        /// </summary>
        public double X
        {
            get => _x;
            set => SetProperty(ref _x, RoundPixel(value));
        }

        /// <summary>
        /// Координата Y левого верхнего угла элемента относительно холста.
        /// </summary>
        public double Y
        {
            get => _y;
            set => SetProperty(ref _y, RoundPixel(value));
        }

        /// <summary>
        /// Ширина элемента в пикселях.
        /// </summary>
        public double Width
        {
            get => _width;
            set => SetProperty(ref _width, RoundPixel(value));
        }

        /// <summary>
        /// Высота элемента в пикселях.
        /// </summary>
        public double Height
        {
            get => _height;
            set => SetProperty(ref _height, RoundPixel(value));
        }

        /// <summary>
        /// Условие видимости/активности (поле ENABLE в scr.txt).
        /// </summary>
        public string EnableExpression
        {
            get => _enableExpression;
            set
            {
                if (SetProperty(ref _enableExpression, value))
                {
                    OnPropertyChanged(nameof(IsEnabledByExpression));
                    OnPropertyChanged(nameof(ListOpacity));
                }
            }
        }

        /// <summary>
        /// Активен ли элемент по текущему ENABLE.
        /// LO считается выключенным состоянием.
        /// </summary>
        public bool IsEnabledByExpression =>
            _previewEnabled ??
            !string.Equals(
                (EnableExpression ?? "").Trim(),
                "LO",
                StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Временное состояние активности из симуляции сигналов.
        /// Не сохраняется в проекте; null — обычное поведение ENABLE.
        /// </summary>
        [JsonIgnore]
        public bool? PreviewEnabled
        {
            get => _previewEnabled;
            set
            {
                if (_previewEnabled == value)
                    return;

                _previewEnabled = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsEnabledByExpression));
                OnPropertyChanged(nameof(ListOpacity));
            }
        }

        /// <summary>
        /// Прозрачность элемента в списке: выключенные элементы приглушаются.
        /// </summary>
        public double ListOpacity => IsEnabledByExpression ? 1.0 : 0.35;

        /// <summary>
        /// Логическая группа элемента (поле GROUP в scr.txt).
        /// </summary>
        public string Group
        {
            get => _group;
            set
            {
                if (SetProperty(ref _group, value))
                    OnPropertyChanged(nameof(HasGroup));
            }
        }

        /// <summary>
        /// True, если элемент входит в логическую группу.
        /// </summary>
        [JsonIgnore]
        public bool HasGroup => !string.IsNullOrWhiteSpace(_group);

        /// <summary>
        /// Нативный формат хранит координаты и размеры целыми пикселями.
        /// </summary>
        protected static double RoundPixel(double value) =>
            double.IsFinite(value)
                ? Math.Round(value, MidpointRounding.AwayFromZero)
                : 0;
    }
}

# TDG Dash Studio

Конфигуратор цифровых панелей приборов TDG Electronics. Заменяет
текстовый Dash7 визуальным редактором: элементы, ресурсы, граф логики,
импорт существующих проектов и сборка пакета для панели.

## Возможности

### Редактор панели
- 10 страниц, фиксированный холст `1024×600`.
- Типы элементов: `RECTANGLE`, `IMAGE`, `PICTOGRAM`, `TEXT`, `ARROW`,
  `BAR_T`, `BAR_L`, `BAR_S`, `DIGT`, `TICKS`.
- Перемещение, изменение размера, поворот; координаты, размеры и углы —
  целые.
- Undo/Redo, копирование, вставка, дублирование, смена z-order.
- Сетка, линейки, привязка к сетке, краям и другим элементам.
- Зум `25–400%`, панорамирование, «вписать в окно».
- Режимы «Тех. графика» и «Предпросмотр» — чистый холст без служебных
  рамок, маркеров, сетки и линеек.
- Библиотека изображений, цветов и шрифтов; поддержка `.fon`.

### Логика и CAN
- Отдельный графический редактор логики.
- Сигналы: `HI`, `LO`, `IGNITION_ST`, `ADC`, `DI`, `DATA`, `TIME_*`,
  `GPS`, `DASH_*`, `ALARM_*`, `LAPTIME_*`.
- Промежуточные ноды: `CAN1/2_CHANNEL`, `AXIS`, `CONVERT`, `COMPARE`,
  `AND`, `OR`, `NOT`, `CHECK_BIT`, `TIM`, `COUNTER`.
- Служебные ноды: `LOGGER_SETUP`, `LOGGER_ITEM`, `WIFI`.
- Имена нод с экспортом комментарием и импортом обратно.
- Компактные ноды, прямое соединение без зазора, линии при смещении,
  примагничивание к портам, мини-карта.
- Связи экземпляров `DASH`, `CAN`, `AXIS`, `CONVERT` и логических групп.

### Импорт и экспорт
- Импорт `scr.txt` Dash7: ассеты, элементы, логика, CAN, `WIFI_SETUP`.
- Импорт всегда создаёт новый проект и показывает диагностику.
- Экспорт нативного `scr.txt` и сборка пакета для панели.

## Формат проекта

Проект хранится в `.tdgds` — самодостаточном ZIP-архиве с `project.json`,
ресурсами и контрольной суммой SHA-256.

- Текущая версия формата — **1.1**.
- Структура, схема JSON и правила совместимости:
  [`docs/spec/project-format.md`](./docs/spec/project-format.md).

## Стек

- .NET 10
- Avalonia UI 12
- SkiaSharp

## Сборка и запуск

По умолчанию используется конфигурация **Release**
(`Directory.Build.props`). Для отладочной сборки явно указать `Debug`.

```powershell
dotnet build "tdg dash studio.csproj"
dotnet run --project "tdg dash studio.csproj"

dotnet build "tdg dash studio.csproj" -c Debug
```

Сборка без apphost:

```powershell
dotnet build "tdg dash studio.csproj" -p:UseAppHost=false
```

### Тесты

```powershell
dotnet run --project tests/LogicTests/LogicTests.csproj
```

Проверяют создание всех типов нод, порты и поля, экспорт, импорт,
JSON round-trip, дублирование и удаление. Внешних пакетов не требуют.

### Портативная Release-сборка

```powershell
dotnet publish "tdg dash studio.csproj" -p:PublishProfile=Portable
```

Результат — самодостаточный exe и README:

```text
dist\win-x64\
├── TDG Dash Studio.exe
└── README.md
```

Внутренние библиотеки .NET, Avalonia и SkiaSharp упакованы в exe
и не засоряют папку. .NET Runtime на целевой машине не требуется.
При первом запуске рядом с exe создаётся рабочая папка `_work/`;
`session.json` появляется после открытия или сохранения проекта.

Профиль сборки: `Properties/PublishProfiles/Portable.pubxml`
(`win-x64`, self-contained, single-file, сжатие).

## Документация

- [`docs/spec/elements.md`](./docs/spec/elements.md) — элементы и их поля.
- [`docs/spec/logic.md`](./docs/spec/logic.md) — логика, CAN, Wi-Fi.
- [`docs/spec/import.md`](./docs/spec/import.md) — импорт Dash7.
- [`docs/spec/project-format.md`](./docs/spec/project-format.md) — формат `.tdgds`.
- [`roadmap.md`](./roadmap.md) — что осталось сделать.

## Статус

`0.1.0.2`, подготовка к первому пробному релизу.

Основные ограничения:

- проверки на реальной панели ещё не завершены;
- расхождения `DIGT` с `DATA`/`TIME_*`;
- не реализованы `CAN_STREAM`/`CAN_OUT` и часть служебных блоков
  оригинала.

Актуальный список задач — в [`roadmap.md`](./roadmap.md).

# ADR 0206: Пересадка CascadeIDE на движок Zaneris/passenger и выравнивание на net11.0

**Статус:** Accepted (направление)  
**Дата:** 2026-12-09  
**Авторство:** оператор + агент (итоги обсуждения и разведки `Zaneris/passenger#2878`, 2026-12-09)

## Связанные ADR

| ADR | Роль |
|-----|------|
| [0021](0021-pfd-mfd-cockpit-attention-model.md) | PFD / MFD — модель внимания кокпита Cascade IDE |
| [0044](0044-avalonia-host-skia-agent-chat-surface.md) | Avalonia как фюзеляж и кастомные Skia-поверхности |
| [0046](0046-presentation-layout-authority-and-cockpit-invariants.md) | CDS и инварианты P / F / M |
| [0101](0101-licensing-and-commercialization-strategy.md) | Лицензионная политика и атрибуция сторонних компонентов |
| [0162](0162-monaco-forward-editor-webview2-host.md) / [0163](0163-monaco-native-capability-bus-full-forward-migration.md) | Ветка Monaco / WebView2 (теряет приоритет при переходе на нативный Roslyn-редактор `Passenger`) |
| [0171](0171-presentation-tiers-compact-vs-cockpit.md) | Presentation tiers (`Compact` vs `Cockpit` и три Top-Level окна) |
| [0205](0205-modeling-execute-separation-federation-hyperlane-adoption.md) | Modeling/Execute-разделение и выравнивание на платформенные пакеты |

---

## Резюме

Вместо дальнейшего развития собственной IDE-оболочки поверх связки `AvaloniaEdit` / `Monaco (WebView2)` / WPF (`CDP.GlassCockpit.Windows`) на `net10.0` принимается стратегическое направление:

1. Взять открытую IDE **`Zaneris/passenger`** (лицензия **MIT**, C# / Avalonia, `net11.0`, SDK `11.0.101`) в качестве **разовой стартовой базы** (шасси редактора, отладчика, профайлера и UI-слоя Avalonia) с последующим самостоятельным курсом развития и явной атрибуцией **`Based on / Powered by Zaneris/passenger`** (с сохранением `LICENSE` и `THIRD_PARTY_NOTICES.md`).
2. Заменить текущую оболочку `CascadeIDE` этим форком (не создавать две параллельно поддерживаемые IDE), перенести поверх шасси `Passenger` уже выделенные модули (`CascadeIDE.GlassCore`, `Cdp.Core`, `AgentNotes.Core`, `HybridCodebaseIndex.Core`, `IntercomWire.Core`, `DotNetBuildTest.Core`, `DotnetDebug.Core`) и наши эргономические механизмы.
3. Выровнять целевой стек `Cascade` / платформенных сборок на **`net11.0`**.

---

## Контекст

1. **Итоги диалога по `Zaneris/passenger#2878` (2026-12-09):**
   - Апстрим `Passenger` принял часть идеи о заметной обратной связи в статус-баре (передано в `#1411`), но осознанно отклонил (`NOT_PLANNED`) блокировку перестройки раскладки (`GND / In-Air`) и проектные раскладки репозитория (`#2894` движется к единой раскладке пользователя везде).
   - Продуктовая философия апстрима ориентирована на классический привычный UX, поэтому наши специфические механики кабины логично развивать в собственном форке, оставаясь при этом в дружеском контакте с апстримом и при желании помогая ему патчами в рамках его парадигмы.
2. **Аудит базы `Zaneris/passenger` (проверено 2026-12-09):**
   - **Лицензия:** MIT — совместима с форком, переименованием и дальнейшим развитием при сохранении уведомлений об авторстве.
   - **Стек и инженерия:** `net11.0` (`global.json` SDK `11.0.101`), Avalonia без WebView2/Monaco, настроенный бюджет GC для плавного скролла (`System.GC.Gen0MaxBudget = 4194304`), нативный Roslyn-редактор (`Passenger.Editor`, `Passenger.Text`), встроенный отладчик с Hot Reload (`Passenger.Debugger*`, `Passenger.Dap`), CPU/memory профайлер (`Passenger.Profiler`), XAML/UI превью, `Passenger.Vcs`, `Passenger.Terminal`, готовые контуры MCP и агентов (`src/Passenger.App/Mcp`, `src/Passenger.App/Agents`), докинг `DockHost` на 6 фиксированных якорях `ToolAnchor` + `FloatWindow`.
   - **Готовность со стороны `CascadeIDE`:** ядро кокпита и агентные подсистемы уже отслоены от UI `MainWindow` в независимые сборки (`CascadeIDE.GlassCore`, `Cdp.Core`, `AgentNotes.Core`, `HybridCodebaseIndex.Core`, `IntercomWire.Core`), а три роли внимания (`P | F | M`) уже обкатаны как три отдельных Top-Level окна.

---

## Решение (направление)

### 1. Разделение ролей: «шасси `Passenger` + приборы `Cascade`»

- **От `Passenger` берём как фундамент:** нативный Roslyn-редактор (`Passenger.Editor`, `Passenger.Text`, `Passenger.Languages`, `Passenger.Lsp`), отладчик и Hot Reload, профайлер, тесты (`Passenger.TestFrames` / `TestHits`), XAML-тулинг, `Vcs` и `Terminal`.
- **Поверх переносим / встраиваем наш слой:**
  - **Рама и режимы кабины:** `GND / In-Air` (фиксация раскладки и отключение случайного `Drag & Drop` во время работы), явный 3-уровневый каскад раскладок (`Default (Cold Start) < Project Layout < User Layout`), `Attention Zones` и три Top-Level окна (`P | F | M`).
  - **Сигналы (`Dark Cockpit`):** иерархия оповещений и статус-бара (с подавлением дублей при открытом окне и спокойным возвратом в норму).
  - **Агентный и командный стек:** интеграция `CascadeIDE.GlassCore`, `Cdp.Core` (`cdp-mcp`), `HybridCodebaseIndex.Core`, `AgentNotes.Core`, `IntercomWire.Core` и стыковка с `src/Passenger.App/Mcp` и `src/Passenger.App/Agents`.

### 2. Форк как стартовая база (без вечного мержа с апстримом)

- Форк рассматривается как **разовая стартовая точка**, которая заменяет старую оболочку `CascadeIDE` (либо `Cascade` перестраивается на нём с пометкой `Powered by Zaneris/passenger`).
- Мы не накладываем на себя обязательство бесконечно мержить будущие крупные релизы апстрима после внедрения `P | F | M` и `GlassCore`; при необходимости точечные фиксы апстрима (например, по редактору/отладчику) переносятся выборочно.
- Вклад обратно в `Zaneris/passenger` остаётся открытым для изменений, соответствующих парадигме самого апстрима (например, заметный статус-бар в `#1411` или исправления багов).

### 3. Переход на `net11.0` и учёт ограничений сборки

- Целевой фреймворк переносимых библиотек выравнивается на `net11.0`.
- В `Passenger` под `src/` действуют строгие анализаторы (`Passenger.Analyzers`, `BannedSymbols.txt`, `TreatWarningsAsErrors=true`, `packages.lock.json`). Наши существующие ядра (`GlassCore`, `Cdp.Core`, `HybridCodebaseIndex.Core` и т.д.) подключаются как внешние проекты/пакеты либо последовательно приводятся в соответствие этим правилам.

---

## Последствия

- Уходит зависимость `Cascade` от `WebView2` / `Monaco` и Windows-only `WPF` (`CDP.GlassCockpit.Windows`) — открывается полноценная кроссплатформенность на Avalonia.
- Редактор, отладчик с Hot Reload и профайлер перестают быть узким местом, которое нужно писать с нуля.
- Перед началом переноса кода требуется отдельный проход разведки стыков в форке `Passenger`: `src/Passenger.App/Docking`, `MainWindow` / `PassengerApp` и `src/Passenger.App/Mcp` + `Agents`.

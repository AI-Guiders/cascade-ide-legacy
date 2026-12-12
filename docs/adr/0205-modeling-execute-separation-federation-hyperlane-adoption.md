# ADR 0205: Modeling/Execute-разделение — переход CIDE на гиперлейны Federation

**Статус:** Proposed  
**Дата:** 2026-10-22  
**Авторство:** co-design оператор + агент (разведка в сессии OpenCode, 2026-10-22)

## Связанные ADR

| ADR | Роль |
|-----|------|
| [0100](0100-project-constitution.md) | Конституция CIDE: ADR-first, паритет человек-агент |
| [0166](0166-agent-centric-harness-model-comfort-and-pay-per-token-economics.md) | Agent-centric harness; co-design «ничего о нас без нас» |
| [0128](0128-intercom-attachment-anchors-and-code-references.md) / [0131](0131-editor-slash-select-code-by-bracket-reference.md) | Bracket-грамматика — C#-парсер сегодня |
| [0072](0072-chat-topic-cards-intent-melody-keyboard-contract.md) / [0109](0109-declarative-parametric-melody-catalog-toml-and-code-binders.md) | Melody / intent catalog — C# сегодня |
| [0045](0045-agent-chat-persistence-event-log-and-projections.md) / [0116](0116-intercom-session-tree-and-agent-message-steering.md) | Сессионный граф — C# сегодня |
| [0018](0018-ide-commands-canonical-xml-documentation.md) / [0030](0030-command-ids-hotkeys-and-ui-registry-layers.md) | Реестр команд / command_id |
| [0036](0036-cds-channel-compositor-surface-pipeline.md) / [0094](0094-ingestion-bus-afdx-analogy-and-threading-channels.md) / [0097](0097-cockpit-compute-units-transport-to-channel-dto.md) / [0099](0099-ide-databus-typed-events-and-projections.md) | Каналы / DataBus / CCU |
| [0060](0060-keyboard-chord-stack-fms-tactical-strategic.md) / [0169](0169-keymap-contributions-and-pluggable-input-schemes.md) | Клавиатурные chord'ы |

### Вне репо (Federation)

| Документ | Роль |
|----------|------|
| [GUIDERS-FEDERATION-CONSTITUTION.md](https://github.com/AI-Guiders/guiders-platform/blob/main/docs/GUIDERS-FEDERATION-CONSTITUTION.md) | Конституция федерации: планеты, гиперлейны, prime protocol |
| [GUIDERS-ADR-0006](https://github.com/AI-Guiders/guiders-platform/blob/main/docs/adr/GUIDERS-ADR-0006-confederation-charter.md) | Confederation charter (норматив) |
| [GUIDERS-ADR-0009](https://github.com/AI-Guiders/guiders-platform/blob/main/docs/adr/GUIDERS-ADR-0009-command-surface-pattern.md) | Catalog · Registry · Command · Surface |
| [GUIDERS-ADR-0021](https://github.com/AI-Guiders/guiders-platform/blob/main/docs/adr/GUIDERS-ADR-0021-notations-quarry-family.md) | Notations quarry family |
| `guiders-fsharp` (репо) | F# Modeling-слой: `AIGuiders.Platform.Modeling.*` |

---

## Резюме

CIDE — единственная планета федерации **без** Modeling/Execute-разделения: моделирование (bracket-парсер, melody/intent-каталоги, сессионный граф, нотации) живёт в C#-исполнительном слое. dash-spec и cdp-mcp уже потребляют `AIGuiders.Platform.Modeling.*` (F#) — dash-spec как эталон (свои `DashSpec.Modeling.Parse` / `CodeCenter` поверх платформенных пакетов).

Предлагается: принять план перехода CIDE на Modeling-гиперлейны по процедуре конституции федерации (adopt → native adapter → conformance → продуктовый ADR), с **мораторием на новые C#-парсеры/грамматики** до решения по их гиперлейну.

---

## Контекст

### Разведка (2026-10-22, проверено по репо)

| Планета | Потребляет `AIGuiders.Platform.Modeling.*` | Как |
|---------|-------------------------------------------|-----|
| dash-spec | да | F#-проекты `DashSpec.Modeling.Parse`, `DashSpec.CodeCenter`, `DashSpec.Modeling.Language.Adapters.DashSpec` + C# Host/Surface |
| cdp-mcp | да | пины Modeling-пакетов; `cdp_ide_session_scene` = «Federation IDE session graph (**Modeling.Ide.Session** SSOT)» |
| **cascade-ide** | **нет** | ни одного `.fsproj`, ни одной ссылки на Modeling.* |

### Предварительная карта кандидатов (уточняется аудитом P0)

| C# в CIDE сегодня | Готовый гиперлейн (`guiders-fsharp/src/`) |
|-------------------|------------------------------------------|
| `BracketCodeReferenceParser` (0128/0131) | `Modeling.Notations.Bracket` |
| `MelodyInterpreter`, `IntentMelodyCatalog`, `IntentCatalogLoader` (0072/0109) | `Modeling.Gdl.Command.Melody`, `Modeling.CommandPlane` |
| Сессионный граф / topics (0045/0116) | `Modeling.Ide.Session` (+ `Ports.DotNet`, `Ports.Workspace`) |
| `IdeCommandRegistry` / каталог команд (0018/0030) | `Modeling.CommandPlane` (catalog sources), `Execution.Routing` |
| Каналы / DataBus / CCU (0036/0094/0097/0099) | `Modeling.Cockpit.*` (Channels, DataBus, Ids, Rules, Composition) |
| Chord-стек (0060/0169) | `Modeling.Notations.Keyboard` |

Точность соответствия — предмет аудита; таблица фиксирует направление, а не готовый план миграции.

### Конституция федерации — применимое

- **Процедура присоединения:** adopt hyperlane → native adapter → conformance → документировать wiring в продуктовом ADR со ссылками на платформенные (не форк семантики молча).
- **Prime protocol:** не поднимать домен планеты в платформу «потому что используется дважды» без Core extraction ADR; semver на публичных контрактах; второй потребитель до «stable».
- **Планеты — не SSOT федерации:** живой код CIDE — informative; норматив — IR/схемы/conformance.

---

## Решение (направление)

1. **Принять Modeling/Execute-разделение как цель CIDE** — parity с dash-spec и cdp-mcp: моделирование (парсеры, грамматики, доменные модели, сессионный граф) — в F# Modeling-слое (пин платформенных пакетов или свои `CascadeIDE.Modeling.*` поверх); исполнение (registry host, обработчики команд, UI, IO) — остаётся C#.
2. **Порядок работ:**
   - **P0 — аудит-карта:** полный реестр мест моделирования в C#-слое CIDE; для каждого — вердикт «пиновать готовый гиперлейн» / «адаптер» / «выносить своё» / «оставить (обоснование)».
   - **P1 — пин зрелых гиперлейнов** (semver-пины, без смены поведения).
   - **P2 — адаптеры** (C#-исполнение поверх F#-моделей, по образцу dash-spec).
   - **P3 — вынос своего** (если аудит найдёт домены, которых нет в платформе — через Core extraction ADR, не молча).
   - **Conformance** по чартеру (GUIDERS-ADR-0006).
3. **Мораторий:** новые парсеры/грамматики в C#-слое CIDE **не заводятся** до решения по их гиперлейну. Затронуто немедленно: расширение `@intent`-грамматики в `CitizenIntentEfferent` (share-ветки `@intent share with operator …`) — отложено до решения, куда едет интент-парсинг (`Modeling.Gdl.Command.*` / `Notations.Command`).
4. **Документирование:** wiring каждого пина/адаптера — в этом ADR (история) и при необходимости в отдельных; ссылки на платформенные ADR обязательны.

---

## Non-goals

- **Не** переписывать CIDE на F#: исполнение и UI остаются C#; F# — слой моделей.
- **Не** поднимать домены CIDE (Intercom-специфика, Glass-хром) в платформу без Core extraction ADR.
- **Не** блокировать UI-полиш на переходе: фичи без нового парсинга могут идти параллельно; всё, что рождает новую грамматику/парсер, — через Modeling-решение.
- **Не** менять wire-форматы до conformance-векторов (semver-дисциплина).

---

## Последствия

### Положительные

- Единая семантика нотаций между планетами (bracket/melody/command — один IR).
- CIDE получает готовые F#-модели вместо ручных C#-парсеров (меньше дрейфа, тесты платформы переиспользуются).
- Сессионный граф CIDE стыкуется с `Modeling.Ide.Session` — уже потребляемым cdp-mcp (общий SSOT контура).

### Отрицательные / риски

- Двойное поддержание на переходе (C#-парсер + F#-гиперлейн) до выката адаптеров.
- Semver-риски платформенных пакетов; пины фиксировать явно.
- Возможный конфликт SSOT сессии: текущий event-log (0045) vs `Modeling.Ide.Session` — решить в P0-аудите до пина.

---

## Открытые вопросы

1. Какие Modeling-пакеты уже semver-stable (второй потребитель есть), а какие — draft? (проверка по NuGet / adoption report)
2. `Modeling.Ide.Session` vs event-log 0045: дополнение или замена? Граница SSOT.
3. Порядок P1: что пиновать первым (предварительно: Notations.Bracket — самый зрелый контракт с полными тестами).
4. Влияние на время запуска CIDE (F#-сборки в граф зависимостей).
5. Куда едет `@intent`-грамматика citizen-контура: `Modeling.Gdl.Command` или отдельный peel?

---

## История

| Дата | Изменение |
|------|-----------|
| 2026-10-22 | Proposed: разведка экосистемы (конституция федерации, карта потребителей Modeling, кандидаты выноса); план P0–P3; мораторий на новые C#-парсеры. |

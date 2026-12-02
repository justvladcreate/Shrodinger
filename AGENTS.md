# AGENTS.md — Shrodinger

## Репозиторий сейчас
- Unity **6000.4.6f1**, 2D + URP 17.4 (`Assets/Settings/Renderer2D.asset`), UI Toolkit, Input System 1.19.
- Реализованы 9 экранов, 3 уровня, механика клона, наблюдатель, поле запутанности, нажимная плита/дверь, диалоги-туториал и редактор уровней. Есть 14 PlayMode-тестов в `Assets/Tests/PlayMode/`; последний прогон — 14/14 passed.
- Вся игра стартует из `Assets/Scenes/SampleScene.unity` (ортокамера + Global Light 2D), но игровые объекты, уровни и UI создаются в рантайме из `GameBootstrap`. Сцена почти пустая — это нормально.
- Уровни — данные `LevelRepository`/`LevelDefaults`; редактор сохраняет их в `Assets/Resources/Levels/levels.json` (в Editor), в билде — в `Application.persistentDataPath`.
- `SampleScene` — единственная сцена в Build Settings; `TestScene` не в Build Settings и не является рабочей.
- Открывать проект только редактором **6000.4.6f1**: `C:\Program Files\Unity\Hub\Editor\6000.4.6f1\Editor\Unity.exe`. Рядом стоит 6000.4.0f1 — не использовать: проект уже сохранён в 6000.4.6f1, другая версия создаст лишние изменения.
- Ветка `main`, remote `origin` = GitHub. `Library/`, `Logs/`, `UserSettings/`, `Temp/`, `*.sln`, `*.csproj` генерируются и не коммитятся.

## Границы задачи
Сначала экраны, затем механика. Новые механики/ассеты добавлять только по запросу; не расширять игру «на всякий случай».

Экраны (UI Toolkit, не uGUI):
1. Меню
2. Игра/HUD
3. Пауза
4. Проигрыш
5. Переход на следующий уровень
6. Выбор уровня из меню
7. Диалог-туториал
8. Редактор уровней
9. Настройки звука, доступны из главного меню и паузы

- Переходы: меню -> выбор уровня -> игра; игра -> пауза; игра -> проигрыш; завершение уровня -> экран перехода -> следующий уровень.
- UI: крупный читаемый шрифт, мало текста, максимум понятности. Стиль игры не утверждён: делать переиспользуемые пресеты/шаблоны, не финальный арт.
- Типографику и палитру держать в общем ThemeStyleSheet в `Assets/UI/Common/`, а не хардкодить в каждом экране. Референс 1920x1080 (дефолт проекта), PanelSettings — Scale With Screen Size.

## Механика: «Закон Шрёдингера»
- Управляемый персонаж ходит по уровню.
- При касании стены в тот же момент: создать клон в текущей позиции персонажа, передать управление клону, оригинал оставить на месте.
- Оригинал после этого не двигается: отключить у него ввод и обнулить скорость/физику. Клон игнорирует столкновения со стенами и проходит сквозь них.
- Одновременно существует одна пара тел. После схлопывания выжившее тело становится обычным персонажем и может снова распасться у внутренней стены. Периметр удерживает оба тела и не создаёт клона.
- Стены — основное условие передачи управления. Не добавлять другие триггеры без запроса.
- Если клон выходит за `Room`, он удаляется, показывается toast «Этот клон покинул границы вселенной этой реальности», управление возвращается предыдущему телу.
- Наблюдатель патрулирует A→B, видит игроков в конусе и через стены не видит. При обнаружении остаётся только замеченный игрок, остальные удаляются.
- Поле запутанности оставляет активное тело и схлопывает пару; кнопка выключает все поля. Плита открывает дверь; дверь не считается стеной и не создаёт клона.
- Диалоги-туториал хранятся в `LevelDefinition.Dialogs` и триггерятся зонами. Необязательное поле `Portrait` указывает на текстуру из `Resources/Portraits`.

## Разделение ответственности
- UI и gameplay не смешивать: UI-контроллеры не спавнят клона и не трогают физику; gameplay не ссылается на UXML/USS. Связь — через события `GameUI` (`PlayRequested`, `LevelRequested`, `PauseRequested` и т.п.).
- `Assets/Core/` — `GamePhase`, `LevelDefinition`, `LevelRepository`/`LevelDefaults`, `ObserverDefinition`, `DialogDefinition`.
- `Assets/Gameplay/` — `GameBootstrap` (состояния/навигация), `Player/`, `Level/` (стены, цели, двери, плиты, поля, наблюдатели, диалоговые триггеры, тайлы).
- `Assets/UI/` — `GameUI`, `ScreenBase`, `Screens/<Screen>/` с C#-контроллером и `Resources/Screen_<Screen>.uxml/.uss`. Общие стили — `Assets/UI/Common/Resources/Theme.tss`, шрифт — `Assets/UI/Common/Resources/Fonts/`.
- `Assets/Audio/AudioManager.cs` — музыка/UI/игровые звуки. Аудио лежит в `Assets/Music/Resources/` и `Assets/Sounds/Resources/`, загружается по имени через `Resources.Load<AudioClip>`.
- Не создавать отдельную сцену под каждый экран или уровень: меню/пауза/проигрыш/выбор/переход/диалог/редактор — UI Toolkit-панели, уровни — данные `LevelRepository`, пересоздаются в рантайме.
- Тайлы уровней — `Assets/Art/SciFiDungeon/Resources/SciFiDungeon/SciFiDungeon.png`; новые уровни строить через существующие спрайты `Floor_Panel`, `Wall_Top`, `Amber_*`, `Red_*` из `LevelRuntime`.
- Редактор: `EditorScreen` + `EditorScreen.uxml`; объекты двигаются мышью, размер — уголком, порядок/имя/удаление уровней — в левой панели, сохранение — `Сохранить`. Не ломать JSON-формат `LevelDatabase`.

## Unity-правила
- Только UI Toolkit. `com.unity.ugui` в manifest — шаблонная зависимость; Canvas/uGUI/TextMeshPro не использовать.
- Только новый Input System (`activeInputHandler: 1`). `Input.GetAxis`/`Input.GetKey` выбросят исключение. Игровые действия — `Assets/Input/Resources/ShrodingerControls.inputactions` (`Gameplay/Move`, `Pause`, `Restart`); `GameInput` имеет кодовый fallback, но новые клавиши добавляй в asset.
- `GameBootstrap` создаётся автоматически через `RuntimeInitializeOnLoadMethod`; не добавляй его в сцену вручную. `GameUI` сам создаёт `UIDocument` и `PanelSettings` в рантайме.
- UXML/USS загружаются по именам через `Resources.Load`; имена `Screen_*`, `Theme`, `Root`, `Fonts/NotoSans-Regular` должны оставаться уникальными. Переименование — только вместе с `GameUI`.
- Физика — 2D (`Rigidbody2D`, `Collider2D`); 3D-физику не использовать. Активный персонаж — solid collider, клон — trigger collider; оригинал после передачи управления отключает физику.
- Камера не должна снапиться при появлении клона: `CameraFollow.SetTarget(..., snap:false)`; snap только на старте уровня. Иначе экран дёргается.
- Не удалять `Assets/Art`, `Assets/Music`, `Assets/Sounds` при обновлении из main: над проектом работает второй человек.
- URP 2D уже настроен и назначен во всех Quality. `Assets/Settings/*` не перемещать и не переназначать без необходимости.
- Serialization Mode = Force Text. Для каждого ассета обязателен `.meta`; не удалять и не пересоздавать существующие `.meta`.
- Сцены/prefab'ы создавать через Unity Editor или Editor-скрипт. UXML/USS — текстовые ассеты, их можно писать напрямую, но проверять импорт. YAML править только точечно, сохраняя GUID/fileID.
- Не запускать `dotnet build`/`dotnet test`: `Shrodinger.sln` — пустая заглушка без проектов, сборка и тесты только через Unity. Runtime-код — в `Assets/Shrodinger.Runtime.asmdef`, тесты — в отдельном asmdef.

## Проверка
- Проверять в Unity Editor. На одно завершённое изменение — **один** прогон проверки; не гонять тесты повторно.
- PlayMode-тесты (один запуск):
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.4.6f1\Editor\Unity.exe" -batchmode -projectPath "C:\Users\1\Documents\Общие\Проекты\Unity\Shrodinger" -runTests -testPlatform PlayMode -testResults "Logs/playmode-results.xml" -logFile "Logs/agent-test.log"
```
- Тесты покрывают: 8 экранов, аудио, редактор, клона/заморозку, наблюдателя, поле, плиту/дверь, границы, диалоги, JSON-раундтрип и переход уровней.
- Минимальный ручной сценарий: меню -> выбор уровня -> диалоги -> касание стены -> наблюдатель/поле -> пауза -> проигрыш -> переход.
- Логи: `Logs/agent-test.log`, `Logs/playmode-results.xml`, `%LOCALAPPDATA%\Unity\Editor\Editor.log`.

## Git
- Перед началом работы — `git pull` из `origin/main`: над проектом работает второй человек; не перезаписывать чужие ассеты и правки.
- После успешной проверки — коммит и push в `origin/main`.
- Перед коммитом проверять `git status` и стейджить только файлы своей задачи. Чужие незакоммиченные изменения (например, настройки URP) не откатывать и не добавлять в коммит.
- `.meta` коммитить вместе с ассетом; сгенерированные `Library/`, `Logs/`, `UserSettings/`, `*.sln`, `*.csproj` — нет.

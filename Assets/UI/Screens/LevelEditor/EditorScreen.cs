using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Shrodinger
{
    public sealed class EditorScreen : ScreenBase
    {
        private float CanvasWidth => Mathf.Max(1f, canvas.contentRect.width);
        private float CanvasHeight => Mathf.Max(1f, canvas.contentRect.height);

        private enum Tool
        {
            Select,
            Start,
            Wall,
            Goal,
            Hazard,
            Observer,
            Field,
            Switch,
            Plate,
            Door,
            Dialog
        }

        private sealed class Item
        {
            public Tool Kind;
            public int Index;
            public Rect Rect;
            public ObserverDefinition Observer;
            public DialogDefinition Dialog;
            public bool Unplaced;
        }

        private sealed class Snapshot
        {
            public List<LevelDefinition> Levels;
            public LevelDefinition Working;
            public int SelectedIndex;
            public Tool? SelectedKind;
            public int SelectedItemIndex;
        }

        private const int HistoryLimit = 100;

        private readonly Action<int> onPlaytest;
        private readonly Action onMenu;
        private readonly VisualElement canvas;
        private readonly VisualElement levelList;
        private readonly VisualElement toolContainer;
        private readonly TextField nameField;
        private readonly Label status;
        private readonly Label selectedTitle;
        private readonly FloatField xField;
        private readonly FloatField yField;
        private readonly FloatField wField;
        private readonly FloatField hField;
        private readonly FloatField roomWField;
        private readonly FloatField roomHField;
        private readonly FloatField observerRangeField;
        private readonly FloatField observerAngleField;
        private readonly FloatField observerSpeedField;
        private readonly FloatField observerBxField;
        private readonly FloatField observerByField;
        private readonly TextField dialogSpeakerField;
        private readonly DropdownField dialogPortraitField;
        private readonly TextField dialogTextField;
        private readonly VisualElement dialogEditorModal;
        private readonly TextField dialogEditorSpeaker;
        private readonly DropdownField dialogEditorPortrait;
        private readonly TextField dialogEditorText;
        private readonly Button dialogEditButton;
        private readonly DropdownField plateLinkField;

        private readonly List<Item> items = new List<Item>();
        private readonly Dictionary<Item, VisualElement> itemViews = new Dictionary<Item, VisualElement>();
        private readonly List<Snapshot> undoStack = new List<Snapshot>();
        private readonly List<Snapshot> redoStack = new List<Snapshot>();

        private LevelDefinition working;
        private int selectedIndex;
        private Item selected;
        private Tool tool = Tool.Select;
        private bool updatingFields;
        private Item dragItem;
        private Item resizeItem;
        private Vector2 dragStartWorld;
        private Rect dragStartRect;
        private Vector2 dragStartA;
        private Vector2 dragStartB;
        private Vector2 dragStartStart;
        private Vector2 resizeStartCanvas;
        private bool dragHistoryPushed;
        private bool restoring;
        private Item dialogEditorItem;
        private bool hasClipboard;
        private Tool clipboardKind;
        private Rect clipboardRect;
        private bool clipboardUnplaced;
        private int clipboardPlateLink;
        private ObserverDefinition clipboardObserver;
        private DialogDefinition clipboardDialog;

        public EditorScreen(
            VisualTreeAsset asset,
            Action onBack,
            Action<int> onPlaytest,
            Action onMenu) : base(asset)
        {
            this.onPlaytest = onPlaytest;
            this.onMenu = onMenu;

            canvas = Root.Q<VisualElement>("editor-canvas");
            levelList = Root.Q<VisualElement>("editor-level-list");
            toolContainer = Root.Q<VisualElement>("editor-tools");
            nameField = Root.Q<TextField>("editor-name");
            status = Root.Q<Label>("editor-status");
            selectedTitle = Root.Q<Label>("editor-selected-title");
            xField = Root.Q<FloatField>("editor-x");
            yField = Root.Q<FloatField>("editor-y");
            wField = Root.Q<FloatField>("editor-w");
            hField = Root.Q<FloatField>("editor-h");
            roomWField = Root.Q<FloatField>("editor-room-w");
            roomHField = Root.Q<FloatField>("editor-room-h");
            observerRangeField = Root.Q<FloatField>("editor-observer-range");
            observerAngleField = Root.Q<FloatField>("editor-observer-angle");
            observerSpeedField = Root.Q<FloatField>("editor-observer-speed");
            observerBxField = Root.Q<FloatField>("editor-observer-bx");
            observerByField = Root.Q<FloatField>("editor-observer-by");
            dialogSpeakerField = Root.Q<TextField>("editor-dialog-speaker");
            dialogPortraitField = Root.Q<DropdownField>("editor-dialog-portrait");
            dialogTextField = Root.Q<TextField>("editor-dialog-text");
            dialogEditorModal = Root.Q<VisualElement>("dialog-editor-modal");
            dialogEditorSpeaker = Root.Q<TextField>("dialog-editor-speaker");
            dialogEditorPortrait = Root.Q<DropdownField>("dialog-editor-portrait");
            dialogEditorText = Root.Q<TextField>("dialog-editor-text");
            dialogEditButton = Root.Q<Button>("editor-dialog-edit-button");
            plateLinkField = Root.Q<DropdownField>("editor-plate-link");

            if (dialogPortraitField != null)
            {
                dialogPortraitField.choices = new List<string> { "БИО", "ИДА" };
            }

            if (dialogTextField != null)
            {
                dialogTextField.multiline = true;
                dialogTextField.style.height = 90f;
            }

            if (dialogEditorPortrait != null)
            {
                dialogEditorPortrait.choices = new List<string> { "БИО", "ИДА" };
            }

            if (dialogEditorText != null)
            {
                dialogEditorText.multiline = true;
                dialogEditorText.style.height = 150f;
            }

            if (dialogEditorModal != null)
            {
                dialogEditorModal.style.display = DisplayStyle.None;
            }

            Bind("editor-back-button", onBack);
            Bind("editor-save-button", SaveLevels);
            Bind("editor-play-button", Playtest);
            Bind("editor-new-button", NewLevel);
            Bind("editor-duplicate-button", DuplicateLevel);
            Bind("editor-up-button", () => MoveLevel(-1));
            Bind("editor-down-button", () => MoveLevel(1));
            Bind("editor-delete-button", DeleteLevel);
            Bind("editor-delete-object-button", DeleteSelectedItem);
            Bind("editor-reset-hints-button", ResetHints);
            Bind("editor-dialog-edit-button", OpenDialogEditor);
            Bind("dialog-editor-save", SaveDialogEditor);
            Bind("dialog-editor-delete", DeleteDialogFromEditor);
            Bind("dialog-editor-cancel", CloseDialogEditor);

            nameField?.RegisterValueChangedCallback(evt =>
            {
                if (working == null)
                {
                    return;
                }

                PushUndo();
                working.Name = evt.newValue;
                SetStatus("НЕ СОХРАНЕНО");
            });
            roomWField?.RegisterValueChangedCallback(_ => OnRoomChanged());
            roomHField?.RegisterValueChangedCallback(_ => OnRoomChanged());
            xField?.RegisterValueChangedCallback(_ => OnSelectedFieldChanged());
            yField?.RegisterValueChangedCallback(_ => OnSelectedFieldChanged());
            wField?.RegisterValueChangedCallback(_ => OnSelectedFieldChanged());
            hField?.RegisterValueChangedCallback(_ => OnSelectedFieldChanged());
            observerRangeField?.RegisterValueChangedCallback(_ => OnObserverFieldChanged());
            observerAngleField?.RegisterValueChangedCallback(_ => OnObserverFieldChanged());
            observerSpeedField?.RegisterValueChangedCallback(_ => OnObserverFieldChanged());
            observerBxField?.RegisterValueChangedCallback(_ => OnObserverFieldChanged());
            observerByField?.RegisterValueChangedCallback(_ => OnObserverFieldChanged());
            dialogSpeakerField?.RegisterValueChangedCallback(_ => OnDialogChanged());
            dialogPortraitField?.RegisterValueChangedCallback(_ => OnDialogChanged());
            dialogTextField?.RegisterValueChangedCallback(_ => OnDialogChanged());
            plateLinkField?.RegisterValueChangedCallback(_ => OnPlateLinkChanged());

            Root.focusable = true;
            Root.RegisterCallback<KeyDownEvent>(OnEditorKeyDown, TrickleDown.TrickleDown);

            canvas?.RegisterCallback<PointerDownEvent>(OnCanvasPointerDown);
            canvas?.RegisterCallback<PointerMoveEvent>(OnCanvasPointerMove);
            canvas?.RegisterCallback<PointerUpEvent>(OnCanvasPointerUp);

            canvas.RegisterCallback<GeometryChangedEvent>(evt =>
            {
                if (evt.newRect.size != evt.oldRect.size && evt.newRect.width > 0f)
                    RebuildCanvas();
            });
            var screen = Root.Q("screen-editor");
            void SelectPane(string pane)
            {
                foreach (var name in new[] { "tools", "map", "properties" })
                    screen.EnableInClassList("show-" + name, pane == name);
            }
            SelectPane("map");
            Bind("tab-tools", () => SelectPane("tools"));
            Bind("tab-map", () => SelectPane("map"));
            Bind("tab-properties", () => SelectPane("properties"));
            BuildTools();
        }

        public override void Show()
        {
            if (LevelRepository.Count == 0)
            {
                LevelRepository.ResetToDefaults();
            }

            selectedIndex = Mathf.Clamp(selectedIndex, 0, LevelRepository.Count - 1);
            working = LevelRepository.Get(selectedIndex).Clone();
            working.EnsureCollections();
            nameField?.SetValueWithoutNotify(working.Name);
            RebuildLevelList();
            RebuildCanvas();
            RefreshFields();
            base.Show();
            Root.Focus();
        }

        public int DialogCountForTests => working?.Dialogs?.Length ?? 0;

        public void AddDialogForTests(Vector2 world)
        {
            AddItemAt(Tool.Dialog, world);
        }

        public void UndoForTests()
        {
            Undo();
        }

        public void RedoForTests()
        {
            Redo();
        }

        public void CopySelectedForTests()
        {
            CopySelected();
        }

        public void PasteForTests()
        {
            PasteClipboard();
        }

        public void SelectLevel(int index)
        {
            CommitWorking();
            selectedIndex = Mathf.Clamp(index, 0, LevelRepository.Count - 1);
            working = LevelRepository.Get(selectedIndex).Clone();
            working.EnsureCollections();
            selected = null;
            nameField?.SetValueWithoutNotify(working.Name);
            RebuildLevelList();
            RebuildCanvas();
            RefreshFields();
            SetStatus(string.Empty);
        }

        private void BuildTools()
        {
            if (toolContainer == null)
            {
                return;
            }

            toolContainer.Clear();
            AddTool("ВЫБОР", Tool.Select);
            AddTool("СТАРТ", Tool.Start);
            AddTool("СТЕНА", Tool.Wall);
            AddTool("ЦЕЛЬ", Tool.Goal);
            AddTool("ОПАСНО", Tool.Hazard);
            AddTool("ПАТРУЛЬ", Tool.Observer);
            AddTool("ПОЛЕ", Tool.Field);
            AddTool("ПЛИТА", Tool.Plate);
            AddTool("ДВЕРЬ", Tool.Door);
            AddTool("ДИАЛОГ", Tool.Dialog);
        }

        private void AddTool(string label, Tool value)
        {
            var button = new Button(() =>
            {
                tool = value;
                foreach (var item in toolContainer.Children())
                    item.EnableInClassList("button--primary", Equals(item.userData, value));
                var screen = Root.Q("screen-editor");
                screen.RemoveFromClassList("show-tools");
                screen.RemoveFromClassList("show-properties");
                screen.AddToClassList("show-map");
                SetStatus($"ИНСТРУМЕНТ: {label}");
            })
            {
                text = label
            };
            button.AddToClassList("button");
            button.AddToClassList("editor__tool");
            button.userData = value;
            button.EnableInClassList("button--primary", tool == value);
            toolContainer.Add(button);
        }

        private void RebuildLevelList()
        {
            if (levelList == null)
            {
                return;
            }

            levelList.Clear();
            for (var i = 0; i < LevelRepository.Count; i++)
            {
                var index = i;
                var button = new Button(() => SelectLevel(index))
                {
                    text = $"{i + 1:00}  {LevelRepository.Get(i).Name}"
                };
                button.AddToClassList("button");
                button.AddToClassList("editor__level-entry");
                if (i == selectedIndex)
                {
                    button.AddToClassList("button--primary");
                }

                levelList.Add(button);
            }
        }

        private void RebuildCanvas()
        {
            if (canvas == null || working == null)
            {
                return;
            }

            var selectedKind = selected?.Kind;
            var selectedItemIndex = selected?.Index;
            selected = null;

            canvas.Clear();
            items.Clear();
            itemViews.Clear();

            var roomView = new VisualElement();
            roomView.AddToClassList("editor__room");
            canvas.Add(roomView);
            roomView.pickingMode = PickingMode.Ignore;

            var offset = Offset;
            var scale = Scale;
            roomView.style.left = offset.x;
            roomView.style.top = offset.y;
            roomView.style.width = working.Room.width * scale;
            roomView.style.height = working.Room.height * scale;

            CreateGrid(offset, scale);

            for (var i = 0; i < working.Walls.Length; i++)
            {
                AddRectItem(Tool.Wall, i, working.Walls[i]);
            }

            AddRectItem(Tool.Goal, 0, working.Goal);

            for (var i = 0; i < working.Hazards.Length; i++)
            {
                AddRectItem(Tool.Hazard, i, working.Hazards[i]);
            }

            for (var i = 0; i < working.EntanglementFields.Length; i++)
            {
                AddRectItem(Tool.Field, i, working.EntanglementFields[i]);
            }

            for (var i = 0; i < working.EntanglementSwitches.Length; i++)
            {
                AddRectItem(Tool.Switch, i, working.EntanglementSwitches[i]);
            }

            for (var i = 0; i < working.PressurePlates.Length; i++)
            {
                AddRectItem(Tool.Plate, i, working.PressurePlates[i]);
            }

            for (var i = 0; i < working.Doors.Length; i++)
            {
                AddRectItem(Tool.Door, i, working.Doors[i]);
            }

            for (var i = 0; i < working.Observers.Length; i++)
            {
                AddObserverItem(i, working.Observers[i]);
            }

            for (var i = 0; i < working.Dialogs.Length; i++)
            {
                AddDialogItem(i, working.Dialogs[i]);
            }

            AddStartItem();

            if (selectedKind.HasValue)
            {
                selected = items.FirstOrDefault(candidate => candidate.Kind == selectedKind.Value && candidate.Index == selectedItemIndex);
                if (selected != null && itemViews.TryGetValue(selected, out var view))
                {
                    view.AddToClassList("editor__object--selected");
                }
            }
        }

        private void CreateGrid(Vector2 offset, float scale)
        {
            for (var x = Mathf.Ceil(working.Room.xMin); x <= working.Room.xMax; x += 1f)
            {
                var line = new VisualElement();
                line.AddToClassList("editor__grid");
                line.pickingMode = PickingMode.Ignore;
                line.style.left = offset.x + (x - working.Room.xMin) * scale;
                line.style.top = offset.y;
                line.style.width = 1f;
                line.style.height = working.Room.height * scale;
                canvas.Add(line);
            }

            for (var y = Mathf.Ceil(working.Room.yMin); y <= working.Room.yMax; y += 1f)
            {
                var line = new VisualElement();
                line.AddToClassList("editor__grid");
                line.pickingMode = PickingMode.Ignore;
                line.style.left = offset.x;
                line.style.top = offset.y + (working.Room.yMax - y) * scale;
                line.style.height = 1f;
                line.style.width = working.Room.width * scale;
                canvas.Add(line);
            }
        }

        private void AddRectItem(Tool kind, int index, Rect rect)
        {
            var item = new Item { Kind = kind, Index = index, Rect = rect };
            items.Add(item);
            var view = CreateRectView(item, RectClass(kind));
            itemViews[item] = view;
            canvas.Add(view);
        }

        private void AddStartItem()
        {
            var item = new Item
            {
                Kind = Tool.Start,
                Rect = new Rect(working.Start.x - 0.4f, working.Start.y - 0.4f, 0.8f, 0.8f)
            };
            items.Add(item);

            var view = new VisualElement();
            view.AddToClassList("editor__start");
            var p = WorldToCanvas(working.Start);
            view.style.left = p.x - 11f;
            view.style.top = p.y - 11f;
            view.style.width = 22f;
            view.style.height = 22f;
            view.RegisterCallback<PointerDownEvent>(evt => BeginDrag(item, evt));
            itemViews[item] = view;
            canvas.Add(view);
        }

        private void AddObserverItem(int index, ObserverDefinition observer)
        {
            var item = new Item { Kind = Tool.Observer, Index = index, Observer = observer };
            items.Add(item);

            var path = new VisualElement();
            path.AddToClassList("editor__path");
            path.pickingMode = PickingMode.Ignore;
            canvas.Add(path);

            var body = new VisualElement();
            body.AddToClassList("editor__observer");
            body.RegisterCallback<PointerDownEvent>(evt => BeginDrag(item, evt));
            canvas.Add(body);

            itemViews[item] = body;
            UpdateObserverPath(item);
        }

        private void AddDialogItem(int index, DialogDefinition dialog)
        {
            var placed = dialog.Trigger.width > 0f && dialog.Trigger.height > 0f;
            var rect = placed
                ? dialog.Trigger
                : new Rect(
                    working.Room.xMin + 0.5f + (index % 5) * 0.9f,
                    working.Room.yMin + 0.5f + (index / 5) * 0.9f,
                    0.8f,
                    0.8f);

            var item = new Item
            {
                Kind = Tool.Dialog,
                Index = index,
                Rect = rect,
                Dialog = dialog,
                Unplaced = !placed
            };
            items.Add(item);

            var view = CreateRectView(item, RectClass(Tool.Dialog));
            var label = new Label("ДИАЛОГ");
            label.AddToClassList("editor__dialog-label");
            label.pickingMode = PickingMode.Ignore;
            view.Add(label);
            view.EnableInClassList("editor__object--unplaced", item.Unplaced);
            itemViews[item] = view;
            canvas.Add(view);
        }

        private VisualElement CreateRectView(Item item, string kindClass)
        {
            var view = new VisualElement();
            view.AddToClassList("editor__object");
            view.AddToClassList(kindClass);
            ApplyRectStyle(view, item.Rect);
            view.RegisterCallback<PointerDownEvent>(evt => BeginDrag(item, evt));

            var handle = new VisualElement();
            handle.AddToClassList("editor__handle");
            handle.RegisterCallback<PointerDownEvent>(evt =>
            {
                Select(item);
                resizeItem = item;
                dragStartWorld = CanvasToWorld(ClampCanvasLocal(
                    evt.target == canvas ? (Vector2)evt.localPosition : canvas.WorldToLocal((Vector2)evt.position)));
                dragStartRect = item.Rect;
                resizeStartCanvas = WorldToCanvas(new Vector2(item.Rect.x + item.Rect.width, item.Rect.y));
                canvas.CapturePointer(evt.pointerId);
                evt.StopPropagation();
            });
            view.Add(handle);
            return view;
        }

        private void UpdateObserverPath(Item item)
        {
            if (!itemViews.TryGetValue(item, out var body))
            {
                return;
            }

            var a = WorldToCanvas(item.Observer.A);
            var b = WorldToCanvas(item.Observer.B);
            body.style.left = a.x - 11f;
            body.style.top = a.y - 11f;
            body.style.width = 22f;
            body.style.height = 22f;

            var path = canvas.Children().FirstOrDefault(element => element.ClassListContains("editor__path") && element.userData == item);
            if (path == null)
            {
                path = new VisualElement();
                path.AddToClassList("editor__path");
                path.pickingMode = PickingMode.Ignore;
                path.userData = item;
                canvas.Add(path);
            }

            var delta = b - a;
            path.style.left = a.x;
            path.style.top = a.y - 2f;
            path.style.width = delta.magnitude;
            path.style.height = 4f;
            path.style.rotate = new Rotate(new Angle(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, AngleUnit.Degree));
            path.style.transformOrigin = new TransformOrigin(0f, 0.5f);
        }

        private void BeginDrag(Item item, PointerDownEvent evt)
        {
            if (evt.button != 0)
            {
                return;
            }

            Select(item);
            dragItem = item;
            dragHistoryPushed = false;
            var local = evt.target == canvas
                ? (Vector2)evt.localPosition
                : canvas.WorldToLocal((Vector2)evt.position);
            dragStartWorld = CanvasToWorld(ClampCanvasLocal(local));
            dragStartRect = item.Rect;
            if (item.Kind == Tool.Observer)
            {
                dragStartA = item.Observer.A;
                dragStartB = item.Observer.B;
            }
            else if (item.Kind == Tool.Start)
            {
                dragStartStart = working.Start;
            }

            canvas.CapturePointer(evt.pointerId);
            evt.StopPropagation();
        }

        private void OnCanvasPointerDown(PointerDownEvent evt)
        {
            if (evt.button != 0 || canvas == null)
            {
                return;
            }

            var local = evt.target == canvas
                ? (Vector2)evt.localPosition
                : canvas.WorldToLocal((Vector2)evt.position);
            local = ClampCanvasLocal(local);
            var world = CanvasToWorld(local);

            if (tool == Tool.Select)
            {
                Select(null);
                return;
            }

            AddItemAt(tool, world);
            evt.StopPropagation();
        }

        private void OnCanvasPointerMove(PointerMoveEvent evt)
        {
            if (dragItem == null && resizeItem == null)
            {
                return;
            }

            if (!dragHistoryPushed)
            {
                PushUndo();
                dragHistoryPushed = true;
            }

            var pointerLocal = evt.target == canvas
                ? (Vector2)evt.localPosition
                : canvas.WorldToLocal((Vector2)evt.position);
            var world = CanvasToWorld(ClampCanvasLocal(pointerLocal));
            if (resizeItem != null)
            {
                var rect = dragStartRect;
                rect.width = Mathf.Max(0.2f, dragStartRect.width + (pointerLocal.x - resizeStartCanvas.x) / Scale);
                rect.height = Mathf.Max(0.2f, dragStartRect.height + (pointerLocal.y - resizeStartCanvas.y) / Scale);
                resizeItem.Rect = rect;
                resizeItem.Unplaced = false;
                if (resizeItem.Kind == Tool.Dialog && itemViews.TryGetValue(resizeItem, out var resizeView))
                {
                    resizeView.RemoveFromClassList("editor__object--unplaced");
                }

                ApplyRectStyle(itemViews[resizeItem], rect);
                RefreshFields();
                return;
            }

            var move = world - dragStartWorld;
            if (dragItem.Kind == Tool.Observer)
            {
                dragItem.Observer.A = dragStartA + move;
                dragItem.Observer.B = dragStartB + move;
                UpdateObserverPath(dragItem);
            }
            else if (dragItem.Kind == Tool.Start)
            {
                working.Start = new Vector2(
                    Mathf.Clamp(dragStartStart.x + move.x, working.Room.xMin + 0.25f, working.Room.xMax - 0.25f),
                    Mathf.Clamp(dragStartStart.y + move.y, working.Room.yMin + 0.25f, working.Room.yMax - 0.25f));
                var view = itemViews[dragItem];
                var p = WorldToCanvas(working.Start);
                view.style.left = p.x - 11f;
                view.style.top = p.y - 11f;
            }
            else
            {
                dragItem.Rect = new Rect(dragStartRect.x + move.x, dragStartRect.y + move.y, dragStartRect.width, dragStartRect.height);
                dragItem.Unplaced = false;
                if (dragItem.Kind == Tool.Dialog && itemViews.TryGetValue(dragItem, out var dialogView))
                {
                    dialogView.RemoveFromClassList("editor__object--unplaced");
                }

                ApplyRectStyle(itemViews[dragItem], dragItem.Rect);
            }

            RefreshFields();
        }

        private void OnCanvasPointerUp(PointerUpEvent evt)
        {
            if (dragItem == null && resizeItem == null)
            {
                return;
            }

            dragItem = null;
            resizeItem = null;
            dragHistoryPushed = false;
            canvas.ReleasePointer(evt.pointerId);
            SyncItemToDefinition(selected);
            SetStatus("НЕ СОХРАНЕНО");
        }

        private void AddItemAt(Tool kind, Vector2 world)
        {
            PushUndo();
            switch (kind)
            {
                case Tool.Start:
                    working.Start = ClampToRoom(world);
                    RebuildCanvas();
                    return;
                case Tool.Wall:
                case Tool.Hazard:
                case Tool.Field:
                case Tool.Switch:
                case Tool.Plate:
                case Tool.Door:
                {
                    var size = kind == Tool.Wall ? new Vector2(2f, 0.6f) : new Vector2(1.2f, 0.8f);
                    if (kind == Tool.Field)
                    {
                        size = new Vector2(2f, 0.8f);
                    }

                    var rect = new Rect(world.x - size.x * 0.5f, world.y - size.y * 0.5f, size.x, size.y);
                    AppendRect(kind, rect);
                    var newIndex = Count(kind) - 1;
                    RebuildCanvas();
                    Select(items.Find(candidate => candidate.Kind == kind && candidate.Index == newIndex));
                    SetStatus("НЕ СОХРАНЕНО");
                    return;
                }
                case Tool.Observer:
                    AppendObserver(new ObserverDefinition
                    {
                        A = world,
                        B = world + new Vector2(2f, 0f),
                        VisionRange = 3.5f,
                        VisionAngle = 55f
                    });
                    var newObserverIndex = working.Observers.Length - 1;
                    RebuildCanvas();
                    Select(items.Find(candidate => candidate.Kind == Tool.Observer && candidate.Index == newObserverIndex));
                    SetStatus("НЕ СОХРАНЕНО");
                    return;
                case Tool.Dialog:
                    AppendDialog(new DialogDefinition
                    {
                        HintId = "editor." + Guid.NewGuid().ToString("N"),
                        Speaker = "БИО",
                        Portrait = "BioAndroid",
                        Text = "Новый диалог",
                        Trigger = new Rect(world.x - 0.6f, world.y - 0.6f, 1.2f, 1.2f)
                    });
                    var newDialogIndex = working.Dialogs.Length - 1;
                    RebuildCanvas();
                    Select(items.Find(candidate => candidate.Kind == Tool.Dialog && candidate.Index == newDialogIndex));
                    SetStatus("НЕ СОХРАНЕНО");
                    return;
                case Tool.Goal:
                    working.Goal = new Rect(world.x - 0.75f, world.y - 0.75f, 1.5f, 1.5f);
                    RebuildCanvas();
                    Select(items.Find(candidate => candidate.Kind == Tool.Goal));
                    SetStatus("НЕ СОХРАНЕНО");
                    return;
            }
        }

        private int Count(Tool kind)
        {
            return kind switch
            {
                Tool.Wall => working.Walls.Length,
                Tool.Hazard => working.Hazards.Length,
                Tool.Field => working.EntanglementFields.Length,
                Tool.Switch => working.EntanglementSwitches.Length,
                Tool.Plate => working.PressurePlates.Length,
                Tool.Door => working.Doors.Length,
                _ => 0
            };
        }

        private void AppendRect(Tool kind, Rect rect)
        {
            switch (kind)
            {
                case Tool.Wall:
                    working.Walls = Append(working.Walls, rect);
                    break;
                case Tool.Hazard:
                    working.Hazards = Append(working.Hazards, rect);
                    break;
                case Tool.Field:
                    working.EntanglementFields = Append(working.EntanglementFields, rect);
                    working.EnsureCollections();
                    break;
                case Tool.Switch:
                    working.EntanglementSwitches = Append(working.EntanglementSwitches, rect);
                    break;
                case Tool.Plate:
                    working.PressurePlates = Append(working.PressurePlates, rect);
                    break;
                case Tool.Door:
                    working.Doors = Append(working.Doors, rect);
                    working.EnsureCollections();
                    break;
            }
        }

        private void AppendObserver(ObserverDefinition observer)
        {
            var list = new List<ObserverDefinition>(working.Observers) { observer };
            working.Observers = list.ToArray();
        }

        private void AppendDialog(DialogDefinition dialog)
        {
            working.Dialogs = Append(working.Dialogs, dialog);
        }

        private static T[] Append<T>(T[] source, T value)
        {
            var result = new T[source.Length + 1];
            Array.Copy(source, result, source.Length);
            result[result.Length - 1] = value;
            return result;
        }

        private void Select(Item item)
        {
            selected = item;
            foreach (var pair in itemViews)
            {
                pair.Value.EnableInClassList("editor__object--selected", pair.Key == item);
            }

            RefreshFields();
        }

        private void RefreshFields()
        {
            if (updatingFields || working == null)
            {
                return;
            }

            updatingFields = true;
            roomWField?.SetValueWithoutNotify(working.Room.width);
            roomHField?.SetValueWithoutNotify(working.Room.height);

            var isObserver = selected?.Kind == Tool.Observer;
            var isDialog = selected?.Kind == Tool.Dialog;
            var isDoor = selected?.Kind == Tool.Door;
            var isField = selected?.Kind == Tool.Field;
            var canLinkPlate = isDoor || isField;
            var hasRect = selected != null && selected.Kind != Tool.Start && selected.Kind != Tool.Observer;
            xField?.SetEnabled(selected != null);
            yField?.SetEnabled(selected != null);
            wField?.SetEnabled(hasRect);
            hField?.SetEnabled(hasRect);
            observerRangeField?.SetEnabled(isObserver);
            observerAngleField?.SetEnabled(isObserver);
            observerSpeedField?.SetEnabled(isObserver);
            observerBxField?.SetEnabled(isObserver);
            observerByField?.SetEnabled(isObserver);
            dialogSpeakerField?.SetEnabled(isDialog);
            dialogPortraitField?.SetEnabled(isDialog);
            dialogTextField?.SetEnabled(isDialog);
            dialogEditButton?.SetEnabled(isDialog);
            plateLinkField?.SetEnabled(canLinkPlate);
            RefreshPlateChoices(canLinkPlate, isDoor, isField);

            if (selected == null)
            {
                selectedTitle.text = "Ничего не выбрано";
                xField?.SetValueWithoutNotify(0f);
                yField?.SetValueWithoutNotify(0f);
                wField?.SetValueWithoutNotify(0f);
                hField?.SetValueWithoutNotify(0f);
                observerRangeField?.SetValueWithoutNotify(0f);
                observerAngleField?.SetValueWithoutNotify(0f);
                observerSpeedField?.SetValueWithoutNotify(0f);
                observerBxField?.SetValueWithoutNotify(0f);
                observerByField?.SetValueWithoutNotify(0f);
                dialogSpeakerField?.SetValueWithoutNotify(string.Empty);
                dialogPortraitField?.SetValueWithoutNotify("БИО");
                dialogTextField?.SetValueWithoutNotify(string.Empty);
                updatingFields = false;
                return;
            }

            selectedTitle.text = SelectedName(selected.Kind);
            if (selected.Kind == Tool.Start)
            {
                xField?.SetValueWithoutNotify(working.Start.x);
                yField?.SetValueWithoutNotify(working.Start.y);
                wField?.SetValueWithoutNotify(0.8f);
                hField?.SetValueWithoutNotify(0.8f);
            }
            else if (isObserver)
            {
                xField?.SetValueWithoutNotify(selected.Observer.A.x);
                yField?.SetValueWithoutNotify(selected.Observer.A.y);
                wField?.SetValueWithoutNotify(0f);
                hField?.SetValueWithoutNotify(0f);
                observerRangeField?.SetValueWithoutNotify(selected.Observer.VisionRange);
                observerAngleField?.SetValueWithoutNotify(selected.Observer.VisionAngle);
                observerSpeedField?.SetValueWithoutNotify(selected.Observer.Speed);
                observerBxField?.SetValueWithoutNotify(selected.Observer.B.x - selected.Observer.A.x);
                observerByField?.SetValueWithoutNotify(selected.Observer.B.y - selected.Observer.A.y);
                dialogSpeakerField?.SetValueWithoutNotify(string.Empty);
                dialogPortraitField?.SetValueWithoutNotify("БИО");
                dialogTextField?.SetValueWithoutNotify(string.Empty);
            }
            else if (isDialog)
            {
                xField?.SetValueWithoutNotify(selected.Rect.x);
                yField?.SetValueWithoutNotify(selected.Rect.y);
                wField?.SetValueWithoutNotify(selected.Rect.width);
                hField?.SetValueWithoutNotify(selected.Rect.height);
                dialogSpeakerField?.SetValueWithoutNotify(selected.Dialog?.Speaker ?? string.Empty);
                var portrait = selected.Dialog?.Portrait;
                dialogPortraitField?.SetValueWithoutNotify(portrait == "VirtualIdol" ? "ИДА" : "БИО");
                dialogTextField?.SetValueWithoutNotify(selected.Dialog?.Text ?? string.Empty);
            }
            else
            {
                xField?.SetValueWithoutNotify(selected.Rect.x);
                yField?.SetValueWithoutNotify(selected.Rect.y);
                wField?.SetValueWithoutNotify(selected.Rect.width);
                hField?.SetValueWithoutNotify(selected.Rect.height);
                dialogSpeakerField?.SetValueWithoutNotify(string.Empty);
                dialogPortraitField?.SetValueWithoutNotify("БИО");
                dialogTextField?.SetValueWithoutNotify(string.Empty);
            }

            updatingFields = false;
        }

        private void RefreshPlateChoices(bool canLinkPlate, bool isDoor, bool isField)
        {
            if (plateLinkField == null)
            {
                return;
            }

            if (!canLinkPlate)
            {
                plateLinkField.choices = new List<string> { "—" };
                plateLinkField.SetValueWithoutNotify("—");
                return;
            }

            var choices = new List<string> { "НЕ ПРИВЯЗАНА" };
            for (var i = 0; i < working.PressurePlates.Length; i++)
            {
                choices.Add($"ПЛИТА {i + 1}");
            }

            plateLinkField.choices = choices;
            var link = isDoor
                ? GetLink(working.DoorPlateLinks, selected.Index)
                : GetLink(working.FieldPlateLinks, selected.Index);
            plateLinkField.SetValueWithoutNotify(link >= 0 && link < working.PressurePlates.Length
                ? choices[link + 1]
                : choices[0]);
        }

        private static int GetLink(int[] links, int objectIndex)
        {
            if (links == null || objectIndex < 0 || objectIndex >= links.Length)
            {
                return -1;
            }

            return links[objectIndex];
        }

        private void SetLink(int[] links, int objectIndex, int plateIndex)
        {
            if (links == null || objectIndex < 0 || objectIndex >= links.Length)
            {
                return;
            }

            links[objectIndex] = plateIndex;
        }

        private void OnPlateLinkChanged()
        {
            if (updatingFields || selected == null || plateLinkField == null)
            {
                return;
            }

            if (selected.Kind != Tool.Door && selected.Kind != Tool.Field)
            {
                return;
            }

            PushUndo();
            var link = plateLinkField.index <= 0 ? -1 : plateLinkField.index - 1;
            if (selected.Kind == Tool.Door)
            {
                SetLink(working.DoorPlateLinks, selected.Index, link);
            }
            else
            {
                SetLink(working.FieldPlateLinks, selected.Index, link);
            }

            SetStatus("ПРИВЯЗКА ИЗМЕНЕНА");
        }

        private void RemapPlateLinks(int removedPlateIndex)
        {
            RemapLinks(working.DoorPlateLinks, removedPlateIndex);
            RemapLinks(working.FieldPlateLinks, removedPlateIndex);
        }

        private static void RemapLinks(int[] links, int removedPlateIndex)
        {
            if (links == null)
            {
                return;
            }

            for (var i = 0; i < links.Length; i++)
            {
                if (links[i] == removedPlateIndex)
                {
                    links[i] = -1;
                }
                else if (links[i] > removedPlateIndex)
                {
                    links[i]--;
                }
            }
        }

        private void OnSelectedFieldChanged()
        {
            if (updatingFields || selected == null)
            {
                return;
            }

            PushUndo();
            if (selected.Kind == Tool.Start)
            {
                working.Start = ClampToRoom(new Vector2(xField.value, yField.value));
                if (itemViews.TryGetValue(selected, out var startView))
                {
                    var p = WorldToCanvas(working.Start);
                    startView.style.left = p.x - 11f;
                    startView.style.top = p.y - 11f;
                }
            }
            else if (selected.Kind == Tool.Observer)
            {
                var delta = new Vector2(xField.value, yField.value) - selected.Observer.A;
                selected.Observer.A += delta;
                selected.Observer.B += delta;
                UpdateObserverPath(selected);
            }
            else
            {
                selected.Rect = new Rect(xField.value, yField.value, Mathf.Max(0.2f, wField.value), Mathf.Max(0.2f, hField.value));
                if (selected.Kind == Tool.Dialog)
                {
                    selected.Unplaced = false;
                    if (itemViews.TryGetValue(selected, out var dialogView))
                    {
                        dialogView.RemoveFromClassList("editor__object--unplaced");
                    }
                }

                SyncItemToDefinition(selected);
                if (itemViews.TryGetValue(selected, out var view))
                {
                    ApplyRectStyle(view, selected.Rect);
                }
            }

            RefreshFields();
            SetStatus("НЕ СОХРАНЕНО");
        }

        private void OnDialogChanged()
        {
            if (updatingFields || selected?.Kind != Tool.Dialog || selected.Dialog == null)
            {
                return;
            }

            PushUndo();
            var dialog = selected.Dialog;
            if (string.IsNullOrEmpty(dialog.HintId))
            {
                dialog.HintId = "editor." + Guid.NewGuid().ToString("N");
            }

            dialog.Speaker = dialogSpeakerField?.value ?? string.Empty;
            dialog.Portrait = dialogPortraitField?.value == "ИДА" ? "VirtualIdol" : "BioAndroid";
            dialog.Text = dialogTextField?.value ?? string.Empty;
            PlayerPrefs.DeleteKey(dialog.SeenKey);
            PlayerPrefs.Save();
            SetStatus("НЕ СОХРАНЕНО");
        }

        private void OpenDialogEditor()
        {
            if (selected?.Kind != Tool.Dialog || selected.Dialog == null || dialogEditorModal == null)
            {
                SetStatus("СНАЧАЛА ВЫБЕРИ ДИАЛОГ");
                return;
            }

            dialogEditorItem = selected;
            dialogEditorSpeaker?.SetValueWithoutNotify(selected.Dialog.Speaker ?? string.Empty);
            dialogEditorPortrait?.SetValueWithoutNotify(selected.Dialog.Portrait == "VirtualIdol" ? "ИДА" : "БИО");
            dialogEditorText?.SetValueWithoutNotify(selected.Dialog.Text ?? string.Empty);
            dialogEditorModal.style.display = DisplayStyle.Flex;
            dialogEditorSpeaker?.Focus();
        }

        private void SaveDialogEditor()
        {
            if (dialogEditorItem?.Dialog == null)
            {
                CloseDialogEditor();
                return;
            }

            PushUndo();
            var dialog = dialogEditorItem.Dialog;
            if (string.IsNullOrEmpty(dialog.HintId))
            {
                dialog.HintId = "editor." + Guid.NewGuid().ToString("N");
            }

            dialog.Speaker = dialogEditorSpeaker?.value ?? string.Empty;
            dialog.Portrait = dialogEditorPortrait?.value == "ИДА" ? "VirtualIdol" : "BioAndroid";
            dialog.Text = dialogEditorText?.value ?? string.Empty;
            PlayerPrefs.DeleteKey(dialog.SeenKey);
            PlayerPrefs.Save();
            CloseDialogEditor();
            RefreshFields();
            SetStatus("ДИАЛОГ СОХРАНЁН");
        }

        private void DeleteDialogFromEditor()
        {
            var item = dialogEditorItem;
            CloseDialogEditor();
            if (item != null)
            {
                selected = item;
                DeleteSelectedItem();
            }
        }

        private void CloseDialogEditor()
        {
            dialogEditorItem = null;
            if (dialogEditorModal != null)
            {
                dialogEditorModal.style.display = DisplayStyle.None;
            }
        }

        private void CopySelected()
        {
            if (selected == null)
            {
                SetStatus("НЕЧЕГО КОПИРОВАТЬ");
                return;
            }

            hasClipboard = true;
            clipboardKind = selected.Kind;
            clipboardRect = selected.Rect;
            clipboardUnplaced = selected.Unplaced;
            clipboardPlateLink = selected.Kind == Tool.Door
                ? GetLink(working.DoorPlateLinks, selected.Index)
                : selected.Kind == Tool.Field
                    ? GetLink(working.FieldPlateLinks, selected.Index)
                    : -1;
            clipboardObserver = selected.Observer == null
                ? null
                : JsonUtility.FromJson<ObserverDefinition>(JsonUtility.ToJson(selected.Observer));
            clipboardDialog = selected.Dialog == null
                ? null
                : JsonUtility.FromJson<DialogDefinition>(JsonUtility.ToJson(selected.Dialog));
            SetStatus("СКОПИРОВАНО");
        }

        private void PasteClipboard()
        {
            if (!hasClipboard)
            {
                SetStatus("БУФЕР ПУСТ");
                return;
            }

            PushUndo();
            const float offset = 0.5f;
            switch (clipboardKind)
            {
                case Tool.Start:
                    working.Start = ClampToRoom(new Vector2(clipboardRect.x + offset, clipboardRect.y + offset));
                    RebuildCanvas();
                    Select(items.Find(candidate => candidate.Kind == Tool.Start));
                    break;
                case Tool.Goal:
                    working.Goal = new Rect(clipboardRect.x + offset, clipboardRect.y + offset, clipboardRect.width, clipboardRect.height);
                    RebuildCanvas();
                    Select(items.Find(candidate => candidate.Kind == Tool.Goal));
                    break;
                case Tool.Observer:
                    if (clipboardObserver == null)
                    {
                        return;
                    }

                    var observer = JsonUtility.FromJson<ObserverDefinition>(JsonUtility.ToJson(clipboardObserver));
                    observer.A += new Vector2(offset, offset);
                    observer.B += new Vector2(offset, offset);
                    AppendObserver(observer);
                    RebuildCanvas();
                    Select(items.Find(candidate => candidate.Kind == Tool.Observer && candidate.Index == working.Observers.Length - 1));
                    break;
                case Tool.Dialog:
                    if (clipboardDialog == null)
                    {
                        return;
                    }

                    var dialog = JsonUtility.FromJson<DialogDefinition>(JsonUtility.ToJson(clipboardDialog));
                    dialog.HintId = "editor." + Guid.NewGuid().ToString("N");
                    if (clipboardUnplaced)
                    {
                        dialog.Trigger = Rect.zero;
                    }
                    else
                    {
                        dialog.Trigger = new Rect(
                            dialog.Trigger.x + offset,
                            dialog.Trigger.y + offset,
                            dialog.Trigger.width,
                            dialog.Trigger.height);
                    }

                    AppendDialog(dialog);
                    RebuildCanvas();
                    Select(items.Find(candidate => candidate.Kind == Tool.Dialog && candidate.Index == working.Dialogs.Length - 1));
                    break;
                default:
                    var rect = new Rect(clipboardRect.x + offset, clipboardRect.y + offset, clipboardRect.width, clipboardRect.height);
                    AppendRect(clipboardKind, rect);
                    var pastedIndex = Count(clipboardKind) - 1;
                    if (clipboardKind == Tool.Door)
                    {
                        SetLink(working.DoorPlateLinks, pastedIndex, clipboardPlateLink);
                    }
                    else if (clipboardKind == Tool.Field)
                    {
                        SetLink(working.FieldPlateLinks, pastedIndex, clipboardPlateLink);
                    }

                    RebuildCanvas();
                    Select(items.Find(candidate => candidate.Kind == clipboardKind && candidate.Index == pastedIndex));
                    break;
            }

            SetStatus("ВСТАВЛЕНО");
        }

        private void OnObserverFieldChanged()
        {
            if (updatingFields || selected?.Kind != Tool.Observer)
            {
                return;
            }

            PushUndo();
            selected.Observer.VisionRange = Mathf.Max(0.5f, observerRangeField.value);
            selected.Observer.VisionAngle = Mathf.Clamp(observerAngleField.value, 5f, 360f);
            selected.Observer.Speed = Mathf.Max(0f, observerSpeedField.value);
            selected.Observer.B = selected.Observer.A + new Vector2(observerBxField.value, observerByField.value);
            UpdateObserverPath(selected);
            RefreshFields();
            SetStatus("НЕ СОХРАНЕНО");
        }

        private void OnRoomChanged()
        {
            if (updatingFields || working == null)
            {
                return;
            }

            PushUndo();
            working.Room = new Rect(
                working.Room.xMin,
                working.Room.yMin,
                Mathf.Max(2f, roomWField.value),
                Mathf.Max(2f, roomHField.value));
            RebuildCanvas();
            SetStatus("НЕ СОХРАНЕНО");
        }

        private void DeleteSelectedItem()
        {
            if (selected == null)
            {
                return;
            }

            PushUndo();
            switch (selected.Kind)
            {
                case Tool.Wall:
                    working.Walls = RemoveAt(working.Walls, selected.Index);
                    break;
                case Tool.Hazard:
                    working.Hazards = RemoveAt(working.Hazards, selected.Index);
                    break;
                case Tool.Field:
                    working.EntanglementFields = RemoveAt(working.EntanglementFields, selected.Index);
                    working.FieldPlateLinks = RemoveAt(working.FieldPlateLinks, selected.Index);
                    break;
                case Tool.Switch:
                    working.EntanglementSwitches = RemoveAt(working.EntanglementSwitches, selected.Index);
                    break;
                case Tool.Plate:
                    working.PressurePlates = RemoveAt(working.PressurePlates, selected.Index);
                    RemapPlateLinks(selected.Index);
                    break;
                case Tool.Door:
                    working.Doors = RemoveAt(working.Doors, selected.Index);
                    working.DoorPlateLinks = RemoveAt(working.DoorPlateLinks, selected.Index);
                    break;
                case Tool.Observer:
                    working.Observers = RemoveAt(working.Observers, selected.Index);
                    break;
                case Tool.Dialog:
                    working.Dialogs = RemoveAt(working.Dialogs, selected.Index);
                    break;
            }

            selected = null;
            RebuildCanvas();
            RefreshFields();
            SetStatus("НЕ СОХРАНЕНО");
        }

        private static T[] RemoveAt<T>(T[] source, int index)
        {
            if (index < 0 || index >= source.Length)
            {
                return source;
            }

            var result = new T[source.Length - 1];
            for (var i = 0; i < source.Length; i++)
            {
                if (i < index)
                {
                    result[i] = source[i];
                }
                else if (i > index)
                {
                    result[i - 1] = source[i];
                }
            }

            return result;
        }

        private void SyncItemToDefinition(Item item)
        {
            if (item == null)
            {
                return;
            }

            switch (item.Kind)
            {
                case Tool.Wall:
                    working.Walls[item.Index] = item.Rect;
                    break;
                case Tool.Hazard:
                    working.Hazards[item.Index] = item.Rect;
                    break;
                case Tool.Field:
                    working.EntanglementFields[item.Index] = item.Rect;
                    break;
                case Tool.Switch:
                    working.EntanglementSwitches[item.Index] = item.Rect;
                    break;
                case Tool.Plate:
                    working.PressurePlates[item.Index] = item.Rect;
                    break;
                case Tool.Door:
                    working.Doors[item.Index] = item.Rect;
                    break;
                case Tool.Goal:
                    working.Goal = item.Rect;
                    break;
                case Tool.Dialog:
                    var dialog = working.Dialogs[item.Index];
                    if (item.Unplaced)
                    {
                        dialog.Trigger = Rect.zero;
                    }
                    else
                    {
                        dialog.Trigger = item.Rect;
                        if (string.IsNullOrEmpty(dialog.HintId))
                        {
                            dialog.HintId = "editor." + Guid.NewGuid().ToString("N");
                        }

                        PlayerPrefs.DeleteKey(dialog.SeenKey);
                        PlayerPrefs.Save();
                    }

                    break;
            }
        }

        private void SaveLevels()
        {
            CommitWorking();
            LevelRepository.Save();
            RebuildLevelList();
            SetStatus("СОХРАНЕНО");
        }

        private void Playtest()
        {
            CommitWorking();
            ResetHintsFor(working);
            LevelRepository.Save();
            onPlaytest?.Invoke(selectedIndex);
        }

        private void ResetHints()
        {
            foreach (var level in LevelRepository.Database.Levels)
            {
                ResetHintsFor(level);
            }

            PlayerPrefs.Save();
            SetStatus("ПОДСКАЗКИ СБРОШЕНЫ");
        }

        private static void ResetHintsFor(LevelDefinition level)
        {
            if (level?.Dialogs == null)
            {
                return;
            }

            foreach (var dialog in level.Dialogs)
            {
                if (dialog != null)
                {
                    PlayerPrefs.DeleteKey(dialog.SeenKey);
                }
            }
        }

        private void NewLevel()
        {
            CommitWorking();
            PushUndo();
            var level = LevelCatalog.CreateBlank();
            var levels = LevelRepository.Database.Levels;
            levels.Insert(selectedIndex + 1, level);
            selectedIndex++;
            working = level.Clone();
            LevelRepository.Save();
            RebuildLevelList();
            RebuildCanvas();
            RefreshFields();
            nameField?.SetValueWithoutNotify(working.Name);
            SetStatus("НОВЫЙ УРОВЕНЬ");
        }

        private void DuplicateLevel()
        {
            CommitWorking();
            PushUndo();
            var levels = LevelRepository.Database.Levels;
            var copy = LevelRepository.Get(selectedIndex).Clone();
            copy.Name += " КОПИЯ";
            levels.Insert(selectedIndex + 1, copy);
            selectedIndex++;
            working = copy.Clone();
            LevelRepository.Save();
            RebuildLevelList();
            RebuildCanvas();
            RefreshFields();
            nameField?.SetValueWithoutNotify(working.Name);
            SetStatus("КОПИЯ СОЗДАНА");
        }

        private void DeleteLevel()
        {
            var levels = LevelRepository.Database.Levels;
            if (levels.Count <= 1)
            {
                SetStatus("НЕЛЬЗЯ УДАЛИТЬ ПОСЛЕДНИЙ УРОВЕНЬ");
                return;
            }

            CommitWorking();
            PushUndo();
            levels.RemoveAt(selectedIndex);
            selectedIndex = Mathf.Clamp(selectedIndex, 0, levels.Count - 1);
            working = LevelRepository.Get(selectedIndex).Clone();
            selected = null;
            LevelRepository.Save();
            RebuildLevelList();
            RebuildCanvas();
            RefreshFields();
            nameField?.SetValueWithoutNotify(working.Name);
            SetStatus("УРОВЕНЬ УДАЛЁН");
        }

        private void MoveLevel(int direction)
        {
            CommitWorking();
            var levels = LevelRepository.Database.Levels;
            var target = selectedIndex + direction;
            if (target < 0 || target >= levels.Count)
            {
                return;
            }

            PushUndo();
            (levels[selectedIndex], levels[target]) = (levels[target], levels[selectedIndex]);
            selectedIndex = target;
            working = levels[selectedIndex].Clone();
            LevelRepository.Save();
            RebuildLevelList();
            RebuildCanvas();
            RefreshFields();
            SetStatus("ПОРЯДОК ИЗМЕНЁН");
        }

        private void CommitWorking()
        {
            if (working == null)
            {
                return;
            }

            var levels = LevelRepository.Database.Levels;
            if (selectedIndex >= 0 && selectedIndex < levels.Count)
            {
                levels[selectedIndex] = working.Clone();
            }
        }

        private Snapshot CaptureSnapshot()
        {
            return new Snapshot
            {
                Levels = LevelRepository.Database.Levels.Select(level => level.Clone()).ToList(),
                Working = working?.Clone(),
                SelectedIndex = selectedIndex,
                SelectedKind = selected?.Kind,
                SelectedItemIndex = selected?.Index ?? 0
            };
        }

        private void PushUndo()
        {
            if (restoring)
            {
                return;
            }

            undoStack.Add(CaptureSnapshot());
            if (undoStack.Count > HistoryLimit)
            {
                undoStack.RemoveAt(0);
            }

            redoStack.Clear();
        }

        private void Undo()
        {
            if (undoStack.Count == 0)
            {
                SetStatus("БОЛЬШЕ НЕЧЕГО ОТМЕНЯТЬ");
                return;
            }

            var snapshot = undoStack[undoStack.Count - 1];
            undoStack.RemoveAt(undoStack.Count - 1);
            redoStack.Add(CaptureSnapshot());
            if (redoStack.Count > HistoryLimit)
            {
                redoStack.RemoveAt(0);
            }

            RestoreSnapshot(snapshot);
            SetStatus("ОТМЕНА — НАЖМИ СОХРАНИТЬ");
        }

        private void Redo()
        {
            if (redoStack.Count == 0)
            {
                SetStatus("БОЛЬШЕ НЕЧЕГО ПОВТОРЯТЬ");
                return;
            }

            var snapshot = redoStack[redoStack.Count - 1];
            redoStack.RemoveAt(redoStack.Count - 1);
            undoStack.Add(CaptureSnapshot());
            if (undoStack.Count > HistoryLimit)
            {
                undoStack.RemoveAt(0);
            }

            RestoreSnapshot(snapshot);
            SetStatus("ПОВТОР — НАЖМИ СОХРАНИТЬ");
        }

        private void RestoreSnapshot(Snapshot snapshot)
        {
            if (snapshot == null)
            {
                return;
            }

            restoring = true;
            LevelRepository.SetLevels(snapshot.Levels.Select(level => level.Clone()).ToList());
            selectedIndex = Mathf.Clamp(snapshot.SelectedIndex, 0, Mathf.Max(0, LevelRepository.Count - 1));
            working = snapshot.Working?.Clone() ?? LevelCatalog.CreateBlank();
            working.EnsureCollections();
            selected = null;
            nameField?.SetValueWithoutNotify(working.Name);
            RebuildLevelList();
            RebuildCanvas();

            if (snapshot.SelectedKind.HasValue)
            {
                selected = items.FirstOrDefault(item =>
                    item.Kind == snapshot.SelectedKind.Value && item.Index == snapshot.SelectedItemIndex);
                if (selected != null)
                {
                    Select(selected);
                }
            }

            RefreshFields();
            restoring = false;
        }
        private void OnEditorKeyDown(KeyDownEvent evt)
        {
            if (restoring || evt == null)
            {
                return;
            }

            var modalOpen = dialogEditorModal != null
                            && dialogEditorModal.style.display.value == DisplayStyle.Flex;
            if (!evt.ctrlKey && !evt.commandKey)
            {
                if (!modalOpen && evt.keyCode == KeyCode.Delete)
                {
                    evt.StopPropagation();
                    evt.PreventDefault();
                    DeleteSelectedItem();
                }

                return;
            }

            if (modalOpen && (evt.keyCode == KeyCode.C || evt.keyCode == KeyCode.V))
            {
                return;
            }

            if (evt.keyCode == KeyCode.Z)
            {
                evt.StopPropagation();
                evt.PreventDefault();
                Undo();
            }
            else if (evt.keyCode == KeyCode.Y)
            {
                evt.StopPropagation();
                evt.PreventDefault();
                Redo();
            }
            else if (evt.keyCode == KeyCode.C)
            {
                evt.StopPropagation();
                evt.PreventDefault();
                CopySelected();
            }
            else if (evt.keyCode == KeyCode.V)
            {
                evt.StopPropagation();
                evt.PreventDefault();
                PasteClipboard();
            }
        }

        private void SetStatus(string message)
        {
            if (status != null)
            {
                status.text = message;
            }
        }

        private string SelectedName(Tool kind)
        {
            return kind switch
            {
                Tool.Start => "СТАРТ",
                Tool.Wall => "СТЕНА",
                Tool.Goal => "ЦЕЛЬ",
                Tool.Hazard => "ОПАСНАЯ ЗОНА",
                Tool.Observer => "НАБЛЮДАТЕЛЬ",
                Tool.Field => "ПОЛЕ ЗАПУТАННОСТИ",
                Tool.Switch => "КНОПКА ПОЛЯ",
                Tool.Plate => "НАЖИМНАЯ ПЛИТА",
                Tool.Door => "ДВЕРЬ",
                Tool.Dialog => "ДИАЛОГ",
                _ => "ОБЪЕКТ"
            };
        }

        private static string RectClass(Tool kind)
        {
            return kind switch
            {
                Tool.Wall => "editor__object--wall",
                Tool.Goal => "editor__object--goal",
                Tool.Hazard => "editor__object--hazard",
                Tool.Field => "editor__object--field",
                Tool.Switch => "editor__object--switch",
                Tool.Plate => "editor__object--plate",
                Tool.Door => "editor__object--door",
                Tool.Dialog => "editor__object--dialog",
                _ => "editor__object--wall"
            };
        }

        private void ApplyRectStyle(VisualElement view, Rect rect)
        {
            var p = WorldToCanvas(new Vector2(rect.x, rect.y + rect.height));
            view.style.left = p.x;
            view.style.top = p.y;
            view.style.width = Mathf.Max(4f, rect.width * Scale);
            view.style.height = Mathf.Max(4f, rect.height * Scale);
        }

        private Vector2 ClampCanvasLocal(Vector2 local)
        {
            return new Vector2(
                Mathf.Clamp(local.x, 0f, CanvasWidth),
                Mathf.Clamp(local.y, 0f, CanvasHeight));
        }

        private Vector2 ClampToRoom(Vector2 point)
        {
            return new Vector2(
                Mathf.Clamp(point.x, working.Room.xMin + 0.25f, working.Room.xMax - 0.25f),
                Mathf.Clamp(point.y, working.Room.yMin + 0.25f, working.Room.yMax - 0.25f));
        }

        private Vector2 WorldToCanvas(Vector2 world)
        {
            var scale = Scale;
            var offset = Offset;
            return new Vector2(
                offset.x + (world.x - working.Room.xMin) * scale,
                offset.y + (working.Room.yMax - world.y) * scale);
        }

        private Vector2 CanvasToWorld(Vector2 canvasPoint)
        {
            var scale = Scale;
            var offset = Offset;
            return new Vector2(
                working.Room.xMin + (canvasPoint.x - offset.x) / scale,
                working.Room.yMax - (canvasPoint.y - offset.y) / scale);
        }

        private float Scale => Mathf.Min(CanvasWidth / working.Room.width, CanvasHeight / working.Room.height);

        private Vector2 Offset => new Vector2(
            (CanvasWidth - working.Room.width * Scale) * 0.5f,
            (CanvasHeight - working.Room.height * Scale) * 0.5f);
    }
}


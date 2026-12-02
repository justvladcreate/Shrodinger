using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Shrodinger
{
    public sealed class LevelRuntime
    {
        private const string DungeonAtlas = "SciFiDungeon/SciFiDungeon";
        private static Dictionary<string, Sprite> dungeonSprites;

        private readonly Rect movementRoom;
        private readonly List<PlayerController> players = new List<PlayerController>();
        private readonly List<Observer> observers = new List<Observer>();
        private readonly List<EntanglementField> entanglementFields = new List<EntanglementField>();
        private readonly List<EntanglementSwitch> entanglementSwitches = new List<EntanglementSwitch>();
        private readonly List<PressurePlate> pressurePlates = new List<PressurePlate>();
        private readonly List<Door> doors = new List<Door>();
        private readonly List<DialogTrigger> dialogs = new List<DialogTrigger>();

        public LevelDefinition Definition { get; }
        public GameObject Root { get; }
        public PlayerController Player { get; private set; }
        public IReadOnlyList<PlayerController> Players => players;
        public IReadOnlyList<Observer> Observers => observers;
        public IReadOnlyList<EntanglementField> EntanglementFields => entanglementFields;
        public IReadOnlyList<EntanglementSwitch> EntanglementSwitches => entanglementSwitches;
        public IReadOnlyList<PressurePlate> PressurePlates => pressurePlates;
        public IReadOnlyList<Door> Doors => doors;
        public IReadOnlyList<DialogTrigger> DialogTriggers => dialogs;

        public LevelRuntime(LevelDefinition definition, Transform parent)
        {
            Definition = definition;
            definition.EnsureCollections();

            Root = new GameObject($"Level - {definition.Name}");
            Root.transform.SetParent(parent, false);

            if (string.IsNullOrEmpty(definition.LayoutResource))
            {
                CreateBackground();
                CreateWalls();
                CreateGoal();
                CreateHazards();
            }
            else
            {
                var layout = Resources.Load<GameObject>(definition.LayoutResource);
                if (layout == null)
                {
                    throw new System.InvalidOperationException($"Missing level layout: {definition.LayoutResource}");
                }

                var instance = Object.Instantiate(layout, Root.transform, false);
                foreach (var wall in instance.GetComponentsInChildren<Wall>())
                    wall.SplitTilemapCollider();
            }

            CreateDoors();
            CreatePressurePlates();
            CreateEntanglementFields();
            CreateEntanglementSwitches();
            LinkPlates();
            CreateObservers();
            CreateDialogs();
            movementRoom = FindInterior();
            Player = CreatePlayer(definition.Start, false);
        }

        public PlayerController SpawnClone(Vector2 position)
        {
            var clone = CreatePlayer(position, true);
            return clone;
        }

        public void RemovePlayer(PlayerController player)
        {
            if (player == null)
            {
                return;
            }

            players.Remove(player);
            player.gameObject.SetActive(false);
            Object.Destroy(player.gameObject);
        }

        public void RemovePlayersExcept(params PlayerController[] keep)
        {
            foreach (var player in players.ToArray())
            {
                if (!keep.Contains(player))
                {
                    RemovePlayer(player);
                }
            }
        }

        public void Dispose()
        {
            if (Root == null)
            {
                return;
            }

            Root.SetActive(false);
            Object.Destroy(Root);
        }

        private PlayerController CreatePlayer(Vector2 position, bool clone)
        {
            var go = new GameObject(clone ? "Clone" : "Player");
            go.transform.SetParent(Root.transform, false);
            go.transform.position = new Vector3(position.x, position.y, 0f);
            go.transform.localScale = Vector3.one * 0.85f;

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = PrimitiveSprites.Circle;
            renderer.sortingOrder = clone ? 12 : 10;

            var body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            var collider = go.AddComponent<CircleCollider2D>();
            collider.radius = 0.5f;

            var controller = go.AddComponent<PlayerController>();
            controller.Initialize(clone, Definition.Room, movementRoom);
            players.Add(controller);
            return controller;
        }

        private Rect FindInterior()
        {
            var room = Definition.Room;
            var interior = room;
            if (string.IsNullOrEmpty(Definition.LayoutResource))
            {
                foreach (var wall in Definition.Walls)
                {
                    if (wall.width >= wall.height)
                    {
                        if (wall.yMin <= room.yMin + 0.02f && wall.yMax > room.yMin)
                            interior.yMin = Mathf.Max(interior.yMin, wall.yMax);
                        if (wall.yMax >= room.yMax - 0.02f && wall.yMin < room.yMax)
                            interior.yMax = Mathf.Min(interior.yMax, wall.yMin);
                    }
                    else
                    {
                        if (wall.xMin <= room.xMin + 0.02f && wall.xMax > room.xMin)
                            interior.xMin = Mathf.Max(interior.xMin, wall.xMax);
                        if (wall.xMax >= room.xMax - 0.02f && wall.xMin < room.xMax)
                            interior.xMax = Mathf.Min(interior.xMax, wall.xMin);
                    }
                }
            }
            else
            {
                foreach (var wall in Root.GetComponentsInChildren<Wall>())
                {
                    var map = wall.GetComponent<Tilemap>();
                    if (map == null)
                        continue;

                    var min = map.WorldToCell((Vector3)room.min + Vector3.one * 0.01f);
                    var max = map.WorldToCell((Vector3)room.max - Vector3.one * 0.01f);
                    min.z = max.z = 0;
                    var innerMin = map.CellToWorld(min + new Vector3Int(1, 1, 0));
                    var innerMax = map.CellToWorld(max);
                    if (HasTileEdge(map, min.x, min.y, max.y, false))
                        interior.xMin = Mathf.Max(interior.xMin, innerMin.x);
                    if (HasTileEdge(map, max.x, min.y, max.y, false))
                        interior.xMax = Mathf.Min(interior.xMax, innerMax.x);
                    if (HasTileEdge(map, min.y, min.x, max.x, true))
                        interior.yMin = Mathf.Max(interior.yMin, innerMin.y);
                    if (HasTileEdge(map, max.y, min.x, max.x, true))
                        interior.yMax = Mathf.Min(interior.yMax, innerMax.y);
                }
            }

            return interior.width > 0f && interior.height > 0f ? interior : room;
        }

        private static bool HasTileEdge(Tilemap map, int edge, int first, int last, bool horizontal)
        {
            for (var along = first; along <= last; along++)
            {
                var cell = horizontal ? new Vector3Int(along, edge, 0) : new Vector3Int(edge, along, 0);
                if (!map.HasTile(cell))
                    return false;
            }

            return first < last;
        }

        private void CreateBackground()
        {
            var room = CreateShape("Room", Definition.Room.center);
            var renderer = AddTileArt(room, "Floor_Panel", -20);
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = Definition.Room.size;
            renderer.color = new Color(0.76f, 0.84f, 0.92f, 1f);
        }

        private void CreateWalls()
        {
            foreach (var wallRect in Definition.Walls)
            {
                var wall = CreateShape("Wall", wallRect.center);
                var renderer = AddTileArt(wall, "Wall_Top", 0);
                var vertical = wallRect.height > wallRect.width;
                var length = vertical ? wallRect.height : wallRect.width;
                var thickness = vertical ? wallRect.width : wallRect.height;
                renderer.drawMode = SpriteDrawMode.Tiled;
                renderer.size = new Vector2(length, 1f);
                renderer.transform.localScale = new Vector3(1f, thickness, 1f);
                if (vertical)
                {
                    renderer.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                }

                var collider = wall.AddComponent<BoxCollider2D>();
                collider.size = wallRect.size;
                wall.AddComponent<Wall>();
            }
        }

        private void CreateGoal()
        {
            CreateZone("Goal", Definition.Goal, "Amber_PortalPanel").AddComponent<GoalZone>();
        }

        private void CreateHazards()
        {
            foreach (var hazard in Definition.Hazards)
            {
                CreateZone("Hazard", hazard, "Red_HazardPanel").AddComponent<HazardZone>();
            }
        }

        private void CreateDoors()
        {
            foreach (var doorRect in Definition.Doors)
            {
                var doorObject = CreateTiledRect("Door", doorRect, "Wall_Top", new Color(0.95f, 0.75f, 0.35f, 1f), 3);
                var collider = doorObject.AddComponent<BoxCollider2D>();
                collider.size = doorRect.size;
                var door = doorObject.AddComponent<Door>();
                door.Initialize();
                doors.Add(door);
            }
        }

        private void CreatePressurePlates()
        {
            foreach (var plateRect in Definition.PressurePlates)
            {
                var plateObject = CreateTiledRect("Pressure Plate", plateRect, "Floor_Panel", new Color(0.98f, 0.72f, 0.28f, 1f), 1);
                var collider = plateObject.AddComponent<BoxCollider2D>();
                collider.size = plateRect.size;
                collider.isTrigger = true;
                var plate = plateObject.AddComponent<PressurePlate>();
                plate.Initialize(plateObject.GetComponentInChildren<SpriteRenderer>());
                pressurePlates.Add(plate);
            }
        }

        private void CreateEntanglementFields()
        {
            foreach (var fieldRect in Definition.EntanglementFields)
            {
                var fieldObject = CreateTiledRect("Entanglement Field", fieldRect, "Amber_TraceHorizontal", new Color(0.3f, 0.95f, 0.95f, 0.55f), 1);
                var collider = fieldObject.AddComponent<BoxCollider2D>();
                collider.size = fieldRect.size;
                collider.isTrigger = true;
                var field = fieldObject.AddComponent<EntanglementField>();
                field.Initialize(collider, fieldObject.GetComponentInChildren<SpriteRenderer>());
                entanglementFields.Add(field);
            }
        }

        private void CreateEntanglementSwitches()
        {
            foreach (var switchRect in Definition.EntanglementSwitches)
            {
                var switchObject = CreateScaledRect("Entanglement Switch", switchRect, "Amber_PortalCenter", new Color(0.3f, 1f, 0.85f, 1f), 4);
                var collider = switchObject.AddComponent<BoxCollider2D>();
                collider.size = switchRect.size;
                collider.isTrigger = true;
                var fieldSwitch = switchObject.AddComponent<EntanglementSwitch>();
                fieldSwitch.Initialize(switchObject.GetComponentInChildren<SpriteRenderer>());
                fieldSwitch.Activated += DisableAllFields;
                entanglementSwitches.Add(fieldSwitch);
            }
        }

        private void CreateObservers()
        {
            foreach (var observerDefinition in Definition.Observers)
            {
                var observerObject = CreateShape("Observer", observerDefinition.A);
                var body = AddTileArt(observerObject, "Red_HazardCenter", 6);
                body.transform.localScale = Vector3.one * 0.8f;
                body.color = new Color(1f, 0.5f, 0.22f, 1f);

                var coneObject = new GameObject("Vision");
                coneObject.transform.SetParent(observerObject.transform, false);
                var cone = coneObject.AddComponent<SpriteRenderer>();
                cone.sprite = PrimitiveSprites.Cone;
                cone.color = new Color(1f, 0.55f, 0.2f, 0.18f);
                cone.sortingOrder = -1;
                coneObject.transform.localScale = Vector3.one * (observerDefinition.VisionRange * 0.5f);

                CreatePatrolLine(observerDefinition);

                var observer = observerObject.AddComponent<Observer>();
                observer.Initialize(observerDefinition, coneObject.transform, body);
                observers.Add(observer);
            }
        }

        private void CreateDialogs()
        {
            foreach (var dialog in Definition.Dialogs)
            {
                var zone = dialog.Trigger;
                if (zone.width <= 0f || zone.height <= 0f)
                {
                    continue;
                }

                var triggerObject = CreateShape("Dialog Trigger", zone.center);
                var collider = triggerObject.AddComponent<BoxCollider2D>();
                collider.size = zone.size;
                collider.isTrigger = true;
                var trigger = triggerObject.AddComponent<DialogTrigger>();
                trigger.Initialize(dialog);
                dialogs.Add(trigger);
            }
        }

        private void CreatePatrolLine(ObserverDefinition observerDefinition)
        {
            var length = Vector2.Distance(observerDefinition.A, observerDefinition.B);
            if (length < 0.1f)
            {
                return;
            }

            var center = (observerDefinition.A + observerDefinition.B) * 0.5f;
            var line = CreateShape("Patrol Path", center);
            line.transform.localScale = new Vector3(length, 0.035f, 1f);
            var direction = observerDefinition.B - observerDefinition.A;
            line.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            var renderer = line.AddComponent<SpriteRenderer>();
            renderer.sprite = PrimitiveSprites.Square;
            renderer.color = new Color(1f, 0.55f, 0.2f, 0.18f);
            renderer.sortingOrder = -2;
        }

        private GameObject CreateZone(string name, Rect rect, string spriteName)
        {
            var zone = CreateShape(name, rect.center);
            var renderer = AddTileArt(zone, spriteName, 2);
            var artSize = renderer.sprite.bounds.size;
            renderer.transform.localScale = new Vector3(rect.width / artSize.x, rect.height / artSize.y, 1f);

            var collider = zone.AddComponent<BoxCollider2D>();
            collider.size = rect.size;
            collider.isTrigger = true;
            return zone;
        }

        private GameObject CreateTiledRect(string name, Rect rect, string spriteName, Color color, int sortingOrder)
        {
            var shape = CreateShape(name, rect.center);
            var renderer = AddTileArt(shape, spriteName, sortingOrder);
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = rect.size;
            renderer.color = color;
            return shape;
        }

        private GameObject CreateScaledRect(string name, Rect rect, string spriteName, Color color, int sortingOrder)
        {
            var shape = CreateShape(name, rect.center);
            var renderer = AddTileArt(shape, spriteName, sortingOrder);
            var artSize = renderer.sprite.bounds.size;
            renderer.transform.localScale = new Vector3(rect.width / artSize.x, rect.height / artSize.y, 1f);
            renderer.color = color;
            return shape;
        }

        private GameObject CreateShape(string name, Vector2 center)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Root.transform, false);
            go.transform.position = new Vector3(center.x, center.y, 0f);
            return go;
        }

        private static SpriteRenderer AddTileArt(GameObject shape, string spriteName, int sortingOrder)
        {
            dungeonSprites ??= Resources.LoadAll<Sprite>(DungeonAtlas).ToDictionary(sprite => sprite.name);
            var art = new GameObject("Tile Art");
            art.transform.SetParent(shape.transform, false);
            var renderer = art.AddComponent<SpriteRenderer>();
            if (!dungeonSprites.TryGetValue(spriteName, out var sprite))
            {
                sprite = PrimitiveSprites.Square;
            }

            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        private void LinkPlates()
        {
            for (var i = 0; i < doors.Count; i++)
            {
                var plate = LinkedPlate(Definition.DoorPlateLinks, i);
                if (plate != null)
                {
                    var door = doors[i];
                    plate.Pressed += door.Open;
                }
            }

            for (var i = 0; i < entanglementFields.Count; i++)
            {
                var plate = LinkedPlate(Definition.FieldPlateLinks, i);
                if (plate != null)
                {
                    var field = entanglementFields[i];
                    plate.Pressed += field.Disable;
                }
            }
        }

        private PressurePlate LinkedPlate(int[] links, int objectIndex)
        {
            if (links == null || objectIndex < 0 || objectIndex >= links.Length)
            {
                return null;
            }

            var plateIndex = links[objectIndex];
            if (plateIndex < 0 || plateIndex >= pressurePlates.Count)
            {
                return null;
            }

            return pressurePlates[plateIndex];
        }

        private void OpenAllDoors()
        {
            foreach (var door in doors)
            {
                door.Open();
            }
        }

        private void DisableAllFields()
        {
            foreach (var field in entanglementFields)
            {
                field.Disable();
            }
        }
    }
}

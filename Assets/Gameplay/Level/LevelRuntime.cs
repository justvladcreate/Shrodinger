using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Shrodinger
{
    public sealed class LevelRuntime
    {
        private const string DungeonAtlas = "SciFiDungeon/SciFiDungeon";
        private static Dictionary<string, Sprite> dungeonSprites;

        private readonly Transform parent;
        private readonly List<PlayerController> players = new List<PlayerController>();

        public LevelDefinition Definition { get; }
        public GameObject Root { get; }
        public PlayerController Player { get; private set; }
        public IReadOnlyList<PlayerController> Players => players;

        public LevelRuntime(LevelDefinition definition, Transform parent)
        {
            Definition = definition;
            this.parent = parent;

            Root = new GameObject($"Level {definition.Index} - {definition.Name}");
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

                Object.Instantiate(layout, Root.transform, false);
            }
            Player = CreatePlayer(definition.Start, false);
        }

        public PlayerController SpawnClone(Vector2 position)
        {
            var clone = CreatePlayer(position, true);
            clone.SetSpawnGrace(0.2f);
            return clone;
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
            controller.Initialize(clone, Definition.Room);
            players.Add(controller);
            return controller;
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
            renderer.sprite = dungeonSprites[spriteName];
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }
    }
}

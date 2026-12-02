using System.Collections.Generic;
using UnityEngine;

namespace Shrodinger
{
    public sealed class LevelRuntime
    {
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

            CreateBackground();
            CreateWalls();
            CreateGoal();
            CreateHazards();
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
            var room = Definition.Room;
            CreateVisual("Room", room.center, room.size, new Color(0.035f, 0.06f, 0.12f, 1f), -20);

            var gridColor = new Color(0.18f, 0.3f, 0.48f, 0.18f);
            for (var x = Mathf.Ceil(room.xMin); x <= room.xMax; x += 2f)
            {
                CreateVisual($"Grid V {x}", new Vector2(x, room.center.y), new Vector2(0.025f, room.height), gridColor, -15);
            }

            for (var y = Mathf.Ceil(room.yMin); y <= room.yMax; y += 2f)
            {
                CreateVisual($"Grid H {y}", new Vector2(room.center.x, y), new Vector2(room.width, 0.025f), gridColor, -15);
            }
        }

        private void CreateWalls()
        {
            foreach (var wallRect in Definition.Walls)
            {
                var wall = CreateVisual(
                    "Wall",
                    wallRect.center,
                    wallRect.size,
                    new Color(0.18f, 0.27f, 0.41f, 1f),
                    0);

                var collider = wall.AddComponent<BoxCollider2D>();
                collider.size = Vector2.one;
                wall.AddComponent<Wall>();
            }
        }

        private void CreateGoal()
        {
            var goal = CreateVisual(
                "Goal",
                Definition.Goal.center,
                Definition.Goal.size,
                new Color(0.16f, 0.84f, 0.64f, 0.72f),
                2);

            var collider = goal.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            goal.AddComponent<GoalZone>();
        }

        private void CreateHazards()
        {
            foreach (var hazardRect in Definition.Hazards)
            {
                var hazard = CreateVisual(
                    "Hazard",
                    hazardRect.center,
                    hazardRect.size,
                    new Color(0.95f, 0.25f, 0.32f, 0.78f),
                    2);

                var collider = hazard.AddComponent<BoxCollider2D>();
                collider.isTrigger = true;
                hazard.AddComponent<HazardZone>();
            }
        }

        private GameObject CreateVisual(string name, Vector2 center, Vector2 size, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Root.transform, false);
            go.transform.position = new Vector3(center.x, center.y, 0f);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = PrimitiveSprites.Square;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return go;
        }
    }
}

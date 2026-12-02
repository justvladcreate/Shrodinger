using UnityEngine;

namespace Shrodinger
{
    public static class LevelCatalog
    {
        public static readonly LevelDefinition[] Levels =
        {
            new LevelDefinition
            {
                Index = "01",
                Name = "КОРИДОР",
                Start = new Vector2(-6.5f, 0f),
                Room = Rect.MinMaxRect(-8.5f, -4.8f, 8.5f, 4.8f),
                Walls = new[]
                {
                    LevelDefinition.At(0f, 4.55f, 17f, 0.5f),
                    LevelDefinition.At(0f, -4.55f, 17f, 0.5f),
                    LevelDefinition.At(-8.25f, 0f, 0.5f, 9.1f),
                    LevelDefinition.At(8.25f, 0f, 0.5f, 9.1f),
                    LevelDefinition.At(0f, 0f, 0.7f, 9.1f),
                    LevelDefinition.At(4.2f, 2.4f, 0.6f, 2.6f),
                    LevelDefinition.At(-4.2f, -2.4f, 0.6f, 2.6f)
                },
                Goal = LevelDefinition.At(6.8f, 0f, 1.5f, 1.5f),
                Hazards = new[]
                {
                    LevelDefinition.At(4.5f, -3.4f, 2f, 0.8f)
                }
            },
            new LevelDefinition
            {
                Index = "02",
                Name = "ЛАБИРИНТ",
                Start = new Vector2(-6.5f, -3.5f),
                Room = Rect.MinMaxRect(-8.5f, -4.8f, 8.5f, 4.8f),
                Walls = new[]
                {
                    LevelDefinition.At(0f, 4.55f, 17f, 0.5f),
                    LevelDefinition.At(0f, -4.55f, 17f, 0.5f),
                    LevelDefinition.At(-8.25f, 0f, 0.5f, 9.1f),
                    LevelDefinition.At(8.25f, 0f, 0.5f, 9.1f),
                    LevelDefinition.At(-2.5f, 1.5f, 8f, 0.6f),
                    LevelDefinition.At(2.5f, -1.5f, 8f, 0.6f),
                    LevelDefinition.At(0f, 0f, 0.6f, 3f),
                    LevelDefinition.At(0f, -3.4f, 2.4f, 0.6f)
                },
                Goal = LevelDefinition.At(6.8f, 3.5f, 1.5f, 1.2f),
                Hazards = new[]
                {
                    LevelDefinition.At(0f, 3.4f, 2.4f, 0.8f)
                }
            },
            new LevelDefinition
            {
                Index = "03",
                Name = "ШЛЮЗ",
                Start = new Vector2(-6f, 0f),
                Room = Rect.MinMaxRect(-8.5f, -4.5f, 8.5f, 4.5f),
                LayoutResource = "SciFiDungeon/TrialRoom"
            }
        };

        public static int Count => Levels.Length;

        public static LevelDefinition Get(int index)
        {
            return Levels[Mathf.Clamp(index, 0, Levels.Length - 1)];
        }
    }
}

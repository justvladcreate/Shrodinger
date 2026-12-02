using System.Collections.Generic;
using UnityEngine;

namespace Shrodinger
{
    public static class LevelCatalog
    {
        public static IReadOnlyList<LevelDefinition> Levels => LevelRepository.Levels;

        public static int Count => LevelRepository.Count;

        public static LevelDefinition Get(int index)
        {
            return LevelRepository.Get(index);
        }

        public static int IndexOf(LevelDefinition level)
        {
            return LevelRepository.IndexOf(level);
        }

        public static LevelDefinition CreateBlank()
        {
            var room = Rect.MinMaxRect(-8.5f, -4.8f, 8.5f, 4.8f);
            return new LevelDefinition
            {
                Name = "НОВЫЙ УРОВЕНЬ",
                Start = new Vector2(-6.5f, 0f),
                Room = room,
                Walls = new[]
                {
                    LevelDefinition.At(0f, 4.55f, 17f, 0.5f),
                    LevelDefinition.At(0f, -4.55f, 17f, 0.5f),
                    LevelDefinition.At(-8.25f, 0f, 0.5f, 9.1f),
                    LevelDefinition.At(8.25f, 0f, 0.5f, 9.1f)
                },
                Goal = LevelDefinition.At(6.8f, 0f, 1.5f, 1.5f),
                Hazards = new Rect[0],
                Observers = new ObserverDefinition[0],
                EntanglementFields = new Rect[0],
                EntanglementSwitches = new Rect[0],
                PressurePlates = new Rect[0],
                Doors = new Rect[0],
                Dialogs = new DialogDefinition[0]
            };
        }

        public static void Save()
        {
            LevelRepository.Save();
        }

        public static void Reload()
        {
            LevelRepository.Reload();
        }
    }
}

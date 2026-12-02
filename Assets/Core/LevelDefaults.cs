using System.Collections.Generic;
using UnityEngine;

namespace Shrodinger
{
    public static class LevelDefaults
    {
        public static List<LevelDefinition> Create()
        {
            return new List<LevelDefinition>
            {
                CreateCorridor(),
                CreateLabyrinth(),
                CreateAirlock()
            };
        }

        private static LevelDefinition CreateCorridor()
        {
            return new LevelDefinition
            {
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
                },
                Observers = new[]
                {
                    new ObserverDefinition
                    {
                        A = new Vector2(5.5f, 2.8f),
                        B = new Vector2(5.5f, -1.2f),
                        Speed = 1.4f,
                        VisionRange = 3.2f,
                        VisionAngle = 50f
                    }
                },
                EntanglementFields = new[]
                {
                    LevelDefinition.At(2.8f, 0f, 0.8f, 4f)
                },
                EntanglementSwitches = new[]
                {
                    LevelDefinition.At(1.4f, -3.7f, 1f, 0.8f)
                },
                PressurePlates = new Rect[0],
                Doors = new Rect[0],
                Dialogs = new[]
                {
                    new DialogDefinition
                    {
                        Speaker = "ЧАСТИЦА",
                        Text = "Мы — квантовая частица, которую изучают учёные. Мы просто пытаемся не попасться им на глаза и избежать их детекторов.\n\nСтены для нас не преграда: касание оставляет копию, а управление переходит новому клону.",
                        Trigger = LevelDefinition.At(-6.5f, 0f, 3.5f, 4f)
                    },
                    new DialogDefinition
                    {
                        Speaker = "НАБЛЮДАТЕЛЬ",
                        Text = "Учёные выпустили наблюдателя. Если он увидит любого из нас, суперпозиция разрушится: останется только замеченный клон.",
                        Trigger = LevelDefinition.At(0.9f, 0f, 1.8f, 2.5f)
                    },
                    new DialogDefinition
                    {
                        Speaker = "ЗАПУТАННОСТЬ",
                        Text = "Поле квантовой запутанности вернёт нас к первому клону. Кнопка рядом отключает поле.",
                        Trigger = LevelDefinition.At(1.8f, 0f, 1.2f, 3f)
                    }
                }
            };
        }

        private static LevelDefinition CreateLabyrinth()
        {
            return new LevelDefinition
            {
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
                    LevelDefinition.At(0f, 0f, 0.6f, 3f)
                },
                Goal = LevelDefinition.At(6.8f, 3.5f, 1.5f, 1.2f),
                Hazards = new[]
                {
                    LevelDefinition.At(0f, 3.4f, 2.4f, 0.8f)
                },
                Observers = new[]
                {
                    new ObserverDefinition
                    {
                        A = new Vector2(-2f, 3.4f),
                        B = new Vector2(4.2f, 3.4f),
                        Speed = 1.8f,
                        VisionRange = 3.2f,
                        VisionAngle = 52f
                    }
                },
                EntanglementFields = new[]
                {
                    LevelDefinition.At(-5.5f, 2.8f, 3f, 0.8f)
                },
                EntanglementSwitches = new[]
                {
                    LevelDefinition.At(-6.5f, -3.8f, 0.9f, 0.8f)
                },
                PressurePlates = new[]
                {
                    LevelDefinition.At(-2.5f, -3.4f, 1.2f, 0.8f)
                },
                Doors = new[]
                {
                    LevelDefinition.At(0f, -3.4f, 2.4f, 0.6f)
                },
                Dialogs = new[]
                {
                    new DialogDefinition
                    {
                        Speaker = "ЧАСТИЦА",
                        Text = "Новая лаборатория — новые детекторы. Держись подальше от наблюдателей.",
                        Trigger = LevelDefinition.At(-6.5f, -3.5f, 3f, 3f)
                    },
                    new DialogDefinition
                    {
                        Speaker = "ПЛИТА",
                        Text = "Нажимная плита открывает дверь. Дверь не даёт нам уйти в суперпозицию.",
                        Trigger = LevelDefinition.At(-2.5f, -3.4f, 2f, 2f)
                    },
                    new DialogDefinition
                    {
                        Speaker = "НАБЛЮДАТЕЛЬ",
                        Text = "Если наблюдатель заметит любого из нас, останется только тот, кого он увидел.",
                        Trigger = LevelDefinition.At(1.5f, 3.4f, 2.5f, 2f)
                    }
                }
            };
        }

        private static LevelDefinition CreateAirlock()
        {
            return new LevelDefinition
            {
                Name = "ШЛЮЗ",
                Start = new Vector2(-6f, 0f),
                Room = Rect.MinMaxRect(-8.5f, -4.5f, 8.5f, 4.5f),
                Walls = new[]
                {
                    LevelDefinition.At(0f, 4.25f, 17f, 0.5f),
                    LevelDefinition.At(0f, -4.25f, 17f, 0.5f),
                    LevelDefinition.At(-8.25f, 0f, 0.5f, 8.5f),
                    LevelDefinition.At(8.25f, 0f, 0.5f, 8.5f),
                    LevelDefinition.At(0f, 1.8f, 0.6f, 5f),
                    LevelDefinition.At(3.5f, 2.4f, 0.6f, 3f)
                },
                Goal = LevelDefinition.At(6.8f, 0f, 1.5f, 1.5f),
                Hazards = new[]
                {
                    LevelDefinition.At(4.8f, -3.2f, 2f, 0.8f)
                },
                Observers = new[]
                {
                    new ObserverDefinition
                    {
                        A = new Vector2(5.3f, 2.7f),
                        B = new Vector2(5.3f, -1.3f),
                        Speed = 1.7f,
                        VisionRange = 3.1f,
                        VisionAngle = 52f
                    }
                },
                EntanglementFields = new[]
                {
                    LevelDefinition.At(-2.2f, 0f, 0.8f, 3.5f)
                },
                EntanglementSwitches = new[]
                {
                    LevelDefinition.At(-6.8f, 2.5f, 0.9f, 0.8f)
                },
                PressurePlates = new[]
                {
                    LevelDefinition.At(-6.5f, -3.5f, 1.2f, 0.8f)
                },
                Doors = new[]
                {
                    LevelDefinition.At(0f, -3.2f, 0.6f, 2f)
                },
                Dialogs = new[]
                {
                    new DialogDefinition
                    {
                        Speaker = "ШЛЮЗ",
                        Text = "Последний рубеж лаборатории. Наблюдатели повсюду, но у нас ещё есть шанс проскользнуть.",
                        Trigger = LevelDefinition.At(-6f, 0f, 3f, 3f)
                    }
                }
            };
        }
    }
}

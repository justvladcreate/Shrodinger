using System;
using UnityEngine;

namespace Shrodinger
{
    [Serializable]
    public sealed class LevelDefinition
    {
        public string Name;
        public Vector2 Start;
        public Rect Room;
        public string LayoutResource;
        public Rect[] Walls;
        public Rect Goal;
        public Rect[] Hazards;
        public ObserverDefinition[] Observers;
        public Rect[] EntanglementFields;
        public Rect[] EntanglementSwitches;
        public Rect[] PressurePlates;
        public Rect[] Doors;
        public DialogDefinition[] Dialogs;

        public static Rect At(float centerX, float centerY, float width, float height)
        {
            return new Rect(centerX - width * 0.5f, centerY - height * 0.5f, width, height);
        }

        public LevelDefinition Clone()
        {
            return JsonUtility.FromJson<LevelDefinition>(JsonUtility.ToJson(this));
        }

        public void EnsureCollections()
        {
            Walls ??= Array.Empty<Rect>();
            Hazards ??= Array.Empty<Rect>();
            Observers ??= Array.Empty<ObserverDefinition>();
            EntanglementFields ??= Array.Empty<Rect>();
            EntanglementSwitches ??= Array.Empty<Rect>();
            PressurePlates ??= Array.Empty<Rect>();
            Doors ??= Array.Empty<Rect>();
            Dialogs ??= Array.Empty<DialogDefinition>();
        }
    }
}

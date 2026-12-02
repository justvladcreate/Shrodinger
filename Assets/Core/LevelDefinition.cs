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
        public int[] DoorPlateLinks;
        public int[] FieldPlateLinks;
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
            DoorPlateLinks = EnsureLinks(DoorPlateLinks, Doors.Length);
            FieldPlateLinks = EnsureLinks(FieldPlateLinks, EntanglementFields.Length);
            Dialogs ??= Array.Empty<DialogDefinition>();
        }

        private static int[] EnsureLinks(int[] links, int count)
        {
            var result = new int[count];
            for (var i = 0; i < count; i++)
            {
                result[i] = links != null && i < links.Length ? links[i] : -1;
            }

            return result;
        }
    }
}

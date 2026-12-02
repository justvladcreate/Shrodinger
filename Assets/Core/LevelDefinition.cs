using UnityEngine;

namespace Shrodinger
{
    public sealed class LevelDefinition
    {
        public string Index;
        public string Name;
        public Vector2 Start;
        public Rect Room;
        public string LayoutResource;
        public Rect[] Walls;
        public Rect Goal;
        public Rect[] Hazards;

        public static Rect At(float centerX, float centerY, float width, float height)
        {
            return new Rect(centerX - width * 0.5f, centerY - height * 0.5f, width, height);
        }
    }
}

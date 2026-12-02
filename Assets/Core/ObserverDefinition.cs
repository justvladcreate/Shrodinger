using System;
using UnityEngine;

namespace Shrodinger
{
    [Serializable]
    public sealed class ObserverDefinition
    {
        public Vector2 A;
        public Vector2 B;
        public float Speed = 1.6f;
        public float VisionRange = 3.5f;
        public float VisionAngle = 55f;
    }
}

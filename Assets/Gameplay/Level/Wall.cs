using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Shrodinger
{
    public sealed class Wall : MonoBehaviour
    {
        public void SplitTilemapCollider()
        {
            var map = GetComponent<Tilemap>();
            var source = GetComponent<TilemapCollider2D>();
            if (map == null || source == null || !source.enabled)
                return;

            var cells = new HashSet<Vector3Int>();
            foreach (var cell in map.cellBounds.allPositionsWithin)
                if (map.GetColliderType(cell) != Tile.ColliderType.None)
                    cells.Add(cell);

            foreach (var start in map.cellBounds.allPositionsWithin)
            {
                if (!cells.Remove(start))
                    continue;

                var width = RunLength(cells, start, Vector3Int.right);
                var height = RunLength(cells, start, Vector3Int.up);
                var step = width >= height ? Vector3Int.right : Vector3Int.up;
                var length = Mathf.Max(width, height);
                for (var n = 1; n < length; n++)
                    cells.Remove(start + step * n);

                var end = start + step * (length - 1) + new Vector3Int(1, 1, 0);
                Vector2 min = map.CellToLocal(start);
                Vector2 max = map.CellToLocal(end);
                var part = gameObject.AddComponent<BoxCollider2D>();
                part.size = max - min;
                part.offset = (min + max) * 0.5f;
            }

            source.enabled = false;
        }

        private static int RunLength(HashSet<Vector3Int> cells, Vector3Int start, Vector3Int step)
        {
            var length = 1;
            while (cells.Contains(start + step * length))
                length++;
            return length;
        }
    }
}

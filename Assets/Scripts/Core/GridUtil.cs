using UnityEngine;

namespace EscapeCode
{
    /// <summary>World space uses 1 unit per tile; cell (x, y) spans [x, x+1] x [y, y+1].</summary>
    public static class GridUtil
    {
        public static Vector2Int WorldToCell(Vector2 world) =>
            new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y));

        public static Vector2 CellCenter(Vector2Int cell) => new Vector2(cell.x + 0.5f, cell.y + 0.5f);

        /// <summary>Deterministic decoration hash shared with Tools/gen_art.py (tile_hash).</summary>
        public static int TileHash(int x, int y) => ((x * 92821) ^ (y * 68917)) & 0xFFFF;

        public static Vector2Int Round(Vector2 v)
        {
            if (Mathf.Abs(v.x) >= Mathf.Abs(v.y)) return new Vector2Int(v.x > 0 ? 1 : v.x < 0 ? -1 : 0, 0);
            return new Vector2Int(0, v.y > 0 ? 1 : -1);
        }
    }
}

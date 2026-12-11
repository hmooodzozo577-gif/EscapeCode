using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace EscapeCode
{
    /// <summary>
    /// Parsed level map (Assets/Levels/Data/LevelNN.txt). Shared by the scene generator, the validator, the
    /// puzzle solver, the tests and the QA autopilot.
    ///
    /// Two-layer format (current levels, converted from the project's design package level_0N.json files):
    ///   @terrain  – the design package tile map (legend below), rows top to bottom
    ///   @objects  – same size grid of objects: P ECHO, C chip, B crate, O plate, D drone start,
    ///               1..9 drone patrol points, R server rack (1 tile), T console (2 tiles), Q machine (2 tiles)
    /// Terrain legend (design package): # wall, L/M/E/P/S decorated wall faces, G gate (2x2, top wall),
    ///   . , : = ~ v h - | u r d l x s floors (standard, alternate, dark, metal, cable, vent, hazard,
    ///   corridors, arrows, exit marking, spawn marking), ' ' void.
    ///
    /// The parser also builds a combined "logical" view (<see cref="At"/>) in the original single-layer legend:
    /// '#' wall, '.' floor, 'h'/'v' decorative floor, 'G' gate door row, 'X' exit (gate row behind the door),
    /// 'P' 'C' 'B' 'O' 'D' '1'-'9' objects, 't' 'r' 'm' solid props. Single-layer maps are still accepted.
    /// Map rows are top-to-bottom; world cell y = Height - 1 - row.
    /// </summary>
    public sealed class LevelMap
    {
        public struct HintDef
        {
            public string Trigger;
            public float Delay;
            public string Key;
        }

        public int Number;
        public string TitleKey = "";
        public string IntroKey = "";
        public int ChipsRequired;
        public float TimerSeconds;
        public bool DroneLoop;
        public float DroneSpeed = 1.8f;
        /// <summary>Set by @droneface: D is a start point between the numbered patrol points.</summary>
        public bool DroneHasStart;
        public bool DroneFacesRight = true;
        public bool FinalGate;
        public string Source = "";
        public readonly List<HintDef> Hints = new List<HintDef>();

        /// <summary>Combined logical rows (single-layer legend).</summary>
        public string[] Rows = Array.Empty<string>();
        /// <summary>Visual terrain rows (design package legend). Equal to a mapped copy of Rows for single-layer maps.</summary>
        public string[] TerrainRows = Array.Empty<string>();
        public bool TwoLayer;
        public int Width;
        public int Height;

        public static LevelMap Parse(string text)
        {
            var map = new LevelMap();
            var terrain = new List<string>();
            var objects = new List<string>();
            var section = terrain;
            foreach (var rawLine in text.Replace("\r", "").Split('\n'))
            {
                if (rawLine.StartsWith("@"))
                {
                    string tag = rawLine.Trim();
                    if (tag == "@terrain") { section = terrain; map.TwoLayer = true; continue; }
                    if (tag == "@objects") { section = objects; map.TwoLayer = true; continue; }
                    int eq = rawLine.IndexOf('=');
                    if (eq < 0) continue;
                    map.ApplyMeta(rawLine.Substring(1, eq - 1).Trim(), rawLine.Substring(eq + 1).Trim());
                }
                else if (rawLine.Trim().Length > 0)
                {
                    section.Add(rawLine);
                }
            }
            map.Height = terrain.Count;
            foreach (var r in terrain) map.Width = Mathf.Max(map.Width, r.Length);
            if (map.TwoLayer)
            {
                map.TerrainRows = terrain.ToArray();
                map.Rows = BuildCombined(terrain, objects, map.Width);
            }
            else
            {
                map.Rows = terrain.ToArray();
                map.TerrainRows = new string[terrain.Count];
                for (int r = 0; r < terrain.Count; r++)
                {
                    var sb = new StringBuilder();
                    foreach (char c in terrain[r]) sb.Append(LegacyTerrain(c));
                    map.TerrainRows[r] = sb.ToString();
                }
            }
            return map;
        }

        static char LegacyTerrain(char c)
        {
            switch (c)
            {
                case '#': case 'G': case ' ': case 'h': case 'v': return c;
                case 'X': return 'x';
                default: return '.';
            }
        }

        static string[] BuildCombined(List<string> terrain, List<string> objects, int width)
        {
            var rows = new string[terrain.Count];
            for (int r = 0; r < terrain.Count; r++)
            {
                var sb = new StringBuilder(width);
                for (int c = 0; c < width; c++)
                {
                    char t = c < terrain[r].Length ? terrain[r][c] : ' ';
                    char o = r < objects.Count && c < objects[r].Length ? objects[r][c] : '.';
                    char below = r + 1 < terrain.Count && c < terrain[r + 1].Length ? terrain[r + 1][c] : ' ';
                    sb.Append(Combine(t, o, below));
                }
                rows[r] = sb.ToString();
            }
            return rows;
        }

        static char Combine(char terrain, char obj, char terrainBelow)
        {
            switch (obj)
            {
                case 'P': case 'C': case 'B': case 'O': case 'D': return obj;
                case 'R': return 'r';
                case 'T': return 't';
                case 'Q': return 'm';
            }
            if (obj >= '1' && obj <= '9') return obj;
            if (IsDecoratedWall(terrain)) return '#';
            if (terrain == 'G') return terrainBelow == 'G' ? 'X' : 'G';
            if (terrain == ' ' || terrain == 'h' || terrain == 'v') return terrain;
            return '.';
        }

        void ApplyMeta(string key, string value)
        {
            switch (key)
            {
                case "number": int.TryParse(value, out Number); break;
                case "title": TitleKey = value; break;
                case "intro": IntroKey = value; break;
                case "chips": int.TryParse(value, out ChipsRequired); break;
                case "source": Source = value; break;
                case "finalgate": FinalGate = value == "1" || value == "true"; break;
                case "timer":
                    float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out TimerSeconds);
                    break;
                case "droneface":
                    DroneHasStart = true;
                    DroneFacesRight = value != "left";
                    break;
                case "drone":
                {
                    var parts = value.Split(',');
                    DroneLoop = parts[0].Trim() == "loop";
                    if (parts.Length > 1)
                        float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out DroneSpeed);
                    break;
                }
                case "hint":
                {
                    int colon = value.IndexOf(':');
                    if (colon < 0) break;
                    string trigger = value.Substring(0, colon).Trim();
                    float delay = 0f;
                    if (trigger.StartsWith("Delay"))
                    {
                        float.TryParse(trigger.Substring(5), NumberStyles.Float, CultureInfo.InvariantCulture, out delay);
                        trigger = "Delay";
                    }
                    Hints.Add(new HintDef { Trigger = trigger, Delay = delay, Key = value.Substring(colon + 1).Trim() });
                    break;
                }
            }
        }

        // ------------------------------------------------------------------ logical view
        public char At(int row, int col)
        {
            if (row < 0 || col < 0 || row >= Height || col >= Rows[row].Length) return ' ';
            return Rows[row][col];
        }

        public char AtCell(Vector2Int cell) => At(Height - 1 - cell.y, cell.x);

        public Vector2Int ToCell(int row, int col) => new Vector2Int(col, Height - 1 - row);

        public List<Vector2Int> FindCells(char c)
        {
            var list = new List<Vector2Int>();
            for (int r = 0; r < Height; r++)
            for (int col = 0; col < Rows[r].Length; col++)
                if (Rows[r][col] == c) list.Add(ToCell(r, col));
            return list;
        }

        public bool Has(char c) => FindCells(c).Count > 0;

        public static bool IsSolid(char c) => c == '#' || c == 't' || c == 'r' || c == 'm';
        public static bool IsProp(char c) => c == 't' || c == 'r' || c == 'm';
        public static bool IsWallLike(char c) => c == '#' || c == 'G';
        public static bool IsVoid(char c) => c == ' ';
        public static bool IsFloorLike(char c) => !IsSolid(c) && !IsVoid(c);
        public static bool IsDecoratedWall(char t) => "#LMEPS".IndexOf(t) >= 0;

        // ------------------------------------------------------------------ visual terrain
        public char TerrainAt(int row, int col)
        {
            if (row < 0 || col < 0 || row >= Height || col >= TerrainRows[row].Length) return ' ';
            return TerrainRows[row][col];
        }

        /// <summary>Terrain cells drawn by the wall tile set (the gate cells are drawn under the gate sprite).</summary>
        public static bool IsWallTerrain(char t) => "#LMEPSG".IndexOf(t) >= 0;

        /// <summary>
        /// Tile asset name for a terrain cell. Exact port of the design package's SpriteKit tileFor():
        /// a wall with walkable floor below shows its front face (with decoration and open-side ends),
        /// any other wall shows a cap whose open sides and inner corners get dark edges.
        /// File names match Tools/import_design_package.py (cap_key / face_key).
        /// </summary>
        public string TileKey(int row, int col)
        {
            char ch = TerrainAt(row, col);
            if (!IsWallTerrain(ch)) return FloorTileName(ch);
            bool Open(int dc, int dr) => !IsWallTerrain(TerrainAt(row + dr, col + dc));
            char below = TerrainAt(row + 1, col);
            if (!IsWallTerrain(below) && below != ' ')
            {
                char v = ch == '#' || ch == 'G' ? '#' : ch;
                var flags = new StringBuilder();
                if (Open(-1, 0)) flags.Append('w');
                if (Open(1, 0)) flags.Append('e');
                if (Open(0, -1)) flags.Append('n');
                return $"wall_face_{FaceName(v)}_{(flags.Length > 0 ? flags.ToString() : "0")}";
            }
            bool n = Open(0, -1), e = Open(1, 0), s = Open(0, 1), w = Open(-1, 0);
            bool ne = !n && !e && Open(1, -1), nw = !n && !w && Open(-1, -1);
            bool se = !s && !e && Open(1, 1), sw = !s && !w && Open(-1, 1);
            var sides = new StringBuilder();
            if (n) sides.Append('n');
            if (e) sides.Append('e');
            if (s) sides.Append('s');
            if (w) sides.Append('w');
            var corners = new StringBuilder();
            if (ne) corners.Append("ne");
            if (nw) corners.Append("nw");
            if (se) corners.Append("se");
            if (sw) corners.Append("sw");
            return $"wall_cap_{(sides.Length > 0 ? sides.ToString() : "0")}_{(corners.Length > 0 ? corners.ToString() : "0")}";
        }

        static string FaceName(char v)
        {
            switch (v)
            {
                case 'L': return "light";
                case 'M': return "monitor";
                case 'E': return "panel";
                case 'P': return "vent";
                case 'S': return "security";
                default: return "std";
            }
        }

        public static string FloorTileName(char ch)
        {
            switch (ch)
            {
                case ',': return "tile_floor_alternate";
                case ':': return "tile_floor_dark";
                case '=': return "tile_floor_metal";
                case 'v': return "tile_floor_vent";
                case '~': return "tile_floor_cable";
                case 'h': return "tile_floor_hazard";
                case '-': return "tile_floor_corridor_h";
                case '|': return "tile_floor_corridor_v";
                case 'u': return "tile_floor_arrow_up";
                case 'r': return "tile_floor_arrow_right";
                case 'd': return "tile_floor_arrow_down";
                case 'l': return "tile_floor_arrow_left";
                case 'x': return "tile_floor_exit";
                case 's': return "tile_floor_spawn";
                case ' ': return null;
                default: return "tile_floor_standard";
            }
        }

        // ------------------------------------------------------------------ drone
        List<Vector2Int> PatrolDigits()
        {
            var pts = new List<Vector2Int>();
            for (char d = '1'; d <= '9'; d++)
            {
                var found = FindCells(d);
                if (found.Count > 0) pts.Add(found[0]);
            }
            return pts;
        }

        /// <summary>Patrol waypoints in world space.</summary>
        public List<Vector2> DroneWaypoints()
        {
            var points = new List<Vector2>();
            var start = FindCells('D');
            if (start.Count == 0) return points;
            if (!DroneHasStart) points.Add(GridUtil.CellCenter(start[0]));
            foreach (var p in PatrolDigits()) points.Add(GridUtil.CellCenter(p));
            return points;
        }

        /// <summary>Drone spawn position (the 'D' cell).</summary>
        public Vector2? DroneStart()
        {
            var start = FindCells('D');
            return start.Count > 0 ? GridUtil.CellCenter(start[0]) : (Vector2?)null;
        }

        // ------------------------------------------------------------------ validation
        /// <summary>Structural validation (shape, objects, enclosure, drone path). Returns error messages.</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            var widths = new HashSet<int>();
            foreach (var r in TerrainRows) widths.Add(r.Length);
            if (widths.Count != 1) errors.Add("Terrain rows have different widths.");
            if (FindCells('P').Count != 1) errors.Add($"Expected exactly one player spawn 'P', found {FindCells('P').Count}.");
            var gates = FindCells('G');
            var exits = FindCells('X');
            if (gates.Count == 0) errors.Add("No gate.");
            if (gates.Count % 2 != 0) errors.Add("Gate cells must come in horizontal pairs.");
            if (exits.Count == 0) errors.Add("No exit cell behind the gate.");
            int chips = FindCells('C').Count;
            if (chips != ChipsRequired) errors.Add($"@chips={ChipsRequired} but the map contains {chips} chips.");
            if (FindCells('B').Count < FindCells('O').Count) errors.Add("Fewer crates than pressure plates.");
            if (gates.Count > 0 && chips == 0 && FindCells('O').Count == 0)
                errors.Add("Gate has no unlock condition (no chips and no plates).");

            var dirs = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            foreach (var exit in exits)
            {
                bool adjacent = false;
                foreach (var d in dirs) if (AtCell(exit + d) == 'G') adjacent = true;
                if (!adjacent) errors.Add($"Exit at {exit} is not adjacent to a gate.");
            }
            for (int r = 0; r < Height; r++)
            for (int c = 0; c < Rows[r].Length; c++)
            {
                char ch = Rows[r][c];
                if (!IsFloorLike(ch) || ch == 'X' || ch == 'G') continue;
                var cell = ToCell(r, c);
                foreach (var d in dirs)
                    if (IsVoid(AtCell(cell + d)))
                        errors.Add($"Floor cell {cell} touches the void (room not enclosed).");
            }
            ValidateDrone(errors);
            return errors;
        }

        void ValidateDrone(List<string> errors)
        {
            var starts = FindCells('D');
            if (starts.Count > 1) errors.Add("Only one drone 'D' is supported per map.");
            if (starts.Count != 1) return;
            var pts = new List<Vector2Int>();
            if (!DroneHasStart) pts.Add(starts[0]);
            pts.AddRange(PatrolDigits());
            if (pts.Count < 2)
            {
                errors.Add("Drone needs at least two patrol points.");
                return;
            }
            bool startOnPath = !DroneHasStart;
            int segs = DroneLoop ? pts.Count : pts.Count - 1;
            for (int i = 0; i < segs; i++)
            {
                var a = pts[i];
                var b = pts[(i + 1) % pts.Count];
                if (a.x != b.x && a.y != b.y)
                {
                    errors.Add($"Drone segment {a}->{b} is not axis aligned.");
                    continue;
                }
                var step = new Vector2Int(Math.Sign(b.x - a.x), Math.Sign(b.y - a.y));
                for (var p = a; ; p += step)
                {
                    char ch = AtCell(p);
                    if (IsSolid(ch) || IsVoid(ch) || ch == 'G' || ch == 'X') errors.Add($"Drone path crosses blocked cell {p}.");
                    if (p == starts[0]) startOnPath = true;
                    if (p == b) break;
                }
            }
            if (!startOnPath) errors.Add("Drone start is not on its patrol path.");
        }
    }
}

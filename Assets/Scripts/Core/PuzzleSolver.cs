using System.Collections.Generic;
using UnityEngine;

namespace EscapeCode
{
    /// <summary>
    /// Breadth-first search over (player cell, crate cells, collected chips) that proves a level is
    /// solvable and returns the shortest move list. Mirrors the in-game rules: crates are pushed one
    /// tile, cannot enter walls, props, gates, exits, other crates or uncollected chips; the gate opens
    /// when all chips are collected and every plate holds a crate. Drones and timers are not modelled
    /// (they are time based) and are verified by the runtime autopilot instead.
    /// </summary>
    public static class PuzzleSolver
    {
        public struct Move
        {
            public Vector2Int Dir;
            public bool Push;
            public override string ToString()
            {
                char c = Dir == Vector2Int.up ? 'U' : Dir == Vector2Int.down ? 'D' : Dir == Vector2Int.left ? 'L' : 'R';
                return Push ? char.ToLowerInvariant(c).ToString() : c.ToString();
            }
        }

        public sealed class Result
        {
            public bool Solved;
            public List<Move> Moves = new List<Move>();
            public int ExploredStates;
            public int PushCount;

            public string MoveString()
            {
                var sb = new System.Text.StringBuilder();
                foreach (var m in Moves) sb.Append(m.ToString());
                return sb.ToString();
            }
        }

        static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        public static Result Solve(LevelMap map, int maxStates = 2_000_000)
        {
            var result = new Result();
            var players = map.FindCells('P');
            if (players.Count != 1) return result;
            var chips = map.FindCells('C');
            var plates = map.FindCells('O');
            var crates0 = map.FindCells('B');
            if (chips.Count > 16 || crates0.Count > 4) return result;
            int allChips = (1 << chips.Count) - 1;
            int W = map.Width;

            int Index(Vector2Int c) => c.y * W + c.x;

            ulong Encode(Vector2Int p, List<Vector2Int> crates, int mask)
            {
                var idx = new List<int>(crates.Count);
                foreach (var c in crates) idx.Add(Index(c));
                idx.Sort();
                ulong key = (ulong)Index(p);
                key = (key << 16) | (uint)mask;
                foreach (var i in idx) key = key * 1031UL + (ulong)i + 1UL;
                return key;
            }

            bool GateOpen(List<Vector2Int> crates, int mask)
            {
                if (mask != allChips) return false;
                foreach (var plate in plates) if (!crates.Contains(plate)) return false;
                return true;
            }

            bool Walkable(Vector2Int cell, List<Vector2Int> crates, int mask)
            {
                char ch = map.AtCell(cell);
                if (LevelMap.IsSolid(ch) || LevelMap.IsVoid(ch)) return false;
                if (ch == 'G' && !GateOpen(crates, mask)) return false;
                return true;
            }

            bool CrateCanEnter(Vector2Int cell, List<Vector2Int> crates, int mask)
            {
                char ch = map.AtCell(cell);
                if (LevelMap.IsSolid(ch) || LevelMap.IsVoid(ch) || ch == 'G' || ch == 'X') return false;
                if (crates.Contains(cell)) return false;
                int ci = chips.IndexOf(cell);
                if (ci >= 0 && ((mask >> ci) & 1) == 0) return false;
                return true;
            }

            var startState = new State { Player = players[0], Crates = new List<Vector2Int>(crates0), Mask = 0 };
            var visited = new Dictionary<ulong, int>();
            var states = new List<State>();
            var parents = new List<int>();
            var moves = new List<Move>();
            var queue = new Queue<int>();
            states.Add(startState); parents.Add(-1); moves.Add(default);
            visited[Encode(startState.Player, startState.Crates, 0)] = 0;
            queue.Enqueue(0);

            while (queue.Count > 0 && states.Count < maxStates)
            {
                int si = queue.Dequeue();
                var s = states[si];
                if (map.AtCell(s.Player) == 'X')
                {
                    result.Solved = true;
                    var path = new List<Move>();
                    for (int i = si; parents[i] >= 0; i = parents[i]) path.Add(moves[i]);
                    path.Reverse();
                    result.Moves = path;
                    foreach (var m in path) if (m.Push) result.PushCount++;
                    break;
                }
                foreach (var d in Dirs)
                {
                    var next = s.Player + d;
                    var crates = s.Crates;
                    bool push = false;
                    int crateIndex = crates.IndexOf(next);
                    if (crateIndex >= 0)
                    {
                        var beyond = next + d;
                        if (!CrateCanEnter(beyond, crates, s.Mask)) continue;
                        crates = new List<Vector2Int>(crates) { [crateIndex] = beyond };
                        push = true;
                    }
                    if (!Walkable(next, crates, s.Mask)) continue;
                    int mask = s.Mask;
                    int chipIndex = chips.IndexOf(next);
                    if (chipIndex >= 0) mask |= 1 << chipIndex;
                    ulong key = Encode(next, crates, mask);
                    if (visited.ContainsKey(key)) continue;
                    visited[key] = states.Count;
                    states.Add(new State { Player = next, Crates = crates, Mask = mask });
                    parents.Add(si);
                    moves.Add(new Move { Dir = d, Push = push });
                    queue.Enqueue(states.Count - 1);
                }
            }
            result.ExploredStates = states.Count;
            return result;
        }

        struct State
        {
            public Vector2Int Player;
            public List<Vector2Int> Crates;
            public int Mask;
        }
    }
}

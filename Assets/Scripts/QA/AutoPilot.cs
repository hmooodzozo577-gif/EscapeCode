using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EscapeCode
{
    public class AutoPilotResult
    {
        public bool Completed;
        public bool Failed;
        public FailReason FailReason;
        public string Error = "";
        public float Duration;
        public int Steps;
        public int PlannedSteps;
        public int SafetyWaits;
        public int Retreats;
        public string Where = "";
    }

    /// <summary>
    /// QA autopilot: solves the level map with <see cref="PuzzleSolver"/> and drives ECHO through the real
    /// physics/gameplay code by injecting keyboard directions (<see cref="InputReader.OverrideMove"/>).
    /// It predicts each drone's position and facing and waits (or steps back) instead of entering its scan
    /// cone or warning ring.
    /// Used by the -autotest build mode and the PlayMode tests; never active in normal play.
    /// </summary>
    public static class AutoPilot
    {
        const float StepTimeout = 3.5f;

        public static IEnumerator Play(LevelManager level, AutoPilotResult result, float timeout = 150f)
        {
            float start = Time.time;
            if (level == null || level.mapAsset == null || level.player == null)
            {
                result.Error = "level not configured";
                yield break;
            }
            var map = LevelMap.Parse(level.mapAsset.text);
            var solution = PuzzleSolver.Solve(map);
            if (!solution.Solved)
            {
                result.Error = "map not solvable";
                yield break;
            }
            result.PlannedSteps = solution.Moves.Count;
            var player = level.player;
            Vector2Int cell = player.Cell;
            Vector2Int previous = cell;

            foreach (var move in solution.Moves)
            {
                if (level.State != LevelState.Playing) break;
                Vector2Int target = cell + move.Dir;

                float waitStart = Time.time;
                while (level.State == LevelState.Playing && !SafeToEnter(target))
                {
                    result.SafetyWaits++;
                    InputReader.OverrideMove = Vector2Int.zero;
                    // the drone is coming for the cell ECHO waits in: step back if that cell is (only just) safe
                    if (InDanger(GridUtil.CellCenter(cell), 0.7f, 0.15f, 3f) && previous != cell
                        && !InDanger(GridUtil.CellCenter(previous), 0.8f, 0.05f, 1f))
                    {
                        result.Retreats++;
                        yield return MoveTo(player, cell, previous, level);
                        while (level.State == LevelState.Playing && !SafeToEnter(cell)) yield return null;
                        yield return MoveTo(player, previous, cell, level);
                    }
                    if (Time.time - waitStart > 25f) break;
                    yield return null;
                }
                if (level.State != LevelState.Playing) break;

                bool reached = false;
                yield return MoveTo(player, cell, target, level, ok => reached = ok);
                if (!reached && level.State == LevelState.Playing)
                {
                    result.Error = $"stuck moving {move} from {cell} to {target}";
                    break;
                }
                previous = cell;
                cell = target;
                result.Steps++;
                if (Time.time - start > timeout)
                {
                    result.Error = "timeout";
                    break;
                }
            }
            InputReader.OverrideMove = Vector2Int.zero;
            float settle = 0f;
            while (level.State == LevelState.Playing && settle < 2f)
            {
                settle += Time.deltaTime;
                yield return null;
            }
            InputReader.OverrideMove = null;
            result.Completed = level.State == LevelState.Completed;
            result.Failed = level.State == LevelState.Failed;
            result.FailReason = level.LastFailReason;
            result.Duration = Time.time - start;
            result.Where = $"cell {cell}, previous {previous}, step {result.Steps}/{result.PlannedSteps}";
            if (!result.Completed && !result.Failed && string.IsNullOrEmpty(result.Error)) result.Error = "did not reach exit";
        }

        static IEnumerator MoveTo(PlayerMovement player, Vector2Int from, Vector2Int to, LevelManager level, System.Action<bool> done = null)
        {
            Vector2Int dir = to - from;
            Vector2 center = GridUtil.CellCenter(to);
            float t = 0f;
            bool ok = false;
            while (t < StepTimeout && level.State == LevelState.Playing)
            {
                Vector2 pos = player.Body.position;
                float along = Vector2.Dot(center - pos, (Vector2)dir);
                if (along <= 0.06f)
                {
                    ok = true;
                    break;
                }
                InputReader.OverrideMove = dir;
                t += Time.deltaTime;
                yield return null;
            }
            InputReader.OverrideMove = Vector2Int.zero;
            done?.Invoke(ok || level.State != LevelState.Playing);
        }

        static bool SafeToEnter(Vector2Int target) => !InDanger(GridUtil.CellCenter(target), 1.2f, 0.35f, 6f);

        /// <summary>
        /// True if any drone would detect <paramref name="point"/> (scan cone, warning ring or contact) within
        /// <paramref name="horizon"/> seconds, using the drone's own detection rule widened by <paramref name="margin"/> tiles
        /// and <paramref name="extraAngle"/> degrees.
        /// </summary>
        static bool InDanger(Vector2 point, float horizon, float margin, float extraAngle)
        {
            foreach (var drone in SecurityDrone.All)
            {
                if (drone == null || drone.decorative) continue;
                for (float t = 0f; t <= horizon; t += 0.1f)
                    if (drone.WouldDetect(point, t, margin, extraAngle)) return true;
            }
            return false;
        }
    }
}

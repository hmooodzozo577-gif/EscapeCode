namespace EscapeCode
{
    /// <summary>Physics layer indices. Names are created by the editor ProjectBuilder (TagManager).</summary>
    public static class Layers
    {
        public const int Player = 8;
        public const int Walls = 9;
        public const int Crates = 10;
        public const int Gates = 11;
        public const int Interactables = 12;
        public const int Drones = 13;
        public const int CrateBlockers = 14;

        public static readonly string[] Names =
        {
            "Player", "Walls", "Crates", "Gates", "Interactables", "Drones", "CrateBlockers"
        };

        /// <summary>Solid things a crate can never be pushed into.</summary>
        public const int CrateSolidMask = (1 << Walls) | (1 << Crates) | (1 << Gates);

        /// <summary>Trigger volumes that also refuse crates (uncollected chips, gate doorway, exit).</summary>
        public const int CrateTriggerMask = 1 << CrateBlockers;

        public const int DoorwayOccupantMask = (1 << Player) | (1 << Crates);

        /// <summary>Things a drone cannot see through (walls, pillars, decorations, closed gates).</summary>
        public const int SightBlockMask = (1 << Walls) | (1 << Gates);
    }

    /// <summary>Sorting orders (single "Default" sorting layer, y-sorted by the camera's custom axis).</summary>
    public static class SortOrder
    {
        public const int Floor = -100;
        public const int FloorGlow = -95;
        public const int FloorDecor = -80;
        public const int Walls = -60;
        public const int Gate = -58;
        public const int Shadow = -50;
        public const int Cone = -45;
        public const int Objects = 0;
        public const int Flying = 20;
        public const int Effects = 50;
    }

    public static class SceneNames
    {
        public const string MainMenu = "MainMenu";
        public const string Victory = "Victory";

        public static string Level(int number) => $"Level{number:00}";
    }

    public static class GameColors
    {
        public static readonly UnityEngine.Color Cyan = new UnityEngine.Color(0.243f, 0.91f, 1f);
        public static readonly UnityEngine.Color Red = new UnityEngine.Color(1f, 0.23f, 0.29f);
        public static readonly UnityEngine.Color Gold = new UnityEngine.Color(1f, 0.8f, 0.2f);
        public static readonly UnityEngine.Color Text = new UnityEngine.Color(0.92f, 0.96f, 1f);
        public static readonly UnityEngine.Color TextDim = new UnityEngine.Color(0.62f, 0.7f, 0.82f);
    }
}

using UnityEngine;

namespace EscapeCode
{
    /// <summary>
    /// Tracks the current level's objectives: collected chips versus the required amount and the state of
    /// every pressure plate. Gates and the HUD listen to <see cref="Changed"/>.
    /// </summary>
    public class ObjectiveManager : MonoBehaviour
    {
        public int requiredChips;
        public PressurePlate[] plates = new PressurePlate[0];

        public int CollectedChips { get; private set; }
        public event System.Action Changed;
        public static event System.Action<int, int> ChipCollected;

        public bool ChipsComplete => CollectedChips >= requiredChips;

        public bool PlatesComplete
        {
            get
            {
                foreach (var p in plates)
                    if (p != null && !p.IsActive) return false;
                return true;
            }
        }

        public bool AllComplete => ChipsComplete && PlatesComplete;

        void OnEnable()
        {
            foreach (var p in plates)
                if (p != null) p.Changed += OnPlateChanged;
        }

        void OnDisable()
        {
            foreach (var p in plates)
                if (p != null) p.Changed -= OnPlateChanged;
        }

        void OnPlateChanged(PressurePlate plate, bool active) => Changed?.Invoke();

        public void RegisterChip(CodeChip chip)
        {
            CollectedChips++;
            ChipCollected?.Invoke(CollectedChips, requiredChips);
            Changed?.Invoke();
        }

        /// <summary>Localization key + format arguments describing the next thing the player should do.</summary>
        public string CurrentObjectiveKey(out object[] args)
        {
            args = null;
            if (!ChipsComplete)
            {
                if (requiredChips <= 1) return "objective.chip";
                args = new object[] { CollectedChips, requiredChips };
                return "objective.chips";
            }
            if (!PlatesComplete) return "objective.plate";
            return "objective.exit";
        }
    }
}

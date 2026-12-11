using UnityEngine;

namespace EscapeCode
{
    /// <summary>Level completes when ECHO physically enters this volume (it lies behind the security gate).</summary>
    [RequireComponent(typeof(Collider2D))]
    public class ExitTrigger : MonoBehaviour
    {
        void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            var level = LevelManager.Instance;
            if (level != null) level.CompleteLevel();
        }
    }
}

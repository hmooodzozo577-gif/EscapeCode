using UnityEngine;

namespace EscapeCode
{
    /// <summary>Gentle vertical bobbing (hovering drones, collectible chips, menu decorations).</summary>
    public class Bob : MonoBehaviour
    {
        public float amplitude = 0.06f;
        public float frequency = 1.6f;
        public bool unscaledTime;

        Vector3 basePosition;
        float phase;

        void Awake()
        {
            basePosition = transform.localPosition;
            phase = Random.value * Mathf.PI * 2f;
        }

        void Update()
        {
            float t = unscaledTime ? Time.unscaledTime : Time.time;
            transform.localPosition = basePosition + Vector3.up * (Mathf.Sin(t * frequency * Mathf.PI * 2f + phase) * amplitude);
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace EscapeCode
{
    /// <summary>Fixed orthographic camera that frames the level and adapts to the window aspect ratio.</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFitter : MonoBehaviour
    {
        public Rect levelBounds = new Rect(0, 0, 30, 17);
        [Tooltip("1080 / (2 * 64): 32px art shown at exactly 2x on a 1080p screen.")]
        public float baseOrthographicSize = 8.4375f;
        public float margin = 0.25f;

        Camera cam;
        int lastWidth, lastHeight;
        float shakeTime, shakeStrength;

        void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.transparencySortMode = TransparencySortMode.CustomAxis;
            cam.transparencySortAxis = Vector3.up;
            Fit();
        }

        void LateUpdate()
        {
            if (Screen.width != lastWidth || Screen.height != lastHeight) Fit();
            var center = new Vector3(levelBounds.center.x, levelBounds.center.y, -10f);
            if (shakeTime > 0f)
            {
                shakeTime -= Time.unscaledDeltaTime;
                center += (Vector3)(Random.insideUnitCircle * shakeStrength * Mathf.Clamp01(shakeTime * 4f));
            }
            transform.position = center;
        }

        public void Shake(float duration = 0.35f, float strength = 0.12f)
        {
            shakeTime = duration;
            shakeStrength = strength;
        }

        void Fit()
        {
            lastWidth = Screen.width;
            lastHeight = Screen.height;
            float aspect = lastHeight > 0 ? (float)lastWidth / lastHeight : 16f / 9f;
            float needH = levelBounds.height * 0.5f + margin;
            float needW = (levelBounds.width * 0.5f + margin) / aspect;
            cam.orthographicSize = Mathf.Max(baseOrthographicSize, needH, needW);
        }
    }
}

using UnityEngine;

namespace EscapeCode
{
    /// <summary>Plays a sprite-sheet effect once (or looping) at a world position and cleans itself up.</summary>
    public class FxAnimation : MonoBehaviour
    {
        Sprite[] frames;
        float fps;
        bool loop;
        float time;
        SpriteRenderer spriteRenderer;

        public static FxAnimation Play(Sprite[] frames, float fps, Vector2 position, int sortingOrder, bool loop = false, float scale = 1f)
        {
            if (frames == null || frames.Length == 0) return null;
            var go = new GameObject("Fx");
            go.transform.position = position;
            go.transform.localScale = Vector3.one * scale;
            var fx = go.AddComponent<FxAnimation>();
            fx.frames = frames;
            fx.fps = Mathf.Max(1f, fps);
            fx.loop = loop;
            fx.spriteRenderer = go.AddComponent<SpriteRenderer>();
            fx.spriteRenderer.sprite = frames[0];
            fx.spriteRenderer.sortingOrder = sortingOrder;
            return fx;
        }

        void Update()
        {
            time += Time.deltaTime;
            int index = (int)(time * fps);
            if (index >= frames.Length)
            {
                if (!loop)
                {
                    Destroy(gameObject);
                    return;
                }
                index %= frames.Length;
            }
            spriteRenderer.sprite = frames[index];
        }
    }
}

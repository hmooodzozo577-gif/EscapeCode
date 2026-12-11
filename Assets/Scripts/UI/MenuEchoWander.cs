using UnityEngine;

namespace EscapeCode
{
    /// <summary>Decorative ECHO for the animated main-menu laboratory: walks between points and idles.</summary>
    public class MenuEchoWander : MonoBehaviour
    {
        public Vector2[] points = new Vector2[0];
        public float speed = 2.2f;
        public float pauseTime = 1.8f;

        int index;
        float wait = 1f;

        void Update()
        {
            if (points.Length < 2) return;
            if (wait > 0f)
            {
                wait -= Time.unscaledDeltaTime;
                return;
            }
            Vector2 target = points[index];
            Vector2 pos = transform.position;
            // move along one axis at a time so the robot keeps its four-directional look
            Vector2 next = Mathf.Abs(target.x - pos.x) > 0.01f
                ? new Vector2(Mathf.MoveTowards(pos.x, target.x, speed * Time.unscaledDeltaTime), pos.y)
                : new Vector2(pos.x, Mathf.MoveTowards(pos.y, target.y, speed * Time.unscaledDeltaTime));
            transform.position = next;
            if ((next - target).sqrMagnitude < 0.0001f)
            {
                index = (index + 1) % points.Length;
                wait = pauseTime;
            }
        }
    }
}

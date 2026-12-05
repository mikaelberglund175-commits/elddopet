using UnityEngine;

namespace Elddopet
{
    /// <summary>A mosquito that drifts across the screen now and then. Its buzz pans and swells with it. Tap to swat.</summary>
    public class Mosquito : MonoBehaviour
    {
        SpriteRenderer sr;
        float nextVisit;
        float life;
        bool flying;
        Vector2 from, to;
        float wobbleSeed;
        public System.Action<Vector3> OnSwat;

        void Start()
        {
            sr = Res.Make("mosquito_0", transform, Vector3.zero, 100);
            sr.enabled = false;
            transform.localScale = Vector3.one * 1.6f;
            nextVisit = Time.time + Random.Range(5f, 12f);
        }

        void Update()
        {
            if (!flying)
            {
                Sfx.Loop("mosquito_loop", 0f);
                if (Time.time > nextVisit) Begin();
                return;
            }

            life += Time.deltaTime;
            float t = life / 7f;
            if (t >= 1f) { End(); return; }
            Vector2 p = Vector2.Lerp(from, to, t);
            p += new Vector2(Mathf.Sin(life * 3.1f + wobbleSeed) * 1.2f, Mathf.Sin(life * 4.7f + wobbleSeed * 2f) * 1.5f);
            transform.position = new Vector3(p.x, p.y, 0);
            sr.sprite = Res.Sprite(((int)(Time.time * 30f) & 1) == 0 ? "mosquito_0" : "mosquito_1");
            sr.flipX = to.x < from.x;

            // closer to the middle of the path = closer to your ear
            float near = Mathf.Sin(t * Mathf.PI);
            Sfx.Loop("mosquito_loop", 0.08f + 0.5f * near * near, 0.95f + near * 0.12f, Mathf.Clamp(p.x / 5.5f, -1f, 1f));
            transform.localScale = Vector3.one * (1.2f + near * 1.4f);
        }

        void Begin()
        {
            flying = true;
            life = 0f;
            wobbleSeed = Random.Range(0f, 10f);
            bool leftToRight = Random.value < 0.5f;
            from = new Vector2(leftToRight ? -7f : 7f, Random.Range(-2f, 6f));
            to = new Vector2(leftToRight ? 7f : -7f, Random.Range(-2f, 6f));
            sr.enabled = true;
        }

        void End()
        {
            flying = false;
            sr.enabled = false;
            nextVisit = Time.time + Random.Range(10f, 22f);
        }

        /// <summary>Returns true if the tap hit the mosquito.</summary>
        public bool TrySwat(Vector2 world)
        {
            if (!flying) return false;
            if (Vector2.Distance(world, transform.position) > 1.3f) return false;
            Sfx.Play("splat", 0.5f, 0.2f);
            OnSwat?.Invoke(transform.position);
            End();
            return true;
        }

        void OnDestroy() { Sfx.Loop("mosquito_loop", 0f); }
    }
}

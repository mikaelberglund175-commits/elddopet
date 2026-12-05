using System.Collections.Generic;
using UnityEngine;

namespace Elddopet
{
    /// <summary>Tiny pooled sprite particle system: smoke, embers, snow, sparkles.</summary>
    public class Fx : MonoBehaviour
    {
        class P
        {
            public SpriteRenderer sr;
            public Vector2 vel;
            public float life, maxLife, grow, startScale;
            public Color col;
            public bool fade = true;
            public float wobble;
        }

        readonly List<P> live = new List<P>();
        readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();

        SpriteRenderer Get(string sprite, int order)
        {
            var sr = pool.Count > 0 ? pool.Pop() : new GameObject("p").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform, false);
            sr.gameObject.SetActive(true);
            sr.sprite = Res.Sprite(sprite);
            sr.sortingOrder = order;
            return sr;
        }

        public void Spawn(string sprite, Vector2 pos, Vector2 vel, float life, float scale, float grow, Color col, int order, float wobble = 0f)
        {
            if (live.Count > 260) return;
            var p = new P
            {
                sr = Get(sprite, order),
                vel = vel,
                life = life,
                maxLife = life,
                startScale = scale,
                grow = grow,
                col = col,
                wobble = wobble
            };
            p.sr.transform.position = pos;
            p.sr.transform.localScale = Vector3.one * scale;
            p.sr.color = col;
            live.Add(p);
        }

        public void Smoke(Vector2 pos, float amount)
        {
            float g = Random.Range(0.55f, 0.8f);
            Spawn("smoke", pos + Random.insideUnitCircle * 0.3f, new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(1.2f, 2.0f)),
                Random.Range(1.4f, 2.4f), 0.6f, 1.4f, new Color(g, g, g, 0.35f + 0.4f * amount), 90, 0.6f);
        }

        public void Ember(Vector2 pos)
        {
            Spawn("pixel", pos, new Vector2(Random.Range(-0.8f, 0.8f), Random.Range(2.5f, 5f)), Random.Range(0.5f, 1.2f), 0.8f, -0.4f,
                new Color(1f, Random.Range(0.5f, 0.85f), 0.2f, 1f), 88, 2f);
        }

        public void Sparkle(Vector2 pos, Color c)
        {
            for (int i = 0; i < 10; i++)
            {
                var v = Random.insideUnitCircle.normalized * Random.Range(2f, 4f);
                Spawn("pixel", pos, v, 0.6f, 1f, -0.8f, c, 95);
            }
        }

        public void Snow(float xRange, float top)
        {
            Spawn("pixel", new Vector2(Random.Range(-xRange, xRange), top), new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(-1.5f, -0.8f)),
                14f, Random.Range(0.6f, 1.1f), 0f, new Color(1f, 1f, 1f, 0.9f), 85, 0.8f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i];
                p.life -= dt;
                if (p.life <= 0f)
                {
                    p.sr.gameObject.SetActive(false);
                    pool.Push(p.sr);
                    live.RemoveAt(i);
                    continue;
                }
                var t = p.sr.transform;
                Vector2 pos = t.position;
                pos += p.vel * dt;
                if (p.wobble > 0) pos.x += Mathf.Sin((p.maxLife - p.life) * 3f + i) * p.wobble * dt;
                t.position = pos;
                float age = 1f - p.life / p.maxLife;
                t.localScale = Vector3.one * Mathf.Max(0.05f, p.startScale + p.grow * age);
                var c = p.col;
                if (p.fade) c.a *= 1f - age;
                p.sr.color = c;
            }
        }
    }
}

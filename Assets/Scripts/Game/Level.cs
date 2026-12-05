using System.Collections.Generic;
using UnityEngine;

namespace Elddopet
{
    /// <summary>
    /// Shared grill logic: heat from blowing, glowing coals, flames, smoke, sizzle, cooking, tapping and scoring.
    /// Each level subclass builds its grill and food and adds its own motion rules.
    /// </summary>
    public abstract class Level : MonoBehaviour
    {
        public LevelInfo info;
        public float Heat = 0.15f;
        public int Score;
        public float TimeLeft;
        public bool Running;
        public int Perfects, Fails, Served;

        protected float heatFloor = 0.12f;
        protected float heatDecay = 0.08f;
        protected float cookSpeed = 0.2f;     // cook units per second at full local heat
        protected Vector2 hotCenter;
        protected Vector2 hotSize = new Vector2(2.5f, 2f);
        protected readonly List<FoodItem> items = new List<FoodItem>();
        protected Fx fx;
        protected Mosquito mosquito;
        protected bool useSizzle = true;
        protected bool flamesOnCoals = true;

        public static readonly Vector3 GrillCenter = new Vector3(0f, -3.6f, 0f);

        class Coal { public SpriteRenderer sr; public float phase; }
        readonly List<Coal> coals = new List<Coal>();
        readonly List<SpriteRenderer> flames = new List<SpriteRenderer>();
        float smokeAcc, emberAcc;

        public virtual float FlareLine => 0.8f;
        public float Flare => Mathf.Clamp01((Heat - FlareLine) / (1f - FlareLine));
        public virtual string Warning => Flare > 0.05f ? "Flammor!" : null;

        public void Begin(LevelInfo li)
        {
            info = li;
            TimeLeft = li.time;
            fx = new GameObject("fx").AddComponent<Fx>();
            fx.transform.SetParent(transform, false);
            Build();
            if (li.mosquitoes)
            {
                mosquito = new GameObject("mosquito").AddComponent<Mosquito>();
                mosquito.transform.SetParent(transform, false);
                mosquito.OnSwat = p => { AddScore(15, p, "Smack! +15", new Color(1f, 0.9f, 0.4f)); };
            }
            MotionInput.I.Flick += OnFlick;
        }

        protected virtual void OnDestroy()
        {
            if (MotionInput.I != null) MotionInput.I.Flick -= OnFlick;
            Sfx.Loop("sizzle_loop", 0f);
            Sfx.Loop("blow_roar_loop", 0f);
            Sfx.Loop("fire_loop", 0f);
        }

        protected abstract void Build();
        protected virtual void Tick(float dt) { }
        protected virtual void OnFlick() { }
        protected virtual void OnTapItem(FoodItem f) { Serve(f); }
        protected virtual void OnServed(FoodItem f) { }
        protected virtual float HeatGain(float blow) => blow;

        public virtual float HeatAt(Vector2 p)
        {
            Vector2 d = p - hotCenter;
            float e = (d.x * d.x) / (hotSize.x * hotSize.x) + (d.y * d.y) / (hotSize.y * hotSize.y);
            float zone = Mathf.Exp(-e * 1.3f);
            return Heat * Mathf.Lerp(0.12f, 1f, zone);
        }

        // ------------------------------------------------------------------ building helpers
        protected void Background(int id)
        {
            var sr = Res.Make("bg_" + id, transform, Vector3.zero, 0);
            var cam = Camera.main;
            float h = cam.orthographicSize * 2f, w = h * cam.aspect;
            float s = Mathf.Max(w / (sr.sprite.bounds.size.x), h / (sr.sprite.bounds.size.y));
            sr.transform.localScale = Vector3.one * s;
        }

        protected void SpawnCoals(int count, Vector2 center, Vector2 radius, Vector2 bounds)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 p;
                if (i < count * 0.8f) p = center + Vector2.Scale(Random.insideUnitCircle, radius);
                else p = (Vector2)GrillCenter + Vector2.Scale(Random.insideUnitCircle, bounds);
                var sr = Res.Make("coal", transform, p, 20);
                sr.transform.localScale = Vector3.one * Random.Range(0.8f, 1.3f);
                sr.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0, 360));
                coals.Add(new Coal { sr = sr, phase = Random.Range(0f, 10f) });
            }
            for (int i = 0; i < 9; i++)
            {
                var f = Res.Make("flame_0", transform, Vector3.zero, 35, 0f);
                f.enabled = false;
                flames.Add(f);
            }
        }

        protected FoodItem MakeFood(string sprite, string marksSprite, Vector2 pos, int sides, float rate, int order)
        {
            var go = new GameObject(sprite);
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            var f = go.AddComponent<FoodItem>();
            f.Init(sides, rate);
            var vis = new GameObject("visual").transform;
            vis.SetParent(go.transform, false);
            f.visual = vis;
            f.body = Res.Make(sprite, vis, Vector3.zero, order);
            if (marksSprite != null) f.marks = Res.Make(marksSprite, vis, Vector3.zero, order + 1);
            f.dot = Res.Make("pixel", go.transform, new Vector3(0, f.body.sprite.bounds.extents.y + 0.35f, 0), 80);
            f.dot.transform.localScale = Vector3.one * 1.6f;
            items.Add(f);
            Sfx.Play("sizzle_burst", 0.4f * Mathf.Clamp01(HeatAt(pos) * 2f + 0.2f));
            return f;
        }

        // ------------------------------------------------------------------ loop
        void Update()
        {
            float dt = Time.deltaTime;
            if (!Running)
            {
                Visuals(dt, 0f);
                return;
            }

            float blow = MicInput.I.Blow;
            Heat += (HeatGain(blow) * 0.85f - heatDecay - Heat * 0.04f) * dt;
            Heat = Mathf.Clamp(Heat, heatFloor, 1f);

            TimeLeft -= dt;
            Cook(dt);
            Tick(dt);
            Visuals(dt, blow);
            HandleTap();

            if (TimeLeft <= 0f)
            {
                TimeLeft = 0f;
                Running = false;
                Game.I.LevelFinished(this);
            }
        }

        protected virtual void Cook(float dt)
        {
            foreach (var f in items)
            {
                if (f.served) continue;
                float h = HeatAt(f.transform.position);
                float flare = h > FlareLine ? 2.2f : 1f;
                f.cook[f.down] += h * f.rate * cookSpeed * flare * dt;
                // the other sides warm a little from the air above the grill
                if (f.sides > 1)
                    for (int s = 0; s < f.sides; s++)
                        if (s != f.down) f.cook[s] += h * f.rate * cookSpeed * 0.04f * dt;
            }
        }

        protected virtual void Visuals(float dt, float blow)
        {
            // coals glow with local heat, flicker, and brighten while you blow
            foreach (var c in coals)
            {
                float h = HeatAt(c.sr.transform.position);
                float flick = 0.85f + 0.15f * Mathf.Sin(Time.time * (3f + blow * 9f) + c.phase) + blow * 0.15f;
                float g = Mathf.Clamp01(h * 1.25f * flick);
                Color dark = new Color(0.2f, 0.18f, 0.17f);
                Color hot = new Color(1f, 0.42f, 0.12f);
                Color white = new Color(1f, 0.92f, 0.55f);
                c.sr.color = g < 0.65f ? Color.Lerp(dark, hot, g / 0.65f) : Color.Lerp(hot, white, (g - 0.65f) / 0.35f);
            }

            // flames lick up through the grate when it gets really hot
            if (flamesOnCoals && coals.Count > 0)
            {
                float f = Mathf.Clamp01((Heat - 0.62f) / 0.38f);
                int n = Mathf.RoundToInt(f * flames.Count);
                for (int i = 0; i < flames.Count; i++)
                {
                    var fl = flames[i];
                    if (i < n)
                    {
                        if (!fl.enabled || Random.value < dt * 2f)
                        {
                            var c = coals[Random.Range(0, Mathf.Max(1, (int)(coals.Count * 0.8f)))];
                            fl.transform.position = c.sr.transform.position;
                        }
                        fl.enabled = true;
                        fl.sprite = Res.Sprite("flame_" + ((int)(Time.time * 12f + i) % 3), 0f);
                        float s = (0.5f + f * 0.9f) * (0.8f + 0.2f * Mathf.Sin(Time.time * 17f + i));
                        fl.transform.localScale = new Vector3(s * 0.8f, s, 1f);
                        fl.color = new Color(1f, 1f, 1f, 0.85f);
                    }
                    else fl.enabled = false;
                }
            }

            // smoke from the food, more when the underside is getting dark
            float smokeRate = 0f;
            float sizzle = 0f;
            foreach (var f in items)
            {
                if (f.served) continue;
                float h = HeatAt(f.transform.position);
                sizzle += h;
                float s = Mathf.Clamp01((f.cook[f.down] - 0.8f) * 1.6f) * (0.4f + h);
                smokeRate += s * 3f;
                if (Random.value < s * dt * 4f) fx.Smoke(f.transform.position, s);
            }
            smokeAcc += (0.5f + Heat * 1.5f) * dt;
            if (coals.Count > 0 && smokeAcc > 1f)
            {
                smokeAcc = 0f;
                fx.Smoke(coals[Random.Range(0, coals.Count)].sr.transform.position, 0.1f);
            }

            // embers when blowing
            emberAcc += blow * 25f * dt;
            while (emberAcc > 1f && coals.Count > 0)
            {
                emberAcc -= 1f;
                fx.Ember(coals[Random.Range(0, coals.Count)].sr.transform.position);
            }

            if (useSizzle) Sfx.Loop("sizzle_loop", Mathf.Clamp01(sizzle * 0.35f) * (Running ? 1f : 0.3f), 0.9f + Heat * 0.25f);
            Sfx.Loop("blow_roar_loop", blow * 0.55f, 0.8f + blow * 0.4f);
            if (flamesOnCoals) Sfx.Loop("fire_loop", Mathf.Clamp01((Heat - 0.3f) * 0.6f) + Flare * 0.4f);
        }

        void HandleTap()
        {
            if (!Input.GetMouseButtonDown(0)) return;
            Vector2 screen = Input.mousePosition;
            if (Game.I.IsOverUI(screen)) return;
            Vector2 w = Camera.main.ScreenToWorldPoint(screen);
            if (mosquito != null && mosquito.TrySwat(w)) return;
            FoodItem best = null;
            float bestD = 999f;
            foreach (var f in items)
            {
                if (f.served) continue;
                float d = TapDistance(f, w);
                if (d < f.tapRadius && d < bestD) { best = f; bestD = d; }
            }
            if (best != null) OnTapItem(best);
        }

        protected virtual float TapDistance(FoodItem f, Vector2 w) => Vector2.Distance(f.transform.position, w);

        // ------------------------------------------------------------------ scoring
        public void Serve(FoodItem f)
        {
            int pts = f.Score(out string verdict, out bool perfect, out bool failed);
            f.served = true;
            Served++;
            if (perfect) { Perfects++; Sfx.Play("perfect", 0.7f); fx.Sparkle(f.transform.position, new Color(1f, 0.95f, 0.5f)); }
            else if (failed) { Fails++; Sfx.Play("fail", 0.5f); }
            Sfx.Play(ServeSound, 0.6f);
            Color col = perfect ? new Color(0.5f, 1f, 0.4f) : failed ? new Color(1f, 0.45f, 0.35f) : Color.white;
            AddScore(pts, f.transform.position, verdict + (pts >= 0 ? " +" : " ") + pts, col);
            items.Remove(f);
            f.gameObject.AddComponent<FlyAway>();
            OnServed(f);
        }

        protected virtual string ServeSound => "serve";

        public void AddScore(int pts, Vector3 at, string text, Color col)
        {
            Score = Mathf.Max(0, Score + pts);
            Game.I.Popup(at, text, col);
        }

        public int Stars => Score >= info.star3 ? 3 : Score >= info.star2 ? 2 : Score >= info.star1 ? 1 : 0;
    }
}

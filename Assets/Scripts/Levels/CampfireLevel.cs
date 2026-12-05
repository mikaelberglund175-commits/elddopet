using System.Collections.Generic;
using UnityEngine;

namespace Elddopet
{
    /// <summary>Bana 4: marshmallows on sticks over a campfire at night.
    /// Gentle blowing feeds the fire; a hard blow does not, and it puts out a burning marshmallow.
    /// Tilting toward/away moves the sticks closer to or further from the flames.</summary>
    public class CampfireLevel : Level
    {
        static readonly Vector2 FireBase = new Vector2(0f, -6.6f);
        const float HardBlow = 0.72f;

        class Stick
        {
            public SpriteRenderer stick;
            public FoodItem mm;
            public SpriteRenderer fire;
            public Vector2 anchor;
            public float x, offset, respawn;
            public float hardBlowTime;
        }

        readonly List<Stick> sticks = new List<Stick>();
        readonly List<SpriteRenderer> fireFlames = new List<SpriteRenderer>();
        SpriteRenderer glow;
        float distance = 3.5f;
        float emberAcc;

        float FlameTip => FireBase.y + 1.0f + Heat * 3.4f;

        protected override void Build()
        {
            Background(4);
            useSizzle = false;
            flamesOnCoals = false;
            heatFloor = 0.2f;
            heatDecay = 0.11f;
            cookSpeed = 0.13f;

            glow = Res.Make("smoke", transform, FireBase + new Vector2(0, 1.5f), 5);
            glow.transform.localScale = Vector3.one * 9f;
            var fire = Res.Make("campfire", transform, FireBase, 30);
            fire.transform.localScale = Vector3.one * 1.15f;
            for (int i = 0; i < 7; i++)
            {
                var f = Res.Make("flame_0", transform, FireBase + new Vector2((i - 3) * 0.45f, 0.4f), 50, 0f);
                fireFlames.Add(f);
            }

            float[] xs = { -2.4f, 0f, 2.4f };
            float[] offs = { 0.5f, -0.2f, 0.9f };
            Vector2[] anchors = { new Vector2(-8f, -16f), new Vector2(1.5f, -17f), new Vector2(8f, -16f) };
            for (int i = 0; i < 3; i++)
            {
                var s = new Stick { x = xs[i], offset = offs[i], anchor = anchors[i] };
                s.stick = Res.Make("stick", transform, Vector3.zero, 45, 1f);
                sticks.Add(s);
                SpawnMallow(s);
            }
        }

        void SpawnMallow(Stick s)
        {
            Vector2 p = new Vector2(s.x, MallowY(s));
            var f = MakeFood("marshmallow", null, p, 1, Random.Range(0.9f, 1.1f), 60);
            f.tapRadius = 1.3f;
            f.transform.localScale = Vector3.one * 1.3f;
            s.mm = f;
            s.fire = Res.Make("flame_0", f.transform, new Vector3(0, 0.25f, 0), 62, 0f);
            s.fire.enabled = false;
        }

        float MallowY(Stick s) => FireBase.y + 2.2f + distance + s.offset;

        protected override float HeatGain(float blow) => blow < HardBlow ? blow : 0.15f;

        public override float HeatAt(Vector2 p)
        {
            float side = Mathf.Exp(-(p.x * p.x) / 9f);
            float above = p.y - FlameTip;
            if (above < 0f) return Heat * 1.5f * side;
            return Heat * Mathf.Exp(-above * 0.7f) * side;
        }

        public override string Warning
        {
            get
            {
                foreach (var s in sticks) if (s.mm != null && s.mm.onFire) return "Den brinner! Blås hårt!";
                return null;
            }
        }

        protected override void Tick(float dt)
        {
            float target = Mathf.Lerp(5.2f, 0.4f, (MotionInput.I.TiltY + 1f) * 0.5f);
            distance = Mathf.Lerp(distance, target, 1f - Mathf.Exp(-4f * dt));
            float blow = MicInput.I.Raw;

            foreach (var s in sticks)
            {
                if (s.mm == null)
                {
                    s.respawn -= dt;
                    if (s.respawn <= 0f) SpawnMallow(s);
                    PlaceStick(s, new Vector2(s.x, MallowY(s)));
                    continue;
                }
                var f = s.mm;
                Vector2 p = new Vector2(s.x + Mathf.Sin(Time.time * 1.3f + s.offset * 5f) * 0.08f, MallowY(s));
                f.transform.position = p;
                f.transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 2f + s.x) * 6f);
                PlaceStick(s, p);

                bool inFlames = p.y < FlameTip;
                if (!f.onFire)
                {
                    float chance = 0f;
                    if (inFlames && f.cook[0] > 0.85f) chance = 0.9f;
                    else if (f.cook[0] > 1.2f && HeatAt(p) > 0.45f) chance = 0.4f;
                    if (Random.value < chance * dt)
                    {
                        f.onFire = true;
                        f.fireTime = 0f;
                        Sfx.Play("flame_flare", 0.6f);
                    }
                }
                else
                {
                    f.fireTime += dt;
                    f.cook[0] += 0.55f * dt;
                    s.hardBlowTime = blow >= HardBlow ? s.hardBlowTime + dt : 0f;
                    if (s.hardBlowTime > 0.2f)
                    {
                        f.onFire = false;
                        s.hardBlowTime = 0f;
                        Sfx.Play("extinguish", 0.8f);
                        Game.I.Popup(p, "Släckt!", new Color(0.7f, 0.9f, 1f));
                        for (int i = 0; i < 6; i++) fx.Smoke(p, 0.7f);
                    }
                    else if (f.fireTime > 3f)
                    {
                        f.onFire = false;
                        f.cook[0] = 2f;
                        Game.I.Popup(p, "Kolsvart...", new Color(1f, 0.5f, 0.4f));
                        Sfx.Play("extinguish", 0.5f);
                    }
                }
                s.fire.enabled = f.onFire;
                if (f.onFire)
                {
                    s.fire.sprite = Res.Sprite("flame_" + ((int)(Time.time * 14f) % 3), 0f);
                    float sc = 0.6f + 0.15f * Mathf.Sin(Time.time * 20f);
                    s.fire.transform.localScale = new Vector3(sc * 0.7f, sc, 1f);
                }
            }
        }

        void PlaceStick(Stick s, Vector2 tip)
        {
            Vector2 dir = s.anchor - tip;
            s.stick.transform.position = tip;
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f;
            s.stick.transform.rotation = Quaternion.Euler(0, 0, ang);
            float len = dir.magnitude;
            s.stick.transform.localScale = new Vector3(1f, len / (s.stick.sprite.bounds.size.y), 1f);
        }

        protected override void Visuals(float dt, float blow)
        {
            base.Visuals(dt, blow);
            float h = Heat;
            for (int i = 0; i < fireFlames.Count; i++)
            {
                var f = fireFlames[i];
                f.sprite = Res.Sprite("flame_" + ((int)(Time.time * 11f + i * 7) % 3), 0f);
                float centre = 1f - Mathf.Abs(i - 3) / 4f;
                float sc = (0.6f + h * 2.6f) * (0.45f + 0.55f * centre) * (0.85f + 0.15f * Mathf.Sin(Time.time * 13f + i));
                f.transform.localScale = new Vector3(sc * 0.75f, sc, 1f);
            }
            glow.color = new Color(1f, 0.55f, 0.2f, 0.12f + h * 0.22f + Mathf.Sin(Time.time * 9f) * 0.02f);

            emberAcc += (h * 6f + blow * 18f) * dt;
            while (emberAcc > 1f)
            {
                emberAcc -= 1f;
                fx.Ember(FireBase + new Vector2(Random.Range(-1.2f, 1.2f), 0.8f));
            }
            if (Random.value < h * dt * 3f) fx.Smoke(new Vector2(Random.Range(-0.6f, 0.6f), FlameTip), 0.2f);

            Sfx.Loop("fire_loop", Running ? 0.25f + h * 0.7f : 0.2f, 0.9f + h * 0.2f);
        }

        protected override string ServeSound => "crunch";

        protected override void OnServed(FoodItem f)
        {
            foreach (var s in sticks)
                if (s.mm == f) { s.mm = null; s.respawn = 1f; }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Elddopet
{
    /// <summary>
    /// Bana 7: Chefens prov – burgers on a kettle grill on a rocking sailboat. Win three stars for the grill chef's hat.
    ///  - The boat rolls; the grill slides across the deck. Tilt the phone against the slide or the grill goes overboard.
    ///  - A gull swoops in for a burger. Tap it to shoo it away.
    ///  - Waves wash over the deck and put the fire out for a while (and give the boat an extra shove).
    ///  - Flick up to flip all burgers, tap for cheese, tap again to serve (same as the burger evening).
    /// </summary>
    public class ChefLevel : Level
    {
        const float S = 0.62f;                       // the grill assembly is drawn smaller so it has room to slide
        static readonly Vector2 Pivot = new Vector2(0f, -5.6f);   // the boat rolls around this point
        const float Edge = 3.5f;                     // slide distance where the grill tips over the rail

        readonly Vector2[] spots = { new Vector2(-1.9f, 1.0f), new Vector2(1.9f, 1.0f), new Vector2(0f, -1.7f) };
        readonly FoodItem[] slots = new FoodItem[3];
        readonly float[] respawn = { 0f, 2f, 4f };
        readonly Dictionary<FoodItem, SpriteRenderer> cheese = new Dictionary<FoodItem, SpriteRenderer>();
        readonly Dictionary<FoodItem, float> cheeseTime = new Dictionary<FoodItem, float>();

        Transform scene, deck;          // scene = sky/sea, gull, wave, particles (stays still); deck rolls with the boat
        float t, roll, rollKick, rollKickV;
        float slideX, slideV;
        float fallT = -1f, fallDir;
        int overboard;

        // waves
        float waveTimer = 12f, waveWarn = -1f, doused;
        int waveSide;
        SpriteRenderer wave;

        // gull
        float gullTimer = 9f;
        Transform gull; SpriteRenderer gullSr;
        Vector2 gullPos, gullVel;
        FoodItem gullTarget, gullCarry;
        bool gullLeaving;
        bool swallowTap;

        public override float HeatAt(Vector2 p)
        {
            if (fallT >= 0f) return 0f;
            Vector2 local = transform.InverseTransformPoint(p);
            float h = base.HeatAt(local);
            return doused > 0f ? h * 0.12f : h;
        }

        protected override float HeatGain(float blow) => doused > 0f || fallT >= 0f ? 0f : blow;

        public override string Warning
        {
            get
            {
                if (fallT >= 0f) return "Grillen åkte i sjön!";
                if (waveWarn >= 0f) return waveSide < 0 ? "Våg från vänster!" : "Våg från höger!";
                if (doused > 0f) return "Elden slocknade! Blås!";
                if (Mathf.Abs(slideX) > Edge * 0.65f) return "Grillen glider! Luta emot!";
                if (gull != null && !gullLeaving && gullCarry == null) return "Måsen! Tryck på den!";
                return base.Warning;
            }
        }

        protected override void Build()
        {
            // static scene (cancels the grill's scale and movement every frame)
            scene = new GameObject("scene").transform;
            scene.SetParent(transform, false);
            var bg = Res.Make("bg_7", scene, Vector3.zero, 0);
            var cam = Camera.main;
            float h = cam.orthographicSize * 2f, w = h * cam.aspect;
            bg.transform.localScale = Vector3.one * Mathf.Max(w / bg.sprite.bounds.size.x, h / bg.sprite.bounds.size.y);

            deck = new GameObject("deck").transform;
            deck.SetParent(transform, false);
            Res.Make("boat_deck", deck, Vector3.zero, 5);

            // particles live in the still scene so smoke and spray don't slide with the grill
            fx.transform.SetParent(scene, false);

            wave = Res.Make("wave", scene, new Vector3(0, -14f, 0), 86);
            wave.enabled = false;

            transform.localScale = Vector3.one * S;
            Res.Make("grill_kettle", transform, GrillCenter, 10);
            hotCenter = GrillCenter;
            hotSize = new Vector2(2.6f, 2.6f);
            SpawnCoals(36, hotCenter, new Vector2(2.5f, 2.5f), new Vector2(3.4f, 3.4f));
            Res.Make("grate_kettle", transform, GrillCenter, 30);
            cookSpeed = 0.21f;
            Pose();
            Spawn(0);
        }

        void Spawn(int i)
        {
            Vector3 world = transform.TransformPoint((Vector2)GrillCenter + spots[i]);
            var f = MakeFood("patty", "patty_marks", world, 2, Random.Range(0.9f, 1.1f), 40 + i * 4);
            f.tapRadius = 1.15f;
            slots[i] = f;
        }

        // ------------------------------------------------------------------ boat and grill pose
        void Pose()
        {
            var r = Quaternion.Euler(0, 0, roll);
            Vector3 grillWorld = (Vector3)Pivot + r * new Vector3(slideX, GrillCenter.y - Pivot.y, 0f);
            float sc = S;
            var gr = r;
            if (fallT >= 0f)
            {
                float k = Mathf.Clamp01(fallT / 0.9f);
                sc = S * (1f - 0.75f * k);
                gr = r * Quaternion.Euler(0, 0, -fallDir * 120f * k);
                grillWorld += Vector3.down * (3f * k * k);
            }
            transform.localScale = Vector3.one * sc;
            transform.rotation = gr;
            transform.position = grillWorld - gr * (GrillCenter * sc);

            scene.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            scene.localScale = Vector3.one / sc;
            deck.SetPositionAndRotation(Pivot, r);
            deck.localScale = Vector3.one / sc;
        }

        protected override void Visuals(float dt, float blow)
        {
            if (!Running) Pose();
            base.Visuals(dt, blow);
        }

        void LateUpdate() => Pose();

        // ------------------------------------------------------------------ gameplay
        protected override void Tick(float dt)
        {
            t += dt;
            swallowTap = false;

            // swell + extra shove from waves
            rollKickV += (-rollKick * 9f - rollKickV * 2.2f) * dt;
            rollKick += rollKickV * dt;
            float swell = 6.5f * Mathf.Sin(t * 0.85f) + 3f * Mathf.Sin(t * 0.37f + 1.3f) + 1.5f * Mathf.Sin(t * 2.1f);
            float grow = Mathf.Lerp(0.7f, 1.25f, Mathf.Clamp01(t / info.time));   // the sea gets rougher
            roll = swell * grow + rollKick;

            if (fallT >= 0f) TickFall(dt);
            else TickSlide(dt);

            TickWaves(dt);
            TickGull(dt);
            TickBurgers(dt);
        }

        void TickSlide(float dt)
        {
            // positive roll lifts the left side, so the grill slides right; tilt the phone left to hold it
            float accel = Mathf.Sin(roll * Mathf.Deg2Rad) * 16f + MotionInput.I.TiltX * 7f;
            slideV += accel * dt;
            slideV *= Mathf.Exp(-1.4f * dt);
            if (Mathf.Abs(accel) < 0.5f && Mathf.Abs(slideV) < 0.12f) slideV = 0f;   // grips the deck when it's nearly level
            slideX += slideV * dt;

            if (Mathf.Abs(slideX) > Edge * 0.65f && Random.value < dt * 3f)
                Sfx.Play("tick", 0.25f, 0.3f, Mathf.Sign(slideX));    // legs scraping

            if (Mathf.Abs(slideX) > Edge) StartFall();
        }

        void StartFall()
        {
            fallT = 0f;
            fallDir = Mathf.Sign(slideX);
            overboard++;
            Sfx.Play("crunch", 0.7f);
            int lost = 0;
            foreach (var f in items) { f.served = true; lost++; }
            Fails += lost;
            AddScore(-100, transform.TransformPoint(GrillCenter), "Grillen i sjön! -100", new Color(1f, 0.45f, 0.35f));
            for (int i = 0; i < slots.Length; i++) slots[i] = null;
            cheese.Clear(); cheeseTime.Clear();
            if (gullTarget != null) { gullTarget = null; gullLeaving = true; }
        }

        void TickFall(float dt)
        {
            float before = fallT;
            fallT += dt;
            slideX += fallDir * 5f * dt;
            if (before < 0.9f && fallT >= 0.9f)
            {
                Sfx.Play("splat", 1f);
                Sfx.Play("extinguish", 0.8f);
                Vector2 at = new Vector2(fallDir * 5.2f, -4f);
                for (int i = 0; i < 40; i++)
                    fx.Spawn("pixel", at, new Vector2(Random.Range(-3f, 3f), Random.Range(3f, 9f)), Random.Range(0.6f, 1.2f), 1.2f, -0.5f,
                        new Color(0.75f, 0.9f, 1f, 0.95f), 92);
                foreach (var f in items) if (f != null) Destroy(f.gameObject);
                items.Clear();
            }
            if (fallT >= 3f)
            {
                fallT = -1f;
                slideX = 0f; slideV = 0f;
                Heat = heatFloor;
                Game.I.Popup(new Vector3(0, -1.5f, 0), "Ny grill! Håll den på båten!", new Color(1f, 0.9f, 0.5f));
                Sfx.Play("tick", 0.6f);
                for (int i = 0; i < slots.Length; i++) respawn[i] = 0.4f + i * 1.2f;
            }
        }

        void TickWaves(float dt)
        {
            doused = Mathf.Max(0f, doused - dt);
            if (waveWarn >= 0f)
            {
                waveWarn += dt;
                // the crest rises at the side
                float k = Mathf.Clamp01(waveWarn / 1.8f);
                wave.enabled = true;
                wave.flipX = waveSide > 0;
                wave.transform.localPosition = new Vector3(waveSide * 3.5f, Mathf.Lerp(-13f, -6.5f, k), 0);
                if (waveWarn >= 1.8f) HitWave();
                return;
            }
            if (wave.enabled)
            {
                var p = wave.transform.localPosition;
                p.x -= waveSide * 16f * dt;
                p.y += 2f * dt;
                wave.transform.localPosition = p;
                var c = wave.color; c.a = Mathf.Max(0f, c.a - dt * 1.5f); wave.color = c;
                if (c.a <= 0f) { wave.enabled = false; wave.color = Color.white; }
            }
            if (fallT >= 0f) return;
            waveTimer -= dt;
            if (waveTimer <= 0f)
            {
                waveWarn = 0f;
                waveSide = Random.value < 0.5f ? -1 : 1;
                Sfx.Loop("waves_loop", 0.95f, 1.1f, waveSide * 0.6f);   // the wave rushes in
                waveTimer = Random.Range(13f, 20f) * Mathf.Lerp(1f, 0.75f, Mathf.Clamp01(t / info.time));
            }
        }

        void HitWave()
        {
            waveWarn = -1f;
            doused = 3.2f;
            Sfx.Loop("waves_loop", 0.45f);
            Heat = heatFloor;
            rollKickV += -waveSide * 32f;     // shoves the boat away from the wave side
            Sfx.Play("splat", 0.9f, 0.1f, waveSide);
            Sfx.Play("extinguish", 0.9f);
            Vector2 c = transform.TransformPoint(GrillCenter);
            for (int i = 0; i < 70; i++)
                fx.Spawn("pixel", new Vector2(waveSide * 5.5f, c.y + Random.Range(-3f, 2f)),
                    new Vector2(-waveSide * Random.Range(5f, 12f), Random.Range(1f, 6f)), Random.Range(0.5f, 1.1f), Random.Range(0.8f, 1.6f), -0.4f,
                    Random.value < 0.5f ? new Color(1f, 1f, 1f, 0.95f) : new Color(0.6f, 0.85f, 1f, 0.9f), 93);
            for (int i = 0; i < 8; i++) fx.Smoke(c + Random.insideUnitCircle * 1.8f, 0.9f);   // steam
            Game.I.Popup(c + Vector2.up * 2f, "Plask! Elden slocknade", new Color(0.6f, 0.85f, 1f));
        }

        void TickGull(float dt)
        {
            if (gull == null)
            {
                if (fallT >= 0f) return;
                gullTimer -= dt;
                if (gullTimer > 0f) return;
                FoodItem target = null;
                var live = new List<FoodItem>();
                foreach (var f in items) if (!f.served) live.Add(f);
                if (live.Count == 0) { gullTimer = 2f; return; }
                target = live[Random.Range(0, live.Count)];
                float side = Random.value < 0.5f ? -1f : 1f;
                gull = new GameObject("gull").transform;
                gull.SetParent(scene, false);
                gullSr = gull.gameObject.AddComponent<SpriteRenderer>();
                gullSr.sortingOrder = 92;
                gullPos = new Vector2(side * 7.5f, Random.Range(4f, 7f));
                gullVel = new Vector2(-side * 3f, -1f);
                gullTarget = target; gullCarry = null; gullLeaving = false;
                Sfx.Play("gull", 0.7f, 0.1f, side);
                gullTimer = Random.Range(10f, 16f);
                return;
            }

            // flap
            gullSr.sprite = Res.Sprite(((int)(Time.time * 8f) & 1) == 0 ? "gull_0" : "gull_1");
            gullSr.flipX = gullVel.x > 0f;

            if (gullLeaving)
            {
                gullVel += new Vector2(Mathf.Sign(gullVel.x == 0 ? 1 : gullVel.x) * 4f, 7f) * dt;
            }
            else if (gullTarget != null && !gullTarget.served)
            {
                Vector2 to = (Vector2)gullTarget.transform.position - gullPos;
                float speed = 5.2f;
                gullVel = Vector2.Lerp(gullVel, to.normalized * speed, 1f - Mathf.Exp(-2.5f * dt));
                if (to.magnitude < 0.45f) GrabBurger();
            }
            else gullLeaving = true;

            gullPos += gullVel * dt;
            gull.position = gullPos;
            if (gullCarry != null) gullCarry.transform.position = gullPos + Vector2.down * 0.5f;

            // tap the gull to shoo it
            if (!gullLeaving && Input.GetMouseButtonDown(0) && !Game.I.IsOverUI(Input.mousePosition))
            {
                Vector2 w = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                if (Vector2.Distance(w, gullPos) < 1.4f)
                {
                    swallowTap = true;
                    gullLeaving = true;
                    gullTarget = null;
                    gullVel = new Vector2(gullPos.x < 0 ? -4f : 4f, 5f);
                    Sfx.Play("gull", 0.8f, 0.15f);
                    AddScore(20, gullPos, "Schas! +20", new Color(1f, 0.9f, 0.4f));
                    for (int i = 0; i < 6; i++)
                        fx.Spawn("pixel", gullPos, Random.insideUnitCircle * 3f, 0.8f, 1f, -0.5f, Color.white, 91, 1.5f);
                }
            }

            if (Mathf.Abs(gullPos.x) > 9f || gullPos.y > 12f)
            {
                if (gullCarry != null) Destroy(gullCarry.gameObject);
                Destroy(gull.gameObject);
                gull = null; gullCarry = null; gullTarget = null;
            }
        }

        void GrabBurger()
        {
            var f = gullTarget;
            gullTarget = null;
            gullLeaving = true;
            if (f == null || f.served) return;
            f.served = true;
            items.Remove(f);
            Fails++;
            cheese.Remove(f); cheeseTime.Remove(f);
            for (int i = 0; i < slots.Length; i++) if (slots[i] == f) { slots[i] = null; respawn[i] = 2.5f; }
            f.transform.SetParent(scene, true);
            gullCarry = f;
            Sfx.Play("gull", 0.9f, 0.05f);
            Score = Mathf.Max(0, Score - 40);
            Game.I.Popup(f.transform.position, "Måsen tog burgaren! -40", new Color(1f, 0.45f, 0.35f));
            gullVel = new Vector2(gullPos.x < 0 ? -3f : 3f, 4f);
        }

        void TickBurgers(float dt)
        {
            if (fallT < 0f)
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i] != null) continue;
                    respawn[i] -= dt;
                    if (respawn[i] <= 0f) Spawn(i);
                }
            }
            var keys = new List<FoodItem>(cheeseTime.Keys);
            foreach (var f in keys)
            {
                if (f == null || !cheese.ContainsKey(f)) continue;
                float tt = cheeseTime[f] + dt * Mathf.Clamp01(HeatAt(f.transform.position) * 2f);
                cheeseTime[f] = tt;
                float melt = Mathf.Clamp01(tt / 2.5f);
                f.extraBonus = 30f * melt;
                var c = cheese[f];
                c.transform.localScale = new Vector3(1f + melt * 0.12f, 1f + melt * 0.18f, 1f);
                c.color = Color.Lerp(Color.white, new Color(1f, 0.85f, 0.6f), melt);
            }
        }

        protected override void OnFlick()
        {
            if (!Running || fallT >= 0f) return;
            bool any = false;
            foreach (var f in items)
            {
                if (f.served) continue;
                any = true;
                f.Turn(1, 0.4f, 1.1f);
                if (cheese.TryGetValue(f, out var c))
                {
                    Destroy(c.gameObject);
                    cheese.Remove(f); cheeseTime.Remove(f);
                    f.hasCheese = false; f.extraBonus = 0f;
                    Game.I.Popup(f.transform.position, "Osten föll!", new Color(1f, 0.8f, 0.3f));
                }
            }
            if (any) Sfx.Play("flip", 0.8f);
        }

        protected override void OnTapItem(FoodItem f)
        {
            if (swallowTap || fallT >= 0f) return;
            if (!f.hasCheese && f.flipsDone >= 1)
            {
                var c = Res.Make("cheese", f.visual, new Vector3(0, 0.05f, 0), f.body.sortingOrder + 2);
                cheese[f] = c;
                cheeseTime[f] = 0f;
                f.hasCheese = true;
                Sfx.Play("tick", 0.6f);
                return;
            }
            Serve(f);
        }

        protected override void OnServed(FoodItem f)
        {
            cheese.Remove(f);
            cheeseTime.Remove(f);
            for (int i = 0; i < slots.Length; i++)
                if (slots[i] == f) { slots[i] = null; respawn[i] = 1.5f; }
        }
    }
}

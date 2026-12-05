using System.Collections.Generic;
using UnityEngine;

namespace Elddopet
{
    /// <summary>Bana 6: two skewers in winter. Pieces cook at different speeds.
    /// Tilt slides the skewers toward the coals on the right; turning the phone like a dial rotates them.</summary>
    public class SkewerLevel : Level
    {
        class Skewer
        {
            public Transform root;
            public readonly List<FoodItem> pieces = new List<FoodItem>();
            public float y, respawn;
            public bool alive;
        }

        static readonly (string kind, float rate)[] Kinds =
        {
            ("pepper_red", 1f), ("pepper_green", 1f), ("onion", 0.75f), ("halloumi", 1.35f), ("meat", 0.7f), ("mushroom", 1.15f)
        };

        readonly Skewer[] skewers = { new Skewer { y = 1.1f }, new Skewer { y = -1.3f } };
        float slide = -0.8f;
        float twistAcc;
        float snowAcc;
        const float StepDegrees = 50f;

        protected override void Build()
        {
            Background(6);
            Res.Make("grill_rect", transform, GrillCenter, 10);
            hotCenter = (Vector2)GrillCenter + new Vector2(2.7f, 0f);
            hotSize = new Vector2(1.7f, 3f);
            SpawnCoals(36, hotCenter, new Vector2(1.6f, 2.7f), new Vector2(4.4f, 2.9f));
            Res.Make("grate_rect", transform, GrillCenter, 30);
            cookSpeed = 0.26f;
            foreach (var s in skewers) SpawnSkewer(s);
        }

        void SpawnSkewer(Skewer s)
        {
            s.root = new GameObject("skewer").transform;
            s.root.SetParent(transform, false);
            s.root.position = (Vector2)GrillCenter + new Vector2(slide, s.y);
            var stick = Res.Make("skewer", s.root, new Vector3(0.15f, 0f, 0f), 39);
            stick.transform.localScale = new Vector3(1f, 1.4f, 1f);
            s.pieces.Clear();
            var order = new List<int> { 0, 1, 2, 3, 4, 5 };
            for (int i = 0; i < order.Count; i++) { int j = Random.Range(i, order.Count); (order[i], order[j]) = (order[j], order[i]); }
            for (int k = 0; k < 6; k++)
            {
                var kind = Kinds[order[k]];
                var f = MakeFood("piece_" + kind.kind, "piece_marks", s.root.position, 4, kind.rate * Random.Range(0.9f, 1.1f), 40 + k);
                f.transform.SetParent(s.root, true);
                f.transform.localPosition = new Vector3(-2.15f + k * 0.86f, 0f, 0f);
                f.transform.localScale = Vector3.one * 1.15f;
                f.dot.transform.localPosition = new Vector3(0, 0.75f, 0);
                f.tapRadius = 1.1f;
                s.pieces.Add(f);
            }
            s.alive = true;
        }

        protected override void Tick(float dt)
        {
            slide = Mathf.Clamp(slide + MotionInput.I.TiltX * 2.6f * dt, -1.8f, 1.1f);
            foreach (var s in skewers)
            {
                if (!s.alive)
                {
                    s.respawn -= dt;
                    if (s.respawn <= 0f) SpawnSkewer(s);
                    continue;
                }
                s.root.position = (Vector2)GrillCenter + new Vector2(slide, s.y);
            }

            twistAcc += MotionInput.I.TwistDelta;
            int dir = 0;
            if (twistAcc > StepDegrees) { twistAcc -= StepDegrees; dir = 1; }
            else if (twistAcc < -StepDegrees) { twistAcc += StepDegrees; dir = -1; }
            if (dir != 0)
            {
                bool any = false;
                foreach (var f in items) if (!f.served) { f.Turn(dir, 0.2f, 0.08f); any = true; }
                if (any) { Sfx.Play("sizzle_burst", 0.4f); Sfx.Play("tick", 0.3f, 0.2f); }
            }
        }

        protected override void Visuals(float dt, float blow)
        {
            base.Visuals(dt, blow);
            snowAcc += 14f * dt;
            float halfW = Camera.main.orthographicSize * Camera.main.aspect + 1f;
            while (snowAcc > 1f) { snowAcc -= 1f; fx.Snow(halfW, Camera.main.orthographicSize + 0.5f); }
        }

        protected override void OnTapItem(FoodItem tapped)
        {
            foreach (var s in skewers)
            {
                if (!s.alive || !s.pieces.Contains(tapped)) continue;
                int total = 0;
                bool allPerfect = true, anyFail = false;
                foreach (var p in s.pieces)
                {
                    total += p.Score(out _, out bool perf, out bool fail);
                    allPerfect &= perf;
                    anyFail |= fail;
                    p.served = true;
                    items.Remove(p);
                }
                int pts = Mathf.RoundToInt(total * 0.5f);
                Served++;
                string verdict;
                Color col;
                if (allPerfect) { Perfects++; pts += 80; verdict = "Perfekt spett!"; col = new Color(0.5f, 1f, 0.4f); Sfx.Play("perfect", 0.7f); fx.Sparkle(s.root.position, new Color(1f, 0.95f, 0.5f)); }
                else if (anyFail) { Fails++; verdict = "Ojämnt..."; col = new Color(1f, 0.6f, 0.4f); Sfx.Play("fail", 0.4f); }
                else { verdict = "Gott!"; col = Color.white; }
                Sfx.Play("serve", 0.6f);
                AddScore(pts, s.root.position, verdict + (pts >= 0 ? " +" : " ") + pts, col);
                s.root.gameObject.AddComponent<FlyAway>();
                s.alive = false;
                s.respawn = 1.5f;
                return;
            }
        }
    }
}

using UnityEngine;

namespace Elddopet
{
    /// <summary>Bana 3: corn cobs with four sides. Turning the phone like a dial rolls all cobs a quarter turn.
    /// The middle cob lies over the hottest coals.</summary>
    public class CornLevel : Level
    {
        readonly float[] rows = { 1.9f, 0f, -1.9f };
        readonly float[] rates = { 0.9f, 1f, 1.1f };
        readonly FoodItem[] slots = new FoodItem[3];
        readonly float[] respawn = new float[3];
        float twistAcc;
        const float StepDegrees = 50f;

        protected override void Build()
        {
            Background(3);
            Res.Make("grill_rect", transform, GrillCenter, 10);
            hotCenter = GrillCenter;
            hotSize = new Vector2(3.4f, 1.9f);
            SpawnCoals(42, hotCenter, new Vector2(3.4f, 1.8f), new Vector2(4.4f, 2.9f));
            Res.Make("grate_rect", transform, GrillCenter, 30);
            cookSpeed = 0.24f;
            for (int i = 0; i < 3; i++) Spawn(i);
        }

        void Spawn(int i)
        {
            var p = (Vector2)GrillCenter + new Vector2(Random.Range(-0.6f, 0.2f), rows[i]);
            var f = MakeFood("corn", "corn_marks", p, 4, rates[i], 40 + i * 4);
            var husk = Res.Make("husk", f.visual, new Vector3(2.05f, 0f, 0f), f.body.sortingOrder + 2);
            husk.transform.localScale = Vector3.one;
            f.tapRadius = 1.8f;
            slots[i] = f;
        }

        protected override float TapDistance(FoodItem f, Vector2 w)
        {
            Vector2 d = w - (Vector2)f.transform.position;
            return Mathf.Abs(d.y) * 1.6f + Mathf.Max(0f, Mathf.Abs(d.x) - 1.4f);
        }

        protected override void Tick(float dt)
        {
            twistAcc += MotionInput.I.TwistDelta;
            int dir = 0;
            if (twistAcc > StepDegrees) { twistAcc -= StepDegrees; dir = 1; }
            else if (twistAcc < -StepDegrees) { twistAcc += StepDegrees; dir = -1; }
            if (dir != 0)
            {
                bool any = false;
                foreach (var f in items) { if (!f.served) { f.Turn(dir, 0.22f, 0.15f); any = true; } }
                if (any) { Sfx.Play("sizzle_burst", 0.45f); Sfx.Play("tick", 0.3f, 0.2f); }
            }

            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null) continue;
                respawn[i] -= dt;
                if (respawn[i] <= 0f) Spawn(i);
            }
        }

        protected override string ServeSound => "crunch";

        protected override void OnServed(FoodItem f)
        {
            for (int i = 0; i < slots.Length; i++)
                if (slots[i] == f) { slots[i] = null; respawn[i] = 1.2f; }
        }
    }
}

using UnityEngine;

namespace Elddopet
{
    /// <summary>Bana 1: sausages on a kettle grill. Tilt rolls them; rolling turns the side facing the coals.</summary>
    public class KorvLevel : Level
    {
        readonly float[] rows = { 1.9f, 0.65f, -0.6f, -1.85f };
        readonly FoodItem[] slots = new FoodItem[4];
        readonly float[] respawn = { 0f, 0f, 0f, 5f };
        readonly float[] roll = new float[4];
        const float R = 3.85f, HalfLen = 1.3f, Quarter = 0.55f;

        protected override void Build()
        {
            Background(1);
            Res.Make("grill_kettle", transform, GrillCenter, 10);
            hotCenter = (Vector2)GrillCenter + new Vector2(-1.7f, -0.2f);
            hotSize = new Vector2(1.8f, 2.8f);
            SpawnCoals(36, hotCenter, new Vector2(1.5f, 2.5f), new Vector2(3.4f, 3.4f));
            Res.Make("grate_kettle", transform, GrillCenter, 30);
            cookSpeed = 0.24f;
            for (int i = 0; i < 3; i++) Spawn(i);
        }

        void Spawn(int i)
        {
            var p = (Vector2)GrillCenter + new Vector2(Random.Range(-0.5f, 1.8f), rows[i]);
            var f = MakeFood("sausage", "sausage_marks", p, 4, Random.Range(0.9f, 1.1f), 40 + i * 3);
            f.tapRadius = 1.5f;
            slots[i] = f;
            roll[i] = 0f;
        }

        protected override void Tick(float dt)
        {
            float vx = MotionInput.I.TiltX * 3.4f;
            for (int i = 0; i < slots.Length; i++)
            {
                var f = slots[i];
                if (f == null)
                {
                    respawn[i] -= dt;
                    if (respawn[i] <= 0f) Spawn(i);
                    continue;
                }
                var p = f.transform.position;
                float dy = p.y - GrillCenter.y;
                float chord = Mathf.Sqrt(Mathf.Max(0f, R * R - dy * dy)) - HalfLen;
                float nx = Mathf.Clamp(p.x + vx * dt, GrillCenter.x - chord, GrillCenter.x + chord);
                float dx = nx - p.x;
                p.x = nx;
                f.transform.position = p;

                roll[i] += dx;
                if (roll[i] > Quarter) { roll[i] -= Quarter; f.Turn(1, 0.12f, 0.06f); }
                else if (roll[i] < -Quarter) { roll[i] += Quarter; f.Turn(-1, 0.12f, 0.06f); }
            }
        }

        protected override void OnServed(FoodItem f)
        {
            for (int i = 0; i < slots.Length; i++)
                if (slots[i] == f) { slots[i] = null; respawn[i] = 1.2f; }
        }
    }
}

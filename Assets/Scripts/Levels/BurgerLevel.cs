using System.Collections.Generic;
using UnityEngine;

namespace Elddopet
{
    /// <summary>Bana 2: burgers. A quick upward flick flips all of them. Tap once for cheese (after the first flip), again to serve.
    /// Flip a burger with cheese on and the cheese falls into the coals.</summary>
    public class BurgerLevel : Level
    {
        readonly Vector2[] spots = { new Vector2(-2.9f, 1.1f), new Vector2(0.2f, -0.3f), new Vector2(2.9f, 1.1f), new Vector2(-1.6f, -1.9f) };
        readonly FoodItem[] slots = new FoodItem[4];
        readonly float[] respawn = { 0f, 2.5f, 5f, 8f };
        readonly Dictionary<FoodItem, SpriteRenderer> cheese = new Dictionary<FoodItem, SpriteRenderer>();
        readonly Dictionary<FoodItem, float> cheeseTime = new Dictionary<FoodItem, float>();

        protected override void Build()
        {
            Background(2);
            Res.Make("grill_rect", transform, GrillCenter, 10);
            hotCenter = (Vector2)GrillCenter + new Vector2(0.2f, -0.3f);
            hotSize = new Vector2(2.8f, 2.1f);
            SpawnCoals(40, hotCenter, new Vector2(2.6f, 1.9f), new Vector2(4.4f, 2.9f));
            Res.Make("grate_rect", transform, GrillCenter, 30);
            cookSpeed = 0.2f;
            Spawn(0);
        }

        void Spawn(int i)
        {
            var f = MakeFood("patty", "patty_marks", (Vector2)GrillCenter + spots[i], 2, Random.Range(0.9f, 1.1f), 40 + i * 4);
            f.tapRadius = 1.4f;
            slots[i] = f;
        }

        protected override void OnFlick()
        {
            if (!Running) return;
            bool any = false;
            foreach (var f in items)
            {
                if (f.served) continue;
                any = true;
                f.Turn(1, 0.4f, 1.1f);
                if (cheese.TryGetValue(f, out var c))
                {
                    Destroy(c.gameObject);
                    cheese.Remove(f);
                    cheeseTime.Remove(f);
                    f.hasCheese = false;
                    f.extraBonus = 0f;
                    Game.I.Popup(f.transform.position, "Osten föll!", new Color(1f, 0.8f, 0.3f));
                    Sfx.Play("flame_flare", 0.5f);
                }
            }
            if (any) Sfx.Play("flip", 0.8f);
        }

        protected override void OnTapItem(FoodItem f)
        {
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

        protected override void Tick(float dt)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null) continue;
                respawn[i] -= dt;
                if (respawn[i] <= 0f) Spawn(i);
            }
            var keys = new List<FoodItem>(cheeseTime.Keys);
            foreach (var f in keys)
            {
                float t = cheeseTime[f] + dt * Mathf.Clamp01(HeatAt(f.transform.position) * 2f);
                cheeseTime[f] = t;
                float melt = Mathf.Clamp01(t / 2.5f);
                f.extraBonus = 30f * melt;
                var c = cheese[f];
                c.transform.localScale = new Vector3(1f + melt * 0.12f, 1f + melt * 0.18f, 1f);
                c.color = Color.Lerp(Color.white, new Color(1f, 0.85f, 0.6f), melt);
            }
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

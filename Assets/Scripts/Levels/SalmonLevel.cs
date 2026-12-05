using UnityEngine;

namespace Elddopet
{
    /// <summary>Bana 5: salmon on a cedar plank. Keep a low, even heat. Never flip it, and keep the phone still.</summary>
    public class SalmonLevel : Level
    {
        FoodItem fish;
        float respawn;
        float spillCooldown;
        static readonly Vector2 PlankPos = (Vector2)GrillCenter + new Vector2(0f, 0.1f);

        public override float FlareLine => 0.75f;

        protected override void Build()
        {
            Background(5);
            Res.Make("grill_rect", transform, GrillCenter, 10);
            hotCenter = GrillCenter;
            hotSize = new Vector2(4f, 3f);
            SpawnCoals(38, hotCenter, new Vector2(4f, 2.6f), new Vector2(4.4f, 2.9f));
            Res.Make("grate_rect", transform, GrillCenter, 30);
            var plank = Res.Make("plank", transform, PlankPos, 38);
            plank.transform.localScale = Vector3.one * 1.25f;
            cookSpeed = 0.13f;
            SpawnFish();
        }

        void SpawnFish()
        {
            fish = MakeFood("salmon", null, PlankPos, 1, 1f, 42);
            fish.transform.localScale = Vector3.one * 1.1f;
            fish.tapRadius = 2.6f;
            Res.Make("lemon", fish.visual, new Vector3(-0.8f, 0.05f, 0), 44);
            Res.Make("lemon", fish.visual, new Vector3(1f, -0.05f, 0), 44);
            Res.Make("dill", fish.visual, new Vector3(0.1f, 0.3f, 0), 45);
            Res.Make("dill", fish.visual, new Vector3(1.7f, -0.3f, 0), 45);
        }

        public override float HeatAt(Vector2 p) => Heat * 0.95f;

        public override string Warning
        {
            get
            {
                if (Flare > 0.02f) return "För varmt! Flammor!";
                if (MotionInput.I.Shake > 0.35f) return "Håll still!";
                return null;
            }
        }

        protected override void OnFlick()
        {
            if (!Running || fish == null) return;
            Sfx.Play("splat", 0.9f);
            Game.I.Popup(fish.transform.position, "Laxen gick sönder! -50", new Color(1f, 0.45f, 0.35f));
            Score = Mathf.Max(0, Score - 50);
            Fails++;
            items.Remove(fish);
            fish.served = true;
            for (int i = 0; i < 8; i++) fx.Spawn("pixel", fish.transform.position, Random.insideUnitCircle * 4f, 0.8f, 1.5f, 0f, new Color(1f, 0.55f, 0.4f), 95);
            Destroy(fish.gameObject);
            fish = null;
            respawn = 2f;
        }

        protected override void Tick(float dt)
        {
            spillCooldown -= dt;
            if (fish == null)
            {
                respawn -= dt;
                if (respawn <= 0f) SpawnFish();
                return;
            }
            if (Flare > 0f)
            {
                fish.extraBonus -= 18f * dt;
                if (Random.value < Flare * dt * 6f) fx.Smoke(fish.transform.position + (Vector3)Random.insideUnitCircle, 0.8f);
            }
            if (MotionInput.I.Shake > 0.55f && spillCooldown <= 0f)
            {
                spillCooldown = 1.5f;
                Sfx.Play("splat", 0.4f, 0.2f);
                Game.I.Popup(fish.transform.position + Vector3.up, "Spill! -10", new Color(1f, 0.7f, 0.4f));
                Score = Mathf.Max(0, Score - 10);
            }
        }

        protected override void OnServed(FoodItem f)
        {
            if (f == fish) { fish = null; respawn = 1.5f; }
        }
    }
}

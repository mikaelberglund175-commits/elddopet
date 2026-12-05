using UnityEngine;

namespace Elddopet
{
    /// <summary>
    /// Something on the grill. It has N sides; the side facing down cooks.
    /// What you see is the side facing up, so you have to turn things to know how the underside is doing.
    /// The small dot above the item hints at the underside: orange = time to turn, green = all sides done, red = burning.
    /// </summary>
    public class FoodItem : MonoBehaviour
    {
        public const float PerfectMin = 0.75f, PerfectMax = 1.08f, BurntAt = 1.35f;

        public int sides = 2;
        public float[] cook;
        public int down;
        public float rate = 1f;
        public float tapRadius = 1.2f;
        public bool served;
        public bool onFire;
        public float fireTime;
        public float extraBonus;   // e.g. melted cheese
        public bool hasCheese;
        public int flipsDone;
        public string displayName = "";

        public SpriteRenderer body, marks, dot;
        public Transform visual;   // squashed for flip/roll animation
        float anim;                // >0 while flip animation runs
        float animDur = 0.35f;
        public float hop = 0.6f;   // flip hop height

        public void Init(int nSides, float cookRate)
        {
            sides = Mathf.Max(1, nSides);
            cook = new float[sides];
            rate = cookRate;
        }

        public int UpSide => sides == 1 ? 0 : (down + sides / 2) % sides;
        public float DownCook => cook[down];

        public float MaxCook { get { float m = 0; foreach (var c in cook) m = Mathf.Max(m, c); return m; } }
        public float MinCook { get { float m = 99; foreach (var c in cook) m = Mathf.Min(m, c); return m; } }
        public bool AllPerfect { get { foreach (var c in cook) if (c < PerfectMin || c > PerfectMax) return false; return true; } }

        public void Turn(int dir, float duration = 0.35f, float hopHeight = 0.6f)
        {
            if (sides <= 1) return;
            down = ((down + dir) % sides + sides) % sides;
            flipsDone++;
            animDur = duration;
            hop = hopHeight;
            anim = duration;
        }

        public static Color CookColor(float c)
        {
            Color raw = Color.white;
            Color light = new Color(1f, 0.86f, 0.68f);
            Color done = new Color(0.86f, 0.56f, 0.34f);
            Color dark = new Color(0.5f, 0.28f, 0.16f);
            Color burnt = new Color(0.16f, 0.11f, 0.09f);
            if (c < 0.5f) return Color.Lerp(raw, light, c / 0.5f);
            if (c < 0.9f) return Color.Lerp(light, done, (c - 0.5f) / 0.4f);
            if (c < 1.25f) return Color.Lerp(done, dark, (c - 0.9f) / 0.35f);
            return Color.Lerp(dark, burnt, Mathf.Clamp01((c - 1.25f) / 0.4f));
        }

        void Update()
        {
            if (cook == null || body == null || served) return;
            float up = cook[UpSide];
            body.color = CookColor(up);
            if (marks != null) marks.color = new Color(1f, 1f, 1f, Mathf.Clamp01((up - 0.35f) * 1.8f));

            if (visual != null)
            {
                if (anim > 0f)
                {
                    anim -= Time.deltaTime;
                    float t = 1f - Mathf.Clamp01(anim / animDur);
                    float squash = Mathf.Abs(Mathf.Cos(t * Mathf.PI));
                    visual.localScale = new Vector3(1f, Mathf.Max(0.08f, squash), 1f);
                    visual.localPosition = new Vector3(0, Mathf.Sin(t * Mathf.PI) * hop, 0);
                }
                else
                {
                    visual.localScale = Vector3.one;
                    visual.localPosition = Vector3.zero;
                }
            }

            if (dot != null)
            {
                Color c;
                bool blink = ((int)(Time.time * 6f) & 1) == 0;
                if (MaxCook > BurntAt - 0.1f) c = blink ? new Color(1f, 0.2f, 0.15f) : new Color(0.5f, 0.05f, 0.05f);
                else if (AllPerfect) c = new Color(0.4f, 1f, 0.35f);
                else if (cook[down] > PerfectMin && sides > 1) c = new Color(1f, 0.6f, 0.1f);
                else if (cook[down] > 0.3f) c = new Color(1f, 0.92f, 0.5f);
                else c = new Color(1f, 1f, 1f, 0.6f);
                dot.color = c;
            }
        }

        /// <summary>Points for serving now, and a short Swedish verdict.</summary>
        public int Score(out string verdict, out bool perfect, out bool failed)
        {
            float total = 0f;
            int burnt = 0, raw = 0;
            foreach (var c in cook)
            {
                if (c >= PerfectMin && c <= PerfectMax) total += 1f;
                else if (c >= 0.5f && c < PerfectMin) total += 0.5f;
                else if (c > PerfectMax && c < BurntAt) total += 0.5f;
                else if (c >= BurntAt) burnt++;
                else raw++;
            }
            int pts = Mathf.RoundToInt(total / sides * 100f);
            perfect = AllPerfect;
            failed = false;
            if (perfect) { pts += 50; verdict = "Perfekt!"; }
            else if (burnt > 0) { pts -= 30 * burnt; verdict = "Bränd!"; failed = true; }
            else if (raw > 0) { pts -= 20 * raw; verdict = "Rå!"; failed = true; }
            else verdict = "Godkänd";
            pts += Mathf.RoundToInt(extraBonus);
            return pts;
        }
    }
}

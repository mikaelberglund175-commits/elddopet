using System.Collections.Generic;
using UnityEngine;

namespace Elddopet
{
    /// <summary>Season-dependent background soundscape: steady loops plus randomly timed one-shots.</summary>
    public class Ambience : MonoBehaviour
    {
        struct Random1 { public string[] clips; public float min, max, vol, next; }

        readonly List<Random1> randoms = new List<Random1>();
        readonly Dictionary<string, float> loopVols = new Dictionary<string, float>();
        bool active;

        public void Setup(int levelId)
        {
            randoms.Clear();
            loopVols.Clear();
            switch (levelId)
            {
                case 1: // Södra hamn, summer evening
                    loopVols["wind_light_loop"] = 0.3f; loopVols["voices_loop"] = 0.32f; loopVols["waves_loop"] = 0.22f;
                    Add(new[] { "gull" }, 6, 14, 0.35f);
                    Add(new[] { "bird_0", "bird_2" }, 8, 16, 0.25f);
                    break;
                case 2: // garden, summer
                    loopVols["wind_light_loop"] = 0.22f; loopVols["voices_loop"] = 0.28f;
                    Add(new[] { "bird_0", "bird_1", "bird_2", "bird_3" }, 2.5f, 7, 0.35f);
                    Add(new[] { "blackbird" }, 9, 18, 0.35f);
                    break;
                case 3: // midsommar
                    loopVols["wind_light_loop"] = 0.2f; loopVols["voices_loop"] = 0.5f;
                    Add(new[] { "bird_0", "bird_1", "bird_2", "bird_3" }, 2f, 5, 0.38f);
                    Add(new[] { "blackbird" }, 6, 12, 0.4f);
                    break;
                case 4: // August night campfire
                    loopVols["crickets_loop"] = 0.45f; loopVols["wind_light_loop"] = 0.12f; loopVols["voices_loop"] = 0.1f;
                    Add(new[] { "owl" }, 10, 22, 0.35f);
                    break;
                case 5: // autumn jetty
                    loopVols["wind_strong_loop"] = 0.42f; loopVols["waves_loop"] = 0.55f;
                    Add(new[] { "gull" }, 4, 10, 0.4f);
                    break;
                case 7: // sailboat, summer evening at sea
                    loopVols["wind_light_loop"] = 0.4f; loopVols["waves_loop"] = 0.45f;
                    Add(new[] { "gull" }, 5, 11, 0.3f);
                    break;
                case 6: // winter
                    loopVols["wind_strong_loop"] = 0.55f; loopVols["voices_loop"] = 0.08f;
                    Add(new[] { "raven" }, 8, 18, 0.35f);
                    Add(new[] { "snow_steps" }, 14, 26, 0.3f);
                    break;
            }
            active = true;
            foreach (var kv in loopVols) Sfx.Loop(kv.Key, kv.Value);
        }

        void Add(string[] clips, float min, float max, float vol)
        {
            randoms.Add(new Random1 { clips = clips, min = min, max = max, vol = vol, next = Time.time + Random.Range(1f, max) });
        }

        public void Stop()
        {
            active = false;
            foreach (var kv in loopVols) Sfx.Loop(kv.Key, 0f);
        }

        void Update()
        {
            if (!active) return;
            for (int i = 0; i < randoms.Count; i++)
            {
                var r = randoms[i];
                if (Time.time >= r.next)
                {
                    Sfx.Play(r.clips[Random.Range(0, r.clips.Length)], r.vol * Random.Range(0.6f, 1f), 0.1f, Random.Range(-0.8f, 0.8f));
                    r.next = Time.time + Random.Range(r.min, r.max);
                    randoms[i] = r;
                }
            }
        }
    }
}

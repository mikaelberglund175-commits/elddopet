using System.Collections.Generic;
using UnityEngine;

namespace Elddopet
{
    /// <summary>One-shots from a small voice pool plus named loops with smoothed volume.</summary>
    public class Sfx : MonoBehaviour
    {
        public static Sfx I;
        readonly List<AudioSource> voices = new List<AudioSource>();
        readonly Dictionary<string, AudioSource> loops = new Dictionary<string, AudioSource>();
        readonly Dictionary<string, float> loopTarget = new Dictionary<string, float>();
        int next;

        void Awake()
        {
            I = this;
            for (int i = 0; i < 14; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                voices.Add(s);
            }
        }

        public static void Play(string clip, float volume = 1f, float pitchVar = 0.06f, float pan = 0f)
        {
            if (I == null) return;
            var c = Res.Clip(clip);
            if (c == null) return;
            var s = I.voices[I.next];
            I.next = (I.next + 1) % I.voices.Count;
            s.clip = c;
            s.volume = volume;
            s.pitch = 1f + Random.Range(-pitchVar, pitchVar);
            s.panStereo = Mathf.Clamp(pan, -1f, 1f);
            s.Play();
        }

        /// <summary>Sets the target volume of a looping clip (starts it if needed). Volume eases toward the target.</summary>
        public static void Loop(string clip, float volume, float pitch = 1f, float pan = 0f)
        {
            if (I == null) return;
            if (!I.loops.TryGetValue(clip, out var s))
            {
                var c = Res.Clip(clip);
                if (c == null) return;
                s = I.gameObject.AddComponent<AudioSource>();
                s.clip = c;
                s.loop = true;
                s.volume = 0f;
                s.time = Random.Range(0f, c.length * 0.9f);
                s.Play();
                I.loops[clip] = s;
            }
            I.loopTarget[clip] = volume;
            s.pitch = pitch;
            s.panStereo = pan;
        }

        public static void StopAllLoops()
        {
            if (I == null) return;
            var keys = new List<string>(I.loopTarget.Keys);
            foreach (var k in keys) I.loopTarget[k] = 0f;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            foreach (var kv in loops)
            {
                float target = loopTarget.TryGetValue(kv.Key, out var t) ? t : 0f;
                kv.Value.volume = Mathf.MoveTowards(kv.Value.volume, target, dt * 1.5f);
            }
        }
    }
}

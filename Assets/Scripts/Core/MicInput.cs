using System.Collections;
using UnityEngine;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

namespace Elddopet
{
    /// <summary>
    /// Turns blowing into the microphone into a 0..1 value.
    /// Blowing on a mic gives strong low-frequency turbulence, so the signal is low-passed first;
    /// that also keeps the game's own high-pitched sizzle from feeding back into the heat.
    /// The noise floor is learned automatically and keeps adapting to the room.
    /// </summary>
    public class MicInput : MonoBehaviour
    {
        public static MicInput I;

        public float Blow { get; private set; }   // smoothed 0..1
        public float Raw { get; private set; }
        public bool HasMic { get; private set; }
        public bool PermissionDenied { get; private set; }
        public bool TouchBlow;                    // held on-screen "Blås" button (fallback)

        AudioClip clip;
        string device;
        readonly float[] buf = new float[1024];
        float noiseFloor = 0.004f;
        float peakRef = 0.12f;
        float calibTime;
        bool paused;

        void Awake() { I = this; }

        IEnumerator Start()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
            {
                Permission.RequestUserPermission(Permission.Microphone);
                float t = 0;
                while (!Permission.HasUserAuthorizedPermission(Permission.Microphone) && t < 20f)
                {
                    t += Time.unscaledDeltaTime;
                    yield return null;
                }
                if (!Permission.HasUserAuthorizedPermission(Permission.Microphone)) { PermissionDenied = true; yield break; }
            }
#elif UNITY_IOS && !UNITY_EDITOR
            yield return Application.RequestUserAuthorization(UserAuthorization.Microphone);
            if (!Application.HasUserAuthorization(UserAuthorization.Microphone)) { PermissionDenied = true; yield break; }
#endif
            StartMic();
            yield break;
        }

        void StartMic()
        {
            if (Microphone.devices.Length == 0) { HasMic = false; return; }
            device = Microphone.devices[0];
            clip = Microphone.Start(device, true, 1, 44100);
            HasMic = clip != null;
            calibTime = 0f;
        }

        public void Recalibrate() { calibTime = 0f; noiseFloor = 0.004f; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float level = 0f;

            if (HasMic && clip != null)
            {
                int pos = Microphone.GetPosition(device) - buf.Length;
                if (pos < 0) pos += clip.samples;
                if (pos > clip.samples - buf.Length) pos = clip.samples - buf.Length;
                clip.GetData(buf, Mathf.Max(0, pos));

                // one-pole low-pass ~350 Hz, then RMS
                float a = 1f - Mathf.Exp(-2f * Mathf.PI * 350f / 44100f);
                float y = 0f, sum = 0f;
                for (int i = 0; i < buf.Length; i++)
                {
                    y += a * (buf[i] - y);
                    sum += y * y;
                }
                float rms = Mathf.Sqrt(sum / buf.Length);

                calibTime += dt;
                if (calibTime < 1.2f)
                {
                    noiseFloor = Mathf.Max(noiseFloor, rms * 1.4f);
                }
                else if (rms < noiseFloor * 1.3f)
                {
                    noiseFloor = Mathf.Lerp(noiseFloor, Mathf.Max(0.002f, rms * 1.3f), dt * 0.3f);
                }
                if (rms > peakRef) peakRef = Mathf.Lerp(peakRef, rms, dt * 0.5f);
                peakRef = Mathf.Max(0.05f, Mathf.Lerp(peakRef, 0.12f, dt * 0.02f));

                level = Mathf.Clamp01((rms - noiseFloor * 1.6f) / (peakRef * 0.8f));
            }

            if (TouchBlow) level = Mathf.Max(level, 0.65f);
#if UNITY_EDITOR || UNITY_STANDALONE
            if (Input.GetKey(KeyCode.Space)) level = Mathf.Max(level, Input.GetKey(KeyCode.LeftShift) ? 1f : 0.6f);
#endif
            Raw = level;
            float k = level > Blow ? 16f : 5f;
            Blow = Mathf.Lerp(Blow, level, 1f - Mathf.Exp(-k * dt));
        }

        void OnApplicationPause(bool pause)
        {
            if (pause && HasMic && !paused) { Microphone.End(device); paused = true; }
            else if (!pause && paused) { paused = false; StartMic(); }
        }
    }
}

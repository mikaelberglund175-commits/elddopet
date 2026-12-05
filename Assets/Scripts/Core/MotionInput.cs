using System;
using UnityEngine;

namespace Elddopet
{
    /// <summary>
    /// Phone motion, assuming the phone is held roughly flat like a grill tray:
    ///  - TiltX / TiltY: left-right and toward/away tilt (accelerometer), -1..1, calibrated per level
    ///  - Flick: quick upward wrist flick (gyro pitch spike)
    ///  - TwistDelta: degrees turned around the screen normal this frame (gyro yaw), like turning a dial
    ///  - Shake: 0..1 jerkiness
    /// Editor: arrows = tilt, F = flick, Q/E = twist.
    /// </summary>
    public class MotionInput : MonoBehaviour
    {
        public static MotionInput I;

        public float TiltX { get; private set; }
        public float TiltY { get; private set; }
        public float TwistDelta { get; private set; }
        public float Shake { get; private set; }
        public bool HasGyro { get; private set; }
        public event Action Flick;

        Vector3 lastAcc;
        Vector3 neutral = new Vector3(0, -0.5f, -0.85f);
        float flickCooldown;

        void Awake()
        {
            I = this;
            HasGyro = SystemInfo.supportsGyroscope;
            if (HasGyro) Input.gyro.enabled = true;
            lastAcc = Input.acceleration;
        }

        /// <summary>Takes the current hold angle as "level".</summary>
        public void Calibrate()
        {
            var a = Input.acceleration;
            if (a.sqrMagnitude > 0.2f) neutral = a;
        }

        public void TriggerFlick()
        {
            if (flickCooldown > 0) return;
            flickCooldown = 0.45f;
            Flick?.Invoke();
        }

        public void AddTwist(float degrees) { pendingTwist += degrees; }
        float pendingTwist;

        void Update()
        {
            float dt = Time.deltaTime;
            flickCooldown -= dt;
            Vector3 a = Input.acceleration;

            float tx = Mathf.Clamp((a.x - neutral.x) * 2.2f, -1f, 1f);
            float ty = Mathf.Clamp((a.y - neutral.y) * 2.2f, -1f, 1f);
            float twist = pendingTwist;
            pendingTwist = 0;

            if (HasGyro)
            {
                Vector3 rr = Input.gyro.rotationRateUnbiased;
                twist += rr.z * Mathf.Rad2Deg * dt;
                if (Mathf.Abs(rr.x) > 6.5f) TriggerFlick();
            }
            else if ((a - lastAcc).z < -0.9f)
            {
                TriggerFlick(); // accelerometer-only fallback: sharp upward jerk
            }

#if UNITY_EDITOR || UNITY_STANDALONE
            if (Input.GetKey(KeyCode.LeftArrow)) tx = -1f;
            if (Input.GetKey(KeyCode.RightArrow)) tx = 1f;
            if (Input.GetKey(KeyCode.UpArrow)) ty = 1f;
            if (Input.GetKey(KeyCode.DownArrow)) ty = -1f;
            if (Input.GetKey(KeyCode.Q)) twist += 220f * dt;
            if (Input.GetKey(KeyCode.E)) twist -= 220f * dt;
            if (Input.GetKeyDown(KeyCode.F)) TriggerFlick();
#endif
            // small dead-zone so a resting hand doesn't drift things
            TiltX = Mathf.Abs(tx) < 0.06f ? 0f : tx;
            TiltY = Mathf.Abs(ty) < 0.06f ? 0f : ty;
            TwistDelta = twist;

            float jerk = (a - lastAcc).magnitude;
            Shake = Mathf.Lerp(Shake, Mathf.Clamp01((jerk - 0.08f) * 3f), 1f - Mathf.Exp(-8f * dt));
            lastAcc = a;
        }
    }
}

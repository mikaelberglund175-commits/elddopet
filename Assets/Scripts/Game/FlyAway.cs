using UnityEngine;

namespace Elddopet
{
    /// <summary>Served food floats up and fades.</summary>
    public class FlyAway : MonoBehaviour
    {
        float t;
        SpriteRenderer[] srs;
        void Start() { srs = GetComponentsInChildren<SpriteRenderer>(); }
        void Update()
        {
            t += Time.deltaTime;
            transform.position += Vector3.up * (4f * Time.deltaTime);
            transform.localScale = Vector3.one * (1f + t * 0.4f);
            foreach (var s in srs) { var c = s.color; c.a = Mathf.Clamp01(1f - t * 1.8f); s.color = c; }
            if (t > 0.6f) Destroy(gameObject);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Elddopet
{
    /// <summary>Loads sprites (as point-filtered pixel art) and audio clips from Resources and caches them.</summary>
    public static class Res
    {
        public const float PPU = 16f;
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        public static Sprite Sprite(string name, float pivotY = 0.5f)
        {
            string key = name + "|" + pivotY;
            if (sprites.TryGetValue(key, out var s)) return s;
            var tex = Resources.Load<Texture2D>("Art/" + name);
            if (tex == null)
            {
                Debug.LogError("Elddopet: missing sprite " + name);
                tex = Texture2D.whiteTexture;
            }
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            s = UnityEngine.Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, pivotY), PPU, 0, SpriteMeshType.FullRect);
            sprites[key] = s;
            return s;
        }

        public static AudioClip Clip(string name)
        {
            if (clips.TryGetValue(name, out var c)) return c;
            c = Resources.Load<AudioClip>("Audio/" + name);
            if (c == null) Debug.LogError("Elddopet: missing sound " + name);
            clips[name] = c;
            return c;
        }

        public static SpriteRenderer Make(string sprite, Transform parent, Vector3 localPos, int order, float pivotY = 0.5f)
        {
            var go = new GameObject(sprite);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite(sprite, pivotY);
            sr.sortingOrder = order;
            return sr;
        }
    }
}

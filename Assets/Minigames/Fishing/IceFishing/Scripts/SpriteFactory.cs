using UnityEngine;

namespace PenguinLife.IceFishing
{
    /// <summary>
    /// Generates simple placeholder sprites at runtime (white square and white circle, 1 world unit each)
    /// so the minigame runs without any imported art. Swap in real sprites later if you want.
    /// </summary>
    public static class SpriteFactory
    {
        static Sprite square;
        static Sprite circle;

        public static Sprite Square { get { if (square == null) square = Make(false); return square; } }
        public static Sprite Circle { get { if (circle == null) circle = Make(true); return circle; } }

        static Sprite Make(bool round)
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[size * size];
            float r = size / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    byte a = 255;
                    if (round)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                        a = (byte)(Mathf.Clamp01(r - d) * 255f);
                    }
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        public static SpriteRenderer Create(string name, Transform parent, Sprite sprite, Color color,
                                            Vector2 localPos, Vector2 scale, int order, float rotation = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, rotation);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>Stretches a square sprite into a line from a to b (world space, parent must be unscaled at origin).</summary>
        public static void SetLine(Transform t, Vector2 a, Vector2 b, float width)
        {
            Vector2 d = b - a;
            t.position = new Vector3((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, t.position.z);
            t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
            t.localScale = new Vector3(width, Mathf.Max(0.001f, d.magnitude), 1f);
        }
    }
}

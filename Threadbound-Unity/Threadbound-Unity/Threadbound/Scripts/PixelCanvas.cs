using UnityEngine;

namespace Threadbound
{
    public class SpritePair
    {
        public Sprite normal, white;
        public SpritePair(Sprite n, Sprite w) { normal = n; white = w; }
    }

    // Tiny software rasterizer used to "paint" all the pixel art at startup.
    // Coordinates: x right, y up, (0,0) = bottom-left pixel.
    public class PixelCanvas
    {
        public readonly int W, H;
        public readonly Color32[] Px;
        static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        public PixelCanvas(int w, int h)
        {
            W = w; H = h;
            Px = new Color32[w * h];
        }

        public void Set(int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            Px[y * W + x] = c;
        }

        public Color32 Get(int x, int y)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return Clear;
            return Px[y * W + x];
        }

        public void Blend(int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            int i = y * W + x;
            Color32 d = Px[i];
            float a = c.a / 255f;
            float da = d.a / 255f;
            float oa = a + da * (1f - a);
            if (oa <= 0.0001f) { Px[i] = Clear; return; }
            byte r = (byte)((c.r * a + d.r * da * (1f - a)) / oa);
            byte g = (byte)((c.g * a + d.g * da * (1f - a)) / oa);
            byte b = (byte)((c.b * a + d.b * da * (1f - a)) / oa);
            Px[i] = new Color32(r, g, b, (byte)(oa * 255f));
        }

        public void Rect(int x, int y, int w, int h, Color32 c)
        {
            for (int yy = y; yy < y + h; yy++)
                for (int xx = x; xx < x + w; xx++) Set(xx, yy, c);
        }

        public void Ellipse(float cx, float cy, float rx, float ry, Color32 c)
        {
            int x0 = Mathf.FloorToInt(cx - rx - 1), x1 = Mathf.CeilToInt(cx + rx + 1);
            int y0 = Mathf.FloorToInt(cy - ry - 1), y1 = Mathf.CeilToInt(cy + ry + 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) Set(x, y, c);
                }
        }

        public void Circle(float cx, float cy, float r, Color32 c) { Ellipse(cx, cy, r, r, c); }

        public void Poly(Color32 c, params Vector2[] pts)
        {
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            foreach (var p in pts)
            {
                minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
            }
            for (int y = Mathf.FloorToInt(minY); y <= Mathf.CeilToInt(maxY); y++)
                for (int x = Mathf.FloorToInt(minX); x <= Mathf.CeilToInt(maxX); x++)
                    if (Inside(pts, x + 0.5f, y + 0.5f)) Set(x, y, c);
        }

        static bool Inside(Vector2[] p, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
            {
                if (((p[i].y > y) != (p[j].y > y)) &&
                    (x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x))
                    inside = !inside;
            }
            return inside;
        }

        public void Line(float x0, float y0, float x1, float y1, float thick, Color32 c)
        {
            int minX = Mathf.FloorToInt(Mathf.Min(x0, x1) - thick), maxX = Mathf.CeilToInt(Mathf.Max(x0, x1) + thick);
            int minY = Mathf.FloorToInt(Mathf.Min(y0, y1) - thick), maxY = Mathf.CeilToInt(Mathf.Max(y0, y1) + thick);
            Vector2 a = new Vector2(x0, y0), b = new Vector2(x1, y1);
            Vector2 ab = b - a;
            float len2 = Mathf.Max(0.0001f, ab.sqrMagnitude);
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                    if ((a + ab * t - p).magnitude <= thick * 0.5f) Set(x, y, c);
                }
        }

        // Adds a 1px outline around every opaque pixel.
        public void Outline(Color32 c)
        {
            var copy = (Color32[])Px.Clone();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (copy[y * W + x].a > 0) continue;
                    bool n = (x > 0 && copy[y * W + x - 1].a > 0) || (x < W - 1 && copy[y * W + x + 1].a > 0) ||
                             (y > 0 && copy[(y - 1) * W + x].a > 0) || (y < H - 1 && copy[(y + 1) * W + x].a > 0);
                    if (n) Px[y * W + x] = c;
                }
        }

        // Darkens the lower part of the art for a simple top-lit look.
        public void ShadeBottom(float amount)
        {
            for (int y = 0; y < H; y++)
            {
                float k = 1f - amount * (1f - y / (float)H);
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    Color32 p = Px[i];
                    if (p.a == 0) continue;
                    Px[i] = new Color32((byte)(p.r * k), (byte)(p.g * k), (byte)(p.b * k), p.a);
                }
            }
        }

        public Texture2D ToTexture()
        {
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            t.SetPixels32(Px);
            t.Apply();
            return t;
        }

        public Sprite ToSprite(float px = 0.5f, float py = 0.5f, float ppu = 16f)
        {
            var t = ToTexture();
            return Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(px, py), ppu, 0, SpriteMeshType.FullRect);
        }

        public Sprite ToWhiteSprite(float px = 0.5f, float py = 0.5f, float ppu = 16f)
        {
            var w = new PixelCanvas(W, H);
            for (int i = 0; i < Px.Length; i++)
                if (Px[i].a > 0) w.Px[i] = new Color32(255, 255, 255, Px[i].a);
            return w.ToSprite(px, py, ppu);
        }

        public SpritePair ToPair(float px = 0.5f, float py = 0.5f, float ppu = 16f)
        {
            return new SpritePair(ToSprite(px, py, ppu), ToWhiteSprite(px, py, ppu));
        }

        public static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Threadbound
{
    public class Biome
    {
        public Color32 bg, far, mid, rock, rockDark, moss, glow, wood;
        public Biome(Color32 bg, Color32 far, Color32 mid, Color32 rock, Color32 rockDark, Color32 moss, Color32 glow, Color32 wood)
        {
            this.bg = bg; this.far = far; this.mid = mid; this.rock = rock; this.rockDark = rockDark; this.moss = moss; this.glow = glow; this.wood = wood;
        }
    }

    // Every sprite in the game is generated here, in code. No asset files needed.
    public static class Art
    {
        public const float PPU = 16f;
        static bool ready;
        static Material spriteMat;

        public static Biome[] Biomes;

        // Player
        public static SpritePair PlayerBody, PlayerLeg, PlayerCape;
        public static Sprite Needle, Slash, ThrownNeedle;
        // Enemies
        public static SpritePair Crawler, FlyerBody, Lancer, Lance, BossBody, BossHead, BossArm;
        public static Sprite Wing, BossNeedle, Shockwave;
        // World
        public static Sprite Bench, ClawOrb, MaskItem, GateBar, Glow, Dot, Spark, Ring, Pixel;
        // UI
        public static Texture2D MaskFull, MaskEmpty, SilkFull, SilkEmpty, Vignette, White;

        static Color32 C(int r, int g, int b, int a = 255) { return new Color32((byte)r, (byte)g, (byte)b, (byte)a); }
        public static readonly Color32 Ink = new Color32(18, 13, 28, 255);

        public static Material SpriteMat
        {
            get
            {
                if (spriteMat == null)
                {
                    Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                    if (sh == null) sh = Shader.Find("Sprites/Default");
                    if (sh != null) spriteMat = new Material(sh);
                }
                return spriteMat;
            }
        }

        public static SpriteRenderer NewSR(string name, Transform parent, Sprite s, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            if (SpriteMat != null) sr.sharedMaterial = SpriteMat;
            return sr;
        }

        public static void Init()
        {
            if (ready) return;
            ready = true;

            Biomes = new Biome[]
            {
                // Mossgrave Hollow - teal moss
                new Biome(C(12,22,30), C(22,40,50), C(16,30,38), C(48,56,68), C(30,34,46), C(98,160,116), C(150,240,205), C(120,92,70)),
                // Hanging Gallery - violet silk
                new Biome(C(22,14,34), C(42,28,60), C(30,20,44), C(60,50,76), C(38,30,52), C(196,146,220), C(245,205,255), C(110,84,96)),
                // Bellway Rest - warm amber
                new Biome(C(30,21,15), C(56,40,26), C(42,30,20), C(74,60,46), C(48,38,28), C(226,176,92), C(255,224,150), C(130,96,60)),
                // The Loom - crimson
                new Biome(C(26,10,16), C(52,20,32), C(38,14,24), C(66,42,52), C(42,24,34), C(222,96,118), C(255,170,180), C(110,70,70)),
            };

            BuildPlayer();
            BuildEnemies();
            BuildBoss();
            BuildWorldBits();
            BuildUI();
        }

        // ---------------- Player: an original hooded weaver ----------------
        static void BuildPlayer()
        {
            Color32 hood = C(236, 224, 196), hoodShade = C(186, 170, 140), face = C(16, 12, 24), eye = C(255, 208, 92);
            Color32 cloak = C(46, 142, 136), cloakDark = C(28, 92, 90), scarf = C(222, 92, 60);

            var b = new PixelCanvas(20, 22);
            b.Poly(cloak, new Vector2(3, 1), new Vector2(17, 1), new Vector2(14, 12), new Vector2(6, 12));
            b.Poly(cloakDark, new Vector2(3, 1), new Vector2(8, 1), new Vector2(8, 12), new Vector2(6, 12));
            b.Rect(5, 11, 11, 2, scarf);
            b.Rect(4, 9, 3, 3, scarf);
            b.Poly(hood, new Vector2(4, 17), new Vector2(2, 21), new Vector2(9, 19));      // hood tip swept back
            b.Ellipse(10.5f, 15.5f, 6f, 5.2f, hood);
            b.Ellipse(8.5f, 15f, 3.5f, 4.2f, hoodShade);
            b.Ellipse(12.2f, 15f, 3.6f, 3.3f, face);
            b.Rect(11, 15, 1, 2, eye);
            b.Rect(14, 15, 1, 2, eye);
            b.Outline(Ink);
            PlayerBody = b.ToPair(0.5f, 0f);

            var l = new PixelCanvas(3, 5);
            l.Rect(1, 0, 1, 5, face);
            l.Rect(0, 0, 3, 1, face);
            PlayerLeg = l.ToPair(0.5f, 1f);

            var c = new PixelCanvas(14, 12);
            c.Poly(cloakDark, new Vector2(13, 11), new Vector2(13, 6), new Vector2(0, 1), new Vector2(4, 6));
            c.Poly(cloak, new Vector2(13, 11), new Vector2(13, 8), new Vector2(3, 4), new Vector2(6, 8));
            c.Outline(Ink);
            PlayerCape = c.ToPair(1f, 0.9f);

            var n = new PixelCanvas(22, 3);
            n.Line(4, 1.5f, 21, 1.5f, 1f, C(226, 234, 244));
            n.Rect(0, 0, 4, 3, C(90, 60, 50));
            n.Set(21, 1, C(255, 255, 255));
            Needle = n.ToSprite(0.12f, 0.5f);

            var t = new PixelCanvas(24, 5);
            t.Line(0, 2.5f, 23, 2.5f, 1.2f, C(240, 244, 255));
            t.Line(0, 2.5f, 10, 2.5f, 3f, C(255, 240, 210, 120));
            ThrownNeedle = t.ToSprite(0.8f, 0.5f);

            // Crescent slash: outer circle minus offset inner circle, fading toward the tips.
            int S = 48;
            var s = new PixelCanvas(S, S);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float d1 = new Vector2(px - 10, py - 24).magnitude;
                    float d2 = new Vector2(px - 3, py - 24).magnitude;
                    if (d1 < 23 && d2 > 21 && px > 12)
                    {
                        float tip = 1f - Mathf.Abs(py - 24) / 23f;
                        byte a = (byte)(255 * Mathf.Clamp01(tip * 1.6f));
                        s.Set(x, y, new Color32(255, 250, 235, a));
                    }
                }
            Slash = s.ToSprite(0.2f, 0.5f);
        }

        // ---------------- Enemies ----------------
        static void BuildEnemies()
        {
            // Mossgrub crawler
            var c = new PixelCanvas(24, 14);
            c.Ellipse(12, 5, 10, 6.5f, C(64, 104, 72));
            c.Ellipse(12, 7, 8, 4f, C(92, 140, 96));
            for (int x = 7; x <= 17; x += 5) c.Line(x, 2, x - 1, 11, 1f, C(40, 70, 50));
            c.Rect(19, 5, 2, 2, C(255, 120, 160));
            for (int x = 5; x <= 17; x += 4) c.Rect(x, 0, 1, 2, Ink);
            c.Outline(Ink);
            Crawler = c.ToPair(0.5f, 0.5f);

            // Duskwing flyer
            var f = new PixelCanvas(16, 16);
            f.Circle(8, 9, 5.5f, C(112, 70, 146));
            f.Circle(9, 10, 3.5f, C(146, 100, 186));
            f.Poly(C(80, 50, 110), new Vector2(6, 4), new Vector2(10, 4), new Vector2(8, 0));
            f.Rect(9, 9, 3, 3, C(130, 255, 240));
            f.Outline(Ink);
            FlyerBody = f.ToPair(0.5f, 0.5f);

            var w = new PixelCanvas(14, 8);
            w.Ellipse(7, 4, 6.5f, 3.2f, C(210, 228, 255, 150));
            w.Ellipse(7, 4, 4f, 1.4f, C(255, 255, 255, 110));
            Wing = w.ToSprite(0.1f, 0.3f);

            // Thornguard lancer
            var l = new PixelCanvas(20, 26);
            l.Rect(6, 0, 2, 6, Ink); l.Rect(12, 0, 2, 6, Ink);
            l.Ellipse(10, 11, 7, 7, C(150, 82, 62));
            l.Ellipse(9, 10, 5, 5, C(178, 104, 76));
            l.Ellipse(11, 19, 6, 5, C(214, 204, 182));
            l.Poly(C(214, 204, 182), new Vector2(8, 22), new Vector2(4, 25.5f), new Vector2(11, 23));
            l.Rect(13, 18, 3, 2, C(255, 70, 70));
            l.Outline(Ink);
            Lancer = l.ToPair(0.5f, 0f);

            var ln = new PixelCanvas(28, 5);
            ln.Line(0, 2.5f, 22, 2.5f, 2f, C(120, 90, 70));
            ln.Poly(C(220, 226, 236), new Vector2(20, 0), new Vector2(28, 2.5f), new Vector2(20, 5));
            ln.Outline(Ink);
            Lance = ln.ToPair(0.15f, 0.5f);
        }

        // ---------------- Boss: The Loom Warden ----------------
        static void BuildBoss()
        {
            Color32 robe = C(74, 52, 116), robeDark = C(46, 32, 76), gold = C(226, 184, 96), bone = C(230, 220, 204);

            var b = new PixelCanvas(48, 50);
            b.Poly(robe, new Vector2(4, 1), new Vector2(44, 1), new Vector2(34, 44), new Vector2(14, 44));
            b.Poly(robeDark, new Vector2(4, 1), new Vector2(18, 1), new Vector2(20, 44), new Vector2(14, 44));
            for (int i = 0; i < 6; i++) b.Line(8 + i * 6, 2, 18 + i * 2.5f, 40, 1f, robeDark);
            b.Rect(5, 1, 39, 3, gold);
            b.Rect(14, 40, 20, 4, gold);
            b.Circle(24, 26, 4, gold);
            b.Circle(24, 26, 2, C(255, 240, 200));
            b.Outline(Ink);
            BossBody = b.ToPair(0.5f, 0f);

            var h = new PixelCanvas(30, 28);
            h.Line(9, 14, 2, 27, 2f, gold);        // antennae
            h.Line(21, 14, 28, 27, 2f, gold);
            for (int i = 0; i < 4; i++) { h.Line(4 - i * 0.5f, 20 + i * 2, 1, 22 + i * 2, 1f, gold); h.Line(26 + i * 0.5f, 20 + i * 2, 29, 22 + i * 2, 1f, gold); }
            h.Ellipse(15, 9, 9, 9, bone);
            h.Ellipse(15, 7, 7, 5, C(200, 190, 176));
            Color32 eye = C(240, 210, 255);
            h.Rect(10, 10, 3, 2, eye); h.Rect(17, 10, 3, 2, eye);
            h.Rect(11, 6, 2, 2, eye); h.Rect(17, 6, 2, 2, eye);
            h.Outline(Ink);
            BossHead = h.ToPair(0.5f, 0.15f);

            var a = new PixelCanvas(8, 50);
            a.Rect(2, 0, 4, 10, robeDark);
            a.Line(4, 9, 4, 49, 2f, C(222, 230, 242));
            a.Rect(1, 9, 6, 2, gold);
            a.Outline(Ink);
            BossArm = a.ToPair(0.5f, 0.06f);

            var n = new PixelCanvas(5, 20);
            n.Poly(C(236, 210, 255), new Vector2(1, 20), new Vector2(4, 20), new Vector2(2.5f, 0));
            n.Line(2.5f, 6, 2.5f, 20, 1f, C(255, 255, 255));
            BossNeedle = n.ToSprite(0.5f, 0.2f);

            var sw = new PixelCanvas(24, 14);
            for (int y = 0; y < 14; y++)
                for (int x = 0; x < 24; x++)
                {
                    float dx = (x - 6) / 18f, dy = y / 14f;
                    float d = dx * dx + dy * dy;
                    if (d < 1f && d > 0.45f && x > 6) sw.Set(x, y, C(255, 200, 210, (int)(255 * (1f - dy))));
                }
            Shockwave = sw.ToSprite(0.5f, 0f);
        }

        // ---------------- World bits & FX ----------------
        static void BuildWorldBits()
        {
            var b = new PixelCanvas(32, 16);
            Color32 wood = C(130, 96, 66), woodDark = C(84, 60, 44), iron = C(70, 70, 86);
            b.Rect(3, 0, 2, 6, iron); b.Rect(27, 0, 2, 6, iron);
            b.Rect(1, 5, 30, 3, wood);
            b.Rect(1, 5, 30, 1, woodDark);
            b.Rect(3, 8, 2, 6, iron); b.Rect(27, 8, 2, 6, iron);
            b.Rect(2, 11, 28, 3, wood);
            b.Rect(2, 11, 28, 1, woodDark);
            b.Outline(Ink);
            Bench = b.ToSprite(0.5f, 0f);

            Glow = SoftCircle(32, 1f);
            Dot = SoftCircle(4, 0.2f);

            var sp = new PixelCanvas(11, 11);
            sp.Line(5.5f, 0, 5.5f, 11, 1f, C(255, 255, 255));
            sp.Line(0, 5.5f, 11, 5.5f, 1f, C(255, 255, 255));
            sp.Line(2, 2, 9, 9, 1f, C(255, 255, 255, 170));
            sp.Line(2, 9, 9, 2, 1f, C(255, 255, 255, 170));
            Spark = sp.ToSprite();

            var r = new PixelCanvas(40, 40);
            for (int y = 0; y < 40; y++)
                for (int x = 0; x < 40; x++)
                {
                    float d = new Vector2(x + 0.5f - 20, y + 0.5f - 20).magnitude;
                    if (d < 19.5f && d > 16.5f) r.Set(x, y, C(255, 255, 255));
                }
            Ring = r.ToSprite();

            var o = new PixelCanvas(18, 18);
            o.Circle(9, 9, 8, C(255, 210, 255, 90));
            o.Circle(9, 9, 6, C(240, 180, 255));
            o.Line(5, 5, 7, 13, 1.4f, C(60, 30, 80));
            o.Line(9, 4, 9, 14, 1.4f, C(60, 30, 80));
            o.Line(13, 5, 11, 13, 1.4f, C(60, 30, 80));
            o.Outline(Ink);
            ClawOrb = o.ToSprite();

            var m = MaskCanvas(C(246, 240, 228), C(20, 16, 28));
            MaskItem = m.ToSprite();

            var g = new PixelCanvas(16, 16);
            g.Rect(3, 0, 3, 16, C(90, 70, 90)); g.Rect(10, 0, 3, 16, C(90, 70, 90));
            g.Rect(3, 0, 1, 16, C(130, 110, 130)); g.Rect(10, 0, 1, 16, C(130, 110, 130));
            g.Rect(0, 13, 16, 2, C(70, 54, 70));
            g.Poly(C(160, 150, 170), new Vector2(3, 0), new Vector2(6, 0), new Vector2(4.5f, -3));
            GateBar = g.ToSprite(0.5f, 0f);

            var px = new PixelCanvas(1, 1);
            px.Set(0, 0, C(255, 255, 255));
            Pixel = px.ToSprite(0.5f, 0.5f, 1f);
        }

        static Sprite SoftCircle(int size, float soft)
        {
            var c = new PixelCanvas(size, size);
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = new Vector2(x + 0.5f - r, y + 0.5f - r).magnitude / r;
                    float a = Mathf.Clamp01(1f - d);
                    a = soft > 0.5f ? a * a : (d < 0.9f ? 1f : 0f);
                    c.Set(x, y, new Color32(255, 255, 255, (byte)(255 * a)));
                }
            return c.ToSprite(0.5f, 0.5f, size >= 16 ? 16f : 16f);
        }

        static PixelCanvas MaskCanvas(Color32 fill, Color32 eyes)
        {
            var m = new PixelCanvas(16, 18);
            m.Ellipse(8, 9, 6.5f, 8f, fill);
            m.Poly(fill, new Vector2(2, 13), new Vector2(1, 18), new Vector2(6, 15));
            m.Poly(fill, new Vector2(14, 13), new Vector2(15, 18), new Vector2(10, 15));
            m.Ellipse(5.5f, 9, 1.6f, 2.6f, eyes);
            m.Ellipse(10.5f, 9, 1.6f, 2.6f, eyes);
            m.Outline(Ink);
            return m;
        }

        // ---------------- UI ----------------
        static void BuildUI()
        {
            White = Texture2D.whiteTexture;
            MaskFull = MaskCanvas(C(246, 240, 228), C(20, 16, 28)).ToTexture();
            var e = new PixelCanvas(16, 18);
            var full = MaskCanvas(C(60, 56, 70), C(30, 26, 38));
            System.Array.Copy(full.Px, e.Px, e.Px.Length);
            MaskEmpty = e.ToTexture();

            SilkFull = Diamond(C(250, 236, 210)).ToTexture();
            SilkEmpty = Diamond(C(56, 50, 66)).ToTexture();

            int vw = 160, vh = 90;
            var v = new PixelCanvas(vw, vh);
            for (int y = 0; y < vh; y++)
                for (int x = 0; x < vw; x++)
                {
                    float dx = (x + 0.5f) / vw * 2f - 1f, dy = (y + 0.5f) / vh * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy * 1.1f);
                    float a = Mathf.Clamp01((d - 0.55f) / 0.75f);
                    v.Set(x, y, new Color32(4, 2, 8, (byte)(220 * a * a)));
                }
            Vignette = v.ToTexture();
            Vignette.filterMode = FilterMode.Bilinear;
        }

        static PixelCanvas Diamond(Color32 c)
        {
            var d = new PixelCanvas(9, 13);
            d.Poly(c, new Vector2(4.5f, 0), new Vector2(9, 6.5f), new Vector2(4.5f, 13), new Vector2(0, 6.5f));
            d.Outline(Ink);
            return d;
        }

        // ---------------- Terrain painting ----------------
        public static Sprite PaintTerrain(Room room, int margin, Biome bio, int seed)
        {
            const int T = 16;
            int tw = room.W + margin * 2, th = room.H + margin * 2;
            var cv = new PixelCanvas(tw * T, th * T);

            // distance-to-air (in tiles, capped) for interior darkening
            int[,] dist = new int[tw, th];
            for (int ty = 0; ty < th; ty++)
                for (int tx = 0; tx < tw; tx++)
                    dist[tx, ty] = room.PaintSolid(tx - margin, ty - margin) ? 9 : 0;
            for (int pass = 0; pass < 4; pass++)
                for (int ty = 0; ty < th; ty++)
                    for (int tx = 0; tx < tw; tx++)
                    {
                        if (dist[tx, ty] == 0) continue;
                        int m = 9;
                        if (tx > 0) m = Mathf.Min(m, dist[tx - 1, ty] + 1);
                        if (tx < tw - 1) m = Mathf.Min(m, dist[tx + 1, ty] + 1);
                        if (ty > 0) m = Mathf.Min(m, dist[tx, ty - 1] + 1);
                        if (ty < th - 1) m = Mathf.Min(m, dist[tx, ty + 1] + 1);
                        dist[tx, ty] = m;
                    }

            Color32 rock = bio.rock, dark = bio.rockDark, moss = bio.moss;
            Color32 mossDark = Mul(moss, 0.62f);

            for (int ty = 0; ty < th; ty++)
                for (int tx = 0; tx < tw; tx++)
                {
                    int rx = tx - margin, ry = ty - margin;
                    if (!room.PaintSolid(rx, ry)) continue;
                    bool airUp = !room.PaintSolid(rx, ry + 1), airDown = !room.PaintSolid(rx, ry - 1);
                    bool airL = !room.PaintSolid(rx - 1, ry), airR = !room.PaintSolid(rx + 1, ry);
                    float depth = Mathf.Clamp01((dist[tx, ty] - 1) / 4f);
                    for (int py = 0; py < T; py++)
                        for (int px = 0; px < T; px++)
                        {
                            int gx = tx * T + px, gy = ty * T + py;
                            float n = PixelCanvas.Hash(gx >> 1, gy >> 1, seed);
                            float n2 = PixelCanvas.Hash(gx >> 3, gy >> 3, seed + 7);
                            Color32 col = Lerp(rock, dark, depth * 0.85f + (n2 - 0.5f) * 0.3f);
                            col = Mul(col, 0.92f + n * 0.16f);
                            if (airUp && py >= T - 1 - (int)(PixelCanvas.Hash(gx, ty, seed + 3) * 3)) col = moss;
                            else if (airUp && py >= T - 5) col = Lerp(col, mossDark, 0.7f);
                            if (airDown && py == 0) col = Mul(col, 0.6f);
                            if (airL && px == 0) col = Lerp(col, moss, 0.25f);
                            if (airR && px == T - 1) col = Lerp(col, moss, 0.25f);
                            cv.Set(gx, gy, col);
                        }
                    // grass blades into the air tile above
                    if (airUp)
                        for (int px = 0; px < T; px++)
                        {
                            float h = PixelCanvas.Hash(tx * T + px, ty, seed + 11);
                            if (h > 0.55f)
                            {
                                int len = 1 + (int)((h - 0.55f) * 11f);
                                for (int k = 0; k < len; k++) cv.Set(tx * T + px, (ty + 1) * T + k, k == len - 1 ? Lerp(moss, bio.glow, 0.3f) : moss);
                            }
                        }
                    // hanging roots below
                    if (airDown)
                        for (int px = 1; px < T; px += 3)
                        {
                            float h = PixelCanvas.Hash(tx * T + px, ty, seed + 23);
                            if (h > 0.72f)
                            {
                                int len = 2 + (int)((h - 0.72f) * 40f);
                                for (int k = 1; k <= len; k++) cv.Set(tx * T + px, ty * T - k, mossDark);
                                if (h > 0.93f) cv.Set(tx * T + px, ty * T - len - 1, bio.glow);
                            }
                        }
                }

            // one-way ledges and thorns
            for (int ry = 0; ry < room.H; ry++)
                for (int rx = 0; rx < room.W; rx++)
                {
                    char ch = room.Cell(rx, ry);
                    int ox = (rx + margin) * T, oy = (ry + margin) * T;
                    if (ch == '=')
                    {
                        Color32 wood = bio.wood;
                        cv.Rect(ox, oy + T - 5, T, 5, wood);
                        cv.Rect(ox, oy + T - 1, T, 1, Mul(wood, 1.3f));
                        cv.Rect(ox, oy + T - 5, T, 1, Mul(wood, 0.55f));
                        if (room.Cell(rx - 1, ry) != '=') { cv.Rect(ox + 2, oy + 2, 2, T - 7, Mul(wood, 0.6f)); }
                        if (room.Cell(rx + 1, ry) != '=') { cv.Rect(ox + T - 4, oy + 2, 2, T - 7, Mul(wood, 0.6f)); }
                        for (int k = 0; k < T; k += 5) cv.Set(ox + k, oy + T - 3, Mul(wood, 0.7f));
                    }
                    else if (ch == '^')
                    {
                        bool down = room.PaintSolid(rx, ry + 1) && !room.PaintSolid(rx, ry - 1);
                        Color32 bone = new Color32(226, 214, 196, 255);
                        for (int k = 0; k < 3; k++)
                        {
                            float bx = ox + 1 + k * 5;
                            float hgt = 9 + PixelCanvas.Hash(rx, k, seed) * 5;
                            if (!down)
                            {
                                cv.Poly(Ink, new Vector2(bx - 1, oy), new Vector2(bx + 6, oy), new Vector2(bx + 2.5f, oy + hgt + 1));
                                cv.Poly(bone, new Vector2(bx, oy), new Vector2(bx + 5, oy), new Vector2(bx + 2.5f, oy + hgt));
                            }
                            else
                            {
                                cv.Poly(Ink, new Vector2(bx - 1, oy + T), new Vector2(bx + 6, oy + T), new Vector2(bx + 2.5f, oy + T - hgt - 1));
                                cv.Poly(bone, new Vector2(bx, oy + T), new Vector2(bx + 5, oy + T), new Vector2(bx + 2.5f, oy + T - hgt));
                            }
                        }
                    }
                }

            var tex = cv.ToTexture();
            return Sprite.Create(tex, new Rect(0, 0, cv.W, cv.H), new Vector2(0, 0), PPU, 0, SpriteMeshType.FullRect);
        }

        // Background silhouettes (stalactites, pillars, hanging threads). 4 px per world unit.
        public static Sprite PaintBackdrop(int wUnits, int hUnits, Color32 col, Color32 glow, int seed, bool near)
        {
            const int P = 4;
            int W = wUnits * P, H = hUnits * P;
            var cv = new PixelCanvas(W, H);
            var rnd = new System.Random(seed);
            int count = wUnits / (near ? 6 : 4);
            for (int i = 0; i < count; i++)
            {
                float x = (float)rnd.NextDouble() * W;
                float wdt = (near ? 10 : 6) + (float)rnd.NextDouble() * (near ? 26 : 16);
                float len = H * (0.15f + (float)rnd.NextDouble() * (near ? 0.35f : 0.45f));
                // from the top
                cv.Poly(col, new Vector2(x - wdt, H), new Vector2(x + wdt, H), new Vector2(x + wdt * 0.2f, H - len));
                // from the bottom
                float x2 = (float)rnd.NextDouble() * W;
                float len2 = H * (0.1f + (float)rnd.NextDouble() * 0.3f);
                cv.Poly(col, new Vector2(x2 - wdt * 1.4f, 0), new Vector2(x2 + wdt * 1.4f, 0), new Vector2(x2 + wdt * 0.4f, len2), new Vector2(x2 - wdt * 0.5f, len2 * 0.8f));
            }
            // hanging silk threads with little glowing cocoons
            for (int i = 0; i < wUnits / 5; i++)
            {
                int x = rnd.Next(0, W);
                int len = (int)(H * (0.1f + rnd.NextDouble() * 0.5f));
                for (int k = 0; k < len; k++) cv.Set(x, H - 1 - k, col);
                if (!near || rnd.NextDouble() < 0.5)
                {
                    Color32 g2 = glow; g2.a = (byte)(near ? 200 : 110);
                    cv.Ellipse(x + 0.5f, H - len, 1.6f, 2.6f, g2);
                }
            }
            // light shafts on the far layer
            if (!near)
            {
                for (int i = 0; i < 3; i++)
                {
                    float x = (float)rnd.NextDouble() * W;
                    Color32 s = glow; s.a = 16;
                    for (int y = 0; y < H; y++)
                    {
                        float cx = x + (H - y) * 0.35f;
                        for (int k = -10; k <= 10; k++) cv.Blend((int)cx + k, y, s);
                    }
                }
            }
            var tex = cv.ToTexture();
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), P, 0, SpriteMeshType.FullRect);
        }

        public static Color32 Lerp(Color32 a, Color32 b, float t)
        {
            t = Mathf.Clamp01(t);
            return new Color32((byte)(a.r + (b.r - a.r) * t), (byte)(a.g + (b.g - a.g) * t), (byte)(a.b + (b.b - a.b) * t), (byte)(a.a + (b.a - a.a) * t));
        }

        public static Color32 Mul(Color32 a, float k)
        {
            return new Color32((byte)Mathf.Clamp(a.r * k, 0, 255), (byte)Mathf.Clamp(a.g * k, 0, 255), (byte)Mathf.Clamp(a.b * k, 0, 255), a.a);
        }
    }
}

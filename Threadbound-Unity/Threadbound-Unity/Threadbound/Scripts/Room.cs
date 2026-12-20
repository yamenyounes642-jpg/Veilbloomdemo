using System.Collections.Generic;
using UnityEngine;

namespace Threadbound
{
    // A loaded room: tile grid for collision + all generated visuals + its entities.
    public class Room : MonoBehaviour
    {
        public const int Margin = 14;
        public RoomDef def;
        public int W, H;
        public Biome bio;
        public bool gatesClosed;
        public readonly List<Vector2> benches = new List<Vector2>();
        public Boss boss;

        char[,] grid;
        readonly List<Object> owned = new List<Object>();
        readonly List<SpriteRenderer> gateSRs = new List<SpriteRenderer>();
        readonly List<float> gateBaseY = new List<float>();
        SpriteRenderer farSR, nearSR;
        float gateAnim;
        float moteTimer;

        public static Room Create(RoomDef def)
        {
            var go = new GameObject("Room_" + def.key);
            var r = go.AddComponent<Room>();
            r.Build(def);
            return r;
        }

        static bool IsDoor(char c) { return c >= '1' && c <= '9'; }

        public char Cell(int x, int y)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return '#';
            return grid[x, y];
        }

        public bool Solid(int x, int y)
        {
            if (y < 0 || y >= H) return true;
            if (x < 0 || x >= W) return !IsDoor(grid[Mathf.Clamp(x, 0, W - 1), y]);
            char c = grid[x, y];
            return c == '#' || (c == 'g' && gatesClosed);
        }

        public bool PaintSolid(int x, int y)
        {
            if (y < 0 || y >= H) return true;
            if (x < 0 || x >= W) return !IsDoor(grid[Mathf.Clamp(x, 0, W - 1), y]);
            return grid[x, y] == '#';
        }

        public bool OneWay(int x, int y) { return Cell(x, y) == '='; }
        public bool Spike(int x, int y) { return Cell(x, y) == '^'; }

        public bool SolidAt(Vector2 p) { return Solid(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y)); }

        // Thorn tiles only hurt in their lower 70% so grazing the tips feels fair.
        public bool HazardOverlap(Rect r)
        {
            int x0 = Mathf.FloorToInt(r.xMin), x1 = Mathf.FloorToInt(r.xMax);
            int y0 = Mathf.FloorToInt(r.yMin), y1 = Mathf.FloorToInt(r.yMax);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    if (Spike(x, y) && r.Overlaps(new Rect(x + 0.1f, y, 0.8f, 0.7f))) return true;
            return false;
        }

        public bool SafeGround(Vector2 pos, float hy)
        {
            int fy = Mathf.FloorToInt(pos.y - hy - 0.05f);
            int cx = Mathf.FloorToInt(pos.x);
            for (int dx = -2; dx <= 2; dx++)
                for (int dy = -1; dy <= 2; dy++)
                    if (Spike(cx + dx, fy + dy)) return false;
            return Solid(cx, fy) || OneWay(cx, fy);
        }

        public bool FindDoor(int side, float y, out char digit)
        {
            int x = side < 0 ? 0 : W - 1;
            int ty = Mathf.FloorToInt(y);
            for (int d = 0; d <= 5; d++)
            {
                int[] tries = { ty - d, ty + d };
                foreach (int yy in tries)
                    if (yy >= 0 && yy < H && IsDoor(grid[x, yy])) { digit = grid[x, yy]; return true; }
            }
            digit = '0';
            return false;
        }

        // Feet position just inside the given door, and which way to face.
        public Vector2 DoorSpawn(char digit, out int facing)
        {
            int minY = int.MaxValue, dx = 0;
            for (int y = 0; y < H; y++)
            {
                if (grid[0, y] == digit) { minY = Mathf.Min(minY, y); dx = 0; }
                if (grid[W - 1, y] == digit) { minY = Mathf.Min(minY, y); dx = W - 1; }
            }
            if (minY == int.MaxValue) { facing = 1; return benches.Count > 0 ? benches[0] : new Vector2(3, 3); }
            facing = dx == 0 ? 1 : -1;
            return new Vector2(dx == 0 ? 1.7f : W - 1.7f, minY);
        }

        public string RoomTarget(char digit, out char toDigit)
        {
            foreach (var d in def.doors)
                if (d.digit == digit) { toDigit = d.toDigit; return d.toRoom; }
            toDigit = '1';
            return null;
        }

        public HintDef ActiveHint(Vector2 p)
        {
            HintDef best = null;
            float bestD = 999f;
            foreach (var h in def.hints)
            {
                float dx = Mathf.Abs(p.x - (h.x + 0.5f)), dy = Mathf.Abs(p.y - (h.y + 0.7f));
                if (dx < 3.6f && dy < 3f && dx < bestD) { best = h; bestD = dx; }
            }
            return best;
        }

        void Build(RoomDef d)
        {
            def = d;
            W = d.W; H = d.H;
            grid = new char[W, H];
            for (int row = 0; row < H; row++)
            {
                string s = d.rows[row];
                int y = H - 1 - row;
                for (int x = 0; x < W; x++) grid[x, y] = x < s.Length ? s[x] : '#';
            }
            bio = Art.Biomes[d.biome % Art.Biomes.Length];
            int seed = 17;
            foreach (char ch in d.key) seed = seed * 31 + ch;

            var terrain = Art.PaintTerrain(this, Margin, bio, seed);
            Own(terrain);
            var tsr = Art.NewSR("Terrain", transform, terrain, 0);
            tsr.transform.position = new Vector3(-Margin, -Margin, 0f);

            var far = Art.PaintBackdrop(W + 70, H + 44, bio.far, bio.glow, seed + 1, false);
            var near = Art.PaintBackdrop(W + 50, H + 36, bio.mid, bio.glow, seed + 2, true);
            Own(far); Own(near);
            farSR = Art.NewSR("BackdropFar", transform, far, -100);
            nearSR = Art.NewSR("BackdropNear", transform, near, -90);

            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    char c = grid[x, y];
                    Vector2 cellBottom = new Vector2(x + 0.5f, y);
                    switch (c)
                    {
                        case 'B':
                            benches.Add(cellBottom);
                            Art.NewSR("Bench", transform, Art.Bench, 2).transform.position = cellBottom;
                            var lamp = Art.NewSR("BenchGlow", transform, Art.Glow, -5);
                            lamp.transform.position = cellBottom + new Vector2(0, 1.2f);
                            lamp.transform.localScale = Vector3.one * 3.5f;
                            lamp.color = new Color(bio.glow.r / 255f, bio.glow.g / 255f, bio.glow.b / 255f, 0.18f);
                            break;
                        case 'W':
                        case 'M':
                            string id = d.key + ":" + c;
                            if (!Game.I.collected.Contains(id)) Pickup.Spawn(this, c == 'W' ? Pickup.Kind.Claw : Pickup.Kind.Mask, cellBottom + new Vector2(0, 0.9f), id);
                            break;
                        case 'c': Enemy.Spawn<Crawler>(this, cellBottom); break;
                        case 'f': Enemy.Spawn<Flyer>(this, cellBottom + new Vector2(0, 0.5f)); break;
                        case 'l': Enemy.Spawn<Lancer>(this, cellBottom); break;
                        case 'K':
                            if (!Game.I.bossDefeated) boss = Enemy.Spawn<Boss>(this, cellBottom);
                            break;
                        case 'g':
                            var g = Art.NewSR("Gate", transform, Art.GateBar, 3);
                            g.transform.position = new Vector3(x + 0.5f, y, 0f);
                            gateSRs.Add(g);
                            gateBaseY.Add(y);
                            break;
                    }
                }
            SetGates(false, true);
        }

        void Own(Sprite s) { if (s != null) { owned.Add(s); owned.Add(s.texture); } }

        public void SetGates(bool closed, bool instant = false)
        {
            if (closed != gatesClosed && !instant) Sfx.Play("gate", 0.8f, 0f);
            gatesClosed = closed;
            if (instant) gateAnim = closed ? 1f : 0f;
        }

        public void UpdateParallax(Vector3 cam)
        {
            Vector2 center = new Vector2(W * 0.5f, H * 0.5f);
            if (farSR != null) farSR.transform.position = new Vector3(center.x + (cam.x - center.x) * 0.82f, center.y + (cam.y - center.y) * 0.82f, 0f);
            if (nearSR != null) nearSR.transform.position = new Vector3(center.x + (cam.x - center.x) * 0.55f, center.y + (cam.y - center.y) * 0.55f, 0f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            gateAnim = Mathf.MoveTowards(gateAnim, gatesClosed ? 1f : 0f, dt * 4f);
            for (int i = 0; i < gateSRs.Count; i++)
            {
                gateSRs[i].enabled = gateAnim > 0.01f;
                gateSRs[i].transform.position = new Vector3(gateSRs[i].transform.position.x, gateBaseY[i] + (1f - gateAnim) * 4f, 0f);
            }

            // ambient floating motes around the camera
            if (Game.I == null || Game.I.cam == null) return;
            moteTimer -= dt;
            if (moteTimer <= 0f)
            {
                moteTimer = 0.12f;
                Vector3 c = Game.I.cam.transform.position;
                Vector2 p = new Vector2(c.x + Random.Range(-18f, 18f), c.y + Random.Range(-10f, 8f));
                Color gc = new Color(bio.glow.r / 255f, bio.glow.g / 255f, bio.glow.b / 255f, 0.7f);
                Fx.I.Spawn(Art.Dot, p, new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(0.2f, 0.8f)), Random.Range(3f, 6f),
                    Random.Range(0.8f, 1.6f), 0f, gc, new Color(gc.r, gc.g, gc.b, 0f), 0f, 0.2f, -40, true);
            }
        }

        void OnDestroy()
        {
            foreach (var o in owned) if (o != null) Destroy(o);
        }
    }
}

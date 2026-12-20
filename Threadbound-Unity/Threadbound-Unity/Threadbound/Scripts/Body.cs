using UnityEngine;

namespace Threadbound
{
    // Axis-aligned box that moves through the tile grid (1 tile = 1 unit).
    // Hand-rolled instead of Rigidbody2D for tight, predictable platforming.
    public class Body
    {
        public Vector2 pos, vel;
        public float hx, hy;
        public bool grounded, hitWallL, hitWallR, hitCeiling;
        public bool dropThrough;
        public bool useOneWay = true;
        const float Skin = 0.002f;

        public Body(float halfW, float halfH) { hx = halfW; hy = halfH; }

        public Rect Bounds { get { return new Rect(pos.x - hx, pos.y - hy, hx * 2f, hy * 2f); } }
        public float Bottom { get { return pos.y - hy; } }

        public void Move(Room room, float dt)
        {
            hitWallL = hitWallR = hitCeiling = false;
            Vector2 d = vel * dt;
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)) / 0.2f));
            Vector2 s = d / steps;
            bool landed = false;
            for (int i = 0; i < steps; i++)
            {
                if (s.x != 0f && !StepX(room, s.x)) s.x = 0f;
                if (s.y != 0f)
                {
                    int r = StepY(room, s.y);
                    if (r != 0) { if (r < 0) landed = true; s.y = 0f; }
                }
            }
            grounded = landed || (vel.y <= 0.01f && OnGround(room));
        }

        bool StepX(Room room, float dx)
        {
            float nx = pos.x + dx;
            int y0 = Mathf.FloorToInt(pos.y - hy + Skin), y1 = Mathf.FloorToInt(pos.y + hy - Skin);
            if (dx > 0)
            {
                int tx = Mathf.FloorToInt(nx + hx);
                for (int ty = y0; ty <= y1; ty++)
                    if (room.Solid(tx, ty)) { pos.x = tx - hx - Skin; vel.x = 0f; hitWallR = true; return false; }
            }
            else
            {
                int tx = Mathf.FloorToInt(nx - hx);
                for (int ty = y0; ty <= y1; ty++)
                    if (room.Solid(tx, ty)) { pos.x = tx + 1 + hx + Skin; vel.x = 0f; hitWallL = true; return false; }
            }
            pos.x = nx;
            return true;
        }

        // returns 0 = moved freely, -1 = landed, 1 = bumped ceiling
        int StepY(Room room, float dy)
        {
            float ny = pos.y + dy;
            int x0 = Mathf.FloorToInt(pos.x - hx + Skin), x1 = Mathf.FloorToInt(pos.x + hx - Skin);
            if (dy > 0)
            {
                int ty = Mathf.FloorToInt(ny + hy);
                for (int tx = x0; tx <= x1; tx++)
                    if (room.Solid(tx, ty)) { pos.y = ty - hy - Skin; vel.y = 0f; hitCeiling = true; return 1; }
            }
            else
            {
                float oldBottom = pos.y - hy;
                int ty = Mathf.FloorToInt(ny - hy);
                for (int tx = x0; tx <= x1; tx++)
                {
                    bool hit = room.Solid(tx, ty) ||
                               (useOneWay && !dropThrough && room.OneWay(tx, ty) && oldBottom >= ty + 1 - 0.01f);
                    if (hit) { pos.y = ty + 1 + hy + Skin; vel.y = 0f; return -1; }
                }
            }
            pos.y = ny;
            return 0;
        }

        public bool OnGround(Room room)
        {
            float b = pos.y - hy;
            int ty = Mathf.FloorToInt(b - 0.04f);
            int x0 = Mathf.FloorToInt(pos.x - hx + Skin), x1 = Mathf.FloorToInt(pos.x + hx - Skin);
            for (int tx = x0; tx <= x1; tx++)
            {
                if (room.Solid(tx, ty)) return true;
                if (useOneWay && !dropThrough && room.OneWay(tx, ty) && b >= ty + 1 - 0.05f) return true;
            }
            return false;
        }

        public bool OnOneWayOnly(Room room)
        {
            int ty = Mathf.FloorToInt(pos.y - hy - 0.04f);
            int x0 = Mathf.FloorToInt(pos.x - hx + Skin), x1 = Mathf.FloorToInt(pos.x + hx - Skin);
            bool any = false;
            for (int tx = x0; tx <= x1; tx++)
            {
                if (room.Solid(tx, ty)) return false;
                if (room.OneWay(tx, ty)) any = true;
            }
            return any;
        }

        // Is there a wall touching our side? dir = -1 left, +1 right.
        public bool TouchingWall(Room room, int dir)
        {
            float x = dir > 0 ? pos.x + hx + 0.06f : pos.x - hx - 0.06f;
            int tx = Mathf.FloorToInt(x);
            int ya = Mathf.FloorToInt(pos.y - hy * 0.5f), yb = Mathf.FloorToInt(pos.y + hy * 0.5f);
            return room.Solid(tx, ya) && room.Solid(tx, yb);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Threadbound
{
    public class Projectile : MonoBehaviour
    {
        public Vector2 pos, vel, half;
        public bool fromPlayer, pierce, hitsWalls, noRotate;
        public int damage;
        public float life, delay, offsetY;
        SpriteRenderer sr, line;
        readonly HashSet<Enemy> hit = new HashSet<Enemy>();

        public static Projectile Spawn(Sprite s, Vector2 pos, Vector2 vel, Vector2 half, bool fromPlayer, int damage, float life,
                                       bool pierce, bool hitsWalls, float delay = 0f)
        {
            var go = new GameObject(fromPlayer ? "PlayerNeedle" : "BossProjectile");
            go.transform.SetParent(Game.I.room.transform, false);
            var p = go.AddComponent<Projectile>();
            p.pos = pos; p.vel = vel; p.half = half; p.fromPlayer = fromPlayer; p.damage = damage;
            p.life = life; p.pierce = pierce; p.hitsWalls = hitsWalls; p.delay = delay;
            p.sr = Art.NewSR("sprite", go.transform, s, 26);
            go.transform.position = pos;
            if (delay > 0f)
            {
                // telegraph: a faint line down to the floor
                float len = 0f;
                var room = Game.I.room;
                while (len < 30f && !room.SolidAt(pos + new Vector2(0f, -len - 0.5f))) len += 0.5f;
                p.line = Art.NewSR("tell", go.transform, Art.Pixel, 6);
                p.line.transform.localPosition = new Vector3(0f, -len * 0.5f, 0f);
                p.line.transform.localScale = new Vector3(0.08f, len, 1f);
                p.line.color = new Color(1f, 0.7f, 0.9f, 0.25f);
                p.sr.color = new Color(1f, 1f, 1f, 0.4f);
            }
            p.Orient();
            return p;
        }

        public void Tint(Color c) { if (sr != null) sr.color = c; }

        void Orient()
        {
            if (!noRotate && vel.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg);
        }

        void Update()
        {
            if (Game.I == null || Game.I.State != GState.Playing) return;
            float dt = Time.deltaTime;
            if (delay > 0f)
            {
                delay -= dt;
                if (line != null) line.color = new Color(1f, 0.7f, 0.9f, 0.15f + 0.25f * Mathf.Abs(Mathf.Sin(Time.time * 18f)));
                if (delay <= 0f) { if (line != null) line.enabled = false; sr.color = Color.white; }
                return;
            }
            pos += vel * dt;
            life -= dt;
            transform.position = new Vector3(pos.x, pos.y, 0f);
            Orient();
            Vector2 c = pos + new Vector2(0f, offsetY);
            Rect box = new Rect(c - half, half * 2f);
            var room = Game.I.room;

            if (hitsWalls && room.SolidAt(c + new Vector2(Mathf.Sign(vel.x) * half.x * (Mathf.Abs(vel.x) > 0.1f ? 1f : 0f), Mathf.Sign(vel.y) * half.y * (Mathf.Abs(vel.y) > 0.1f ? 1f : 0f))))
            {
                Fx.I.HitSpark(c, new Color(1f, 0.85f, 0.95f));
                Destroy(gameObject);
                return;
            }

            if (fromPlayer)
            {
                var list = new List<Enemy>(Game.I.enemies);
                foreach (var e in list)
                {
                    if (e == null || !e.alive || hit.Contains(e) || !box.Overlaps(e.HurtBox)) continue;
                    hit.Add(e);
                    e.Hit(damage, vel.normalized);
                    Game.I.HitStop(0.04f);
                    Fx.I.HitSpark(e.body.pos, Color.white);
                    if (!pierce) { Destroy(gameObject); return; }
                }
            }
            else
            {
                var p = Game.I.player;
                if (p != null && !p.dead && box.Overlaps(p.HurtBox))
                {
                    p.Hurt(damage, pos - vel.normalized);
                    Destroy(gameObject);
                    return;
                }
            }

            if (life <= 0f) Destroy(gameObject);
        }
    }
}

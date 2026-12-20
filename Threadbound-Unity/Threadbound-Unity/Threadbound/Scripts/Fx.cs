using System.Collections.Generic;
using UnityEngine;

namespace Threadbound
{
    // Pooled sprite particles: dust, sparks, silk wisps, afterimages, rings.
    public class Fx : MonoBehaviour
    {
        public static Fx I;

        class P
        {
            public SpriteRenderer sr;
            public Vector2 pos, vel;
            public float life, max, s0, s1, grav, drag, rot, spin, wob, mirror = 1f;
            public Color c0, c1;
            public bool active, wobble;
        }

        readonly List<P> pool = new List<P>();
        int cursor;

        void Awake()
        {
            I = this;
            for (int i = 0; i < 320; i++)
            {
                var p = new P();
                p.sr = Art.NewSR("fx", transform, Art.Dot, 30);
                p.sr.enabled = false;
                pool.Add(p);
            }
        }

        public void Spawn(Sprite s, Vector2 pos, Vector2 vel, float life, float size0, float size1, Color c0, Color c1,
                          float gravity, float drag, int order, bool wobble = false, float spin = 0f)
        {
            P p = pool[cursor];
            cursor = (cursor + 1) % pool.Count;
            p.active = true;
            p.sr.enabled = true;
            p.sr.sprite = s;
            p.sr.sortingOrder = order;
            p.pos = pos; p.vel = vel;
            p.life = p.max = Mathf.Max(0.01f, life);
            p.s0 = size0; p.s1 = size1;
            p.c0 = c0; p.c1 = c1;
            p.grav = gravity; p.drag = drag;
            p.wobble = wobble; p.wob = Random.value * 10f;
            p.rot = spin != 0f ? Random.Range(0f, 360f) : 0f; p.spin = spin; p.mirror = 1f;
            Apply(p, 0f);
        }

        void Apply(P p, float t)
        {
            float s = Mathf.Lerp(p.s0, p.s1, t);
            p.sr.transform.position = new Vector3(p.pos.x, p.pos.y, 0f);
            p.sr.transform.localScale = new Vector3(s * p.mirror, s, 1f);
            p.sr.transform.localRotation = Quaternion.Euler(0, 0, p.rot);
            p.sr.color = Color.Lerp(p.c0, p.c1, t);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < pool.Count; i++)
            {
                P p = pool[i];
                if (!p.active) continue;
                p.life -= dt;
                if (p.life <= 0f) { p.active = false; p.sr.enabled = false; continue; }
                p.vel.y -= p.grav * dt;
                p.vel *= Mathf.Max(0f, 1f - p.drag * dt);
                Vector2 v = p.vel;
                if (p.wobble) { p.wob += dt * 2f; v.x += Mathf.Sin(p.wob) * 0.4f; }
                p.pos += v * dt;
                p.rot += p.spin * dt;
                Apply(p, 1f - p.life / p.max);
            }
        }

        public void Clear()
        {
            foreach (var p in pool) { p.active = false; p.sr.enabled = false; }
        }

        // ---- presets ----
        public void Burst(Vector2 pos, int n, Color c, float speed, float life, float size, float gravity = 0f)
        {
            for (int i = 0; i < n; i++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized * Random.Range(0.3f, 1f) * speed;
                Spawn(Art.Dot, pos, dir, life * Random.Range(0.6f, 1.2f), size, 0f, c, new Color(c.r, c.g, c.b, 0f), gravity, 2f, 32);
            }
        }

        public void Dust(Vector2 pos, int n, float dirX)
        {
            Color c = new Color(0.85f, 0.85f, 0.8f, 0.6f);
            for (int i = 0; i < n; i++)
                Spawn(Art.Dot, pos + new Vector2(Random.Range(-0.3f, 0.3f), 0.05f),
                      new Vector2(dirX * Random.Range(1f, 3f) + Random.Range(-1f, 1f), Random.Range(0.3f, 1.6f)),
                      Random.Range(0.25f, 0.45f), Random.Range(1.2f, 2f), 0.2f, c, new Color(c.r, c.g, c.b, 0f), 0f, 4f, 31);
        }

        public void HitSpark(Vector2 pos, Color c)
        {
            Spawn(Art.Spark, pos, Vector2.zero, 0.12f, 1.4f, 2.4f, Color.white, new Color(c.r, c.g, c.b, 0f), 0f, 0f, 36, false, 200f);
            Burst(pos, 8, c, 9f, 0.3f, 1.2f, 6f);
        }

        public void Ring(Vector2 pos, Color c, float from, float to, float life)
        {
            Spawn(Art.Ring, pos, Vector2.zero, life, from, to, c, new Color(c.r, c.g, c.b, 0f), 0f, 0f, 34);
        }

        public void Ghost(Sprite s, Vector3 pos, Vector3 scale, Color c, float life)
        {
            P p = pool[cursor];
            cursor = (cursor + 1) % pool.Count;
            p.active = true; p.sr.enabled = true; p.sr.sprite = s; p.sr.sortingOrder = 18;
            p.pos = pos; p.vel = Vector2.zero; p.life = p.max = life; p.grav = 0; p.drag = 0; p.wobble = false; p.spin = 0;
            p.rot = 0; p.c0 = c; p.c1 = new Color(c.r, c.g, c.b, 0f);
            p.s0 = p.s1 = 1f;
            p.sr.transform.position = pos;
            p.sr.transform.localScale = scale;
            p.sr.transform.localRotation = Quaternion.identity;
            p.sr.color = c;
            p.s0 = p.s1 = scale.y;
            p.mirror = scale.x < 0 ? -1f : 1f;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Threadbound
{
    public abstract class Enemy : MonoBehaviour
    {
        public Body body;
        public int hp, maxHp;
        public bool alive = true;
        public int contactDamage = 1;
        public int dir = -1;
        protected float flashT, stunT;
        protected Transform vis;
        protected readonly List<SpriteRenderer> parts = new List<SpriteRenderer>();
        protected readonly List<SpritePair> pairs = new List<SpritePair>();
        protected Room room;

        public virtual Rect HurtBox { get { return body.Bounds; } }
        protected Player P { get { return Game.I.player; } }

        public static T Spawn<T>(Room room, Vector2 feet) where T : Enemy
        {
            var go = new GameObject(typeof(T).Name);
            go.transform.SetParent(room.transform, false);
            var e = go.AddComponent<T>();
            e.room = room;
            e.vis = new GameObject("vis").transform;
            e.vis.SetParent(go.transform, false);
            e.Setup();
            e.body.pos = new Vector2(feet.x, feet.y + e.body.hy + 0.01f);
            go.transform.position = e.body.pos;
            Game.I.enemies.Add(e);
            return e;
        }

        protected abstract void Setup();
        protected abstract void Tick(float dt);

        protected SpriteRenderer AddPart(string name, SpritePair p, int order, Vector2 local)
        {
            var sr = Art.NewSR(name, vis, p.normal, order);
            sr.transform.localPosition = local;
            parts.Add(sr); pairs.Add(p);
            return sr;
        }

        public virtual void Hit(int dmg, Vector2 from)
        {
            if (!alive) return;
            hp -= dmg;
            flashT = 0.09f;
            Sfx.Play("hit", 0.7f);
            OnHit(from);
            if (hp <= 0) Die();
        }

        protected virtual void OnHit(Vector2 dir)
        {
            stunT = 0.18f;
            body.vel = new Vector2(dir.x * 7f, dir.y != 0 ? dir.y * 5f : 3f);
        }

        protected virtual void Die()
        {
            alive = false;
            Game.I.enemies.Remove(this);
            Sfx.Play("die", 0.6f);
            Game.I.Shake(0.15f);
            Fx.I.Burst(body.pos, 24, new Color(0.95f, 0.9f, 0.8f), 10f, 0.7f, 1.8f, 6f);
            Fx.I.Ring(body.pos, new Color(1f, 1f, 1f, 0.8f), 0.5f, 2.5f, 0.3f);
            Destroy(gameObject);
        }

        protected virtual void Update()
        {
            if (Game.I == null || !alive) return;
            float dt = Time.deltaTime;
            bool playing = Game.I.State == GState.Playing;
            if (playing && dt > 0f)
            {
                flashT -= dt;
                stunT -= dt;
                Tick(dt);
                var p = P;
                if (p != null && !p.dead && contactDamage > 0 && Shrink(HurtBox, 0.12f).Overlaps(p.HurtBox)) p.Hurt(contactDamage, body.pos);
            }
            transform.position = new Vector3(body.pos.x, body.pos.y, 0f);
            bool white = flashT > 0f;
            for (int i = 0; i < parts.Count; i++) parts[i].sprite = white ? pairs[i].white : pairs[i].normal;
        }

        protected static Rect Shrink(Rect r, float m) { return new Rect(r.x + m, r.y + m, r.width - 2 * m, r.height - 2 * m); }

        protected bool GroundAhead()
        {
            int tx = Mathf.FloorToInt(body.pos.x + dir * (body.hx + 0.15f));
            int ty = Mathf.FloorToInt(body.pos.y - body.hy - 0.2f);
            return room.Solid(tx, ty) || room.OneWay(tx, ty);
        }

        protected bool WallAhead() { return body.TouchingWall(room, dir); }

        protected void ApplyGravity(float dt, float g = 55f)
        {
            body.vel.y = Mathf.Max(body.vel.y - g * dt, -20f);
        }

        protected float FaceScale { get { return dir > 0 ? 1f : -1f; } }
    }

    // ---------------- Mossgrub: patrols ledges ----------------
    public class Crawler : Enemy
    {
        SpriteRenderer sr;
        float t;

        protected override void Setup()
        {
            body = new Body(0.62f, 0.38f);
            hp = maxHp = 3;
            sr = AddPart("body", Art.Crawler, 10, new Vector2(0f, 0f));
            dir = Random.value < 0.5f ? -1 : 1;
        }

        protected override void Tick(float dt)
        {
            t += dt;
            if (stunT > 0f) body.vel.x = Mathf.MoveTowards(body.vel.x, 0f, 30f * dt);
            else
            {
                if (body.grounded && (!GroundAhead() || WallAhead())) dir = -dir;
                body.vel.x = dir * 1.8f;
            }
            ApplyGravity(dt);
            body.Move(room, dt);
            vis.localScale = new Vector3(FaceScale, 1f + Mathf.Sin(t * 10f) * 0.05f, 1f);
        }
    }

    // ---------------- Duskwing: hovers, then swoops at you ----------------
    public class Flyer : Enemy
    {
        Vector2 home;
        SpriteRenderer wingA, wingB;
        float t;

        protected override void Setup()
        {
            body = new Body(0.4f, 0.4f);
            body.useOneWay = false;
            hp = maxHp = 2;
            wingB = Art.NewSR("wingB", vis, Art.Wing, 9);
            wingB.transform.localPosition = new Vector3(-0.05f, 0.15f, 0f);
            AddPart("body", Art.FlyerBody, 10, Vector2.zero);
            wingA = Art.NewSR("wingA", vis, Art.Wing, 11);
            wingA.transform.localPosition = new Vector3(0.05f, 0.2f, 0f);
            t = Random.value * 5f;
        }

        protected override void Tick(float dt)
        {
            if (home == Vector2.zero) home = body.pos;
            t += dt;
            var p = P;
            Vector2 target = home + new Vector2(Mathf.Sin(t * 0.9f) * 1.5f, Mathf.Sin(t * 2.1f) * 0.6f);
            float max = 2.5f;
            if (p != null && !p.dead && (p.body.pos - body.pos).magnitude < 9.5f)
            {
                target = p.body.pos + new Vector2(0f, 0.6f);
                max = 5f;
            }
            if (stunT > 0f) body.vel = Vector2.MoveTowards(body.vel, Vector2.zero, 20f * dt);
            else
            {
                Vector2 want = (target - body.pos);
                want = want.magnitude > 0.1f ? want.normalized * max : Vector2.zero;
                body.vel = Vector2.MoveTowards(body.vel, want, 9f * dt);
            }
            body.Move(room, dt);
            if (Mathf.Abs(body.vel.x) > 0.2f) dir = body.vel.x > 0 ? 1 : -1;
            vis.localScale = new Vector3(FaceScale, 1f, 1f);
            float flap = Mathf.Sin(t * 34f);
            wingA.transform.localRotation = Quaternion.Euler(0, 0, 20f + flap * 35f);
            wingB.transform.localRotation = Quaternion.Euler(0, 0, 40f + flap * 30f);
        }

        protected override void OnHit(Vector2 d)
        {
            stunT = 0.25f;
            body.vel = d * 9f + new Vector2(0f, 1f);
        }
    }

    // ---------------- Thornguard: winds up and charges with a lance ----------------
    public class Lancer : Enemy
    {
        enum S { Patrol, Windup, Charge, Recover }
        S state = S.Patrol;
        float timer;
        SpriteRenderer lance;

        protected override void Setup()
        {
            body = new Body(0.5f, 0.75f);
            hp = maxHp = 5;
            AddPart("body", Art.Lancer, 10, new Vector2(0f, -0.75f));
            lance = AddPart("lance", Art.Lance, 11, new Vector2(0.2f, -0.15f));
        }

        protected override void Tick(float dt)
        {
            var p = P;
            timer -= dt;
            switch (state)
            {
                case S.Patrol:
                    if (body.grounded && (!GroundAhead() || WallAhead())) dir = -dir;
                    body.vel.x = dir * 1.4f;
                    if (p != null && !p.dead)
                    {
                        Vector2 d = p.body.pos - body.pos;
                        if (Mathf.Abs(d.y) < 2f && Mathf.Abs(d.x) < 9f && Mathf.Sign(d.x) == dir) { state = S.Windup; timer = 0.5f; Sfx.Play("tele", 0.5f); }
                    }
                    break;
                case S.Windup:
                    body.vel.x = 0f;
                    vis.localPosition = new Vector3(Random.Range(-0.04f, 0.04f), 0f, 0f);
                    if (timer <= 0f) { state = S.Charge; timer = 0.9f; vis.localPosition = Vector3.zero; Sfx.Play("dash", 0.6f); }
                    break;
                case S.Charge:
                    body.vel.x = dir * 13f;
                    if (Random.value < 0.4f) Fx.I.Dust(new Vector2(body.pos.x, body.pos.y - body.hy), 1, -dir);
                    if (timer <= 0f || WallAhead() || !GroundAhead()) { state = S.Recover; timer = 0.7f; body.vel.x = 0f; }
                    break;
                case S.Recover:
                    body.vel.x = Mathf.MoveTowards(body.vel.x, 0f, 40f * dt);
                    if (timer <= 0f) state = S.Patrol;
                    break;
            }
            if (stunT > 0f && state != S.Charge) body.vel.x = Mathf.MoveTowards(body.vel.x, 0f, 30f * dt);
            ApplyGravity(dt);
            body.Move(room, dt);
            vis.localScale = new Vector3(FaceScale, 1f, 1f);
            lance.transform.localPosition = new Vector3(state == S.Windup ? -0.1f : (state == S.Charge ? 0.45f : 0.2f), -0.15f, 0f);
        }

        protected override void OnHit(Vector2 d)
        {
            if (state == S.Charge) return;      // armoured while charging
            stunT = 0.15f;
            body.vel.x = d.x * 5f;
        }
    }
}

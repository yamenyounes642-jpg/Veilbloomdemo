using UnityEngine;

namespace Threadbound
{
    // The Loom Warden: dash slashes, leaping slams with shockwaves, needle rain,
    // and (below half health) aimed needle volleys with shorter tells.
    public class Boss : Enemy
    {
        enum S { Dormant, Intro, Idle, DashWind, Dash, LeapWind, Leap, Slam, RainWind, Rain, ThrowWind, Recover, Dying }
        S state = S.Dormant;
        float timer, dashStartX, t;
        int last = -1, rainWaves;
        bool airborne;
        SpriteRenderer bodySR, headSR, armL, armR, aura;
        public string title = "THE LOOM WARDEN";

        public bool Phase2 { get { return hp <= maxHp / 2; } }
        public bool Active { get { return state != S.Dormant && state != S.Dying; } }

        protected override void Setup()
        {
            body = new Body(1.1f, 1.55f);
            hp = maxHp = 40;
            contactDamage = 1;
            aura = Art.NewSR("aura", vis, Art.Glow, 8);
            aura.transform.localPosition = new Vector3(0, 0.3f, 0);
            aura.transform.localScale = Vector3.one * 5f;
            aura.color = new Color(0.8f, 0.5f, 1f, 0.12f);
            armR = AddPart("armBack", Art.BossArm, 9, new Vector2(0.95f, 0.6f));
            bodySR = AddPart("body", Art.BossBody, 10, new Vector2(0f, -1.55f));
            headSR = AddPart("head", Art.BossHead, 11, new Vector2(0.1f, 1.2f));
            armL = AddPart("armFront", Art.BossArm, 12, new Vector2(-0.95f, 0.6f));
            dir = -1;
        }

        public void Activate()
        {
            if (state != S.Dormant) return;
            state = S.Intro;
            timer = 1.6f;
            Sfx.Play("roar", 1f, 0f);
            Game.I.Shake(0.7f);
        }

        void Face()
        {
            var p = P;
            if (p != null) dir = p.body.pos.x > body.pos.x ? 1 : -1;
        }

        protected override void Tick(float dt)
        {
            t += dt;
            timer -= dt;
            var p = P;
            float speedK = Phase2 ? 1.3f : 1f;
            switch (state)
            {
                case S.Dormant:
                    contactDamage = 0;
                    break;
                case S.Intro:
                    contactDamage = 1;
                    if (Random.value < 0.5f) Fx.I.Burst(body.pos + Random.insideUnitCircle * 2f, 1, new Color(0.9f, 0.7f, 1f), 3f, 0.6f, 1.5f, -2f);
                    if (timer <= 0f) { state = S.Idle; timer = 0.5f; }
                    break;
                case S.Idle:
                    Face();
                    body.vel.x = Mathf.MoveTowards(body.vel.x, 0f, 30f * dt);
                    if (timer <= 0f) ChooseAttack();
                    break;
                case S.DashWind:
                    body.vel.x = 0f;
                    if (Random.value < 0.5f) Fx.I.Spawn(Art.Spark, body.pos + new Vector2(-dir * 1.2f, 2.2f), Vector2.zero, 0.15f, 0.8f, 1.6f, Color.white, new Color(1, 1, 1, 0), 0, 0, 36, false, 300f);
                    if (timer <= 0f) { state = S.Dash; dashStartX = body.pos.x; timer = 1.4f; Sfx.Play("dash", 0.9f, 0f); }
                    break;
                case S.Dash:
                    body.vel.x = dir * 21f * (Phase2 ? 1.15f : 1f);
                    if (Random.value < 0.6f) Fx.I.Ghost(Art.BossBody.normal, bodySR.transform.position, new Vector3(-dir, 1, 1), new Color(0.8f, 0.5f, 1f, 0.35f), 0.25f);
                    bool passed = p != null && (p.body.pos.x - body.pos.x) * dir < -5f;
                    if (WallAhead() || passed || timer <= 0f || Mathf.Abs(body.pos.x - dashStartX) > 30f)
                    {
                        state = S.Recover; timer = 0.55f / speedK; body.vel.x = 0f; Game.I.Shake(0.2f);
                    }
                    break;
                case S.LeapWind:
                    body.vel.x = 0f;
                    if (timer <= 0f && p != null)
                    {
                        float air = 0.85f;
                        body.vel = new Vector2(Mathf.Clamp((p.body.pos.x - body.pos.x) / air, -18f, 18f), 26f);
                        state = S.Leap; airborne = false; timer = 3f;
                        Sfx.Play("jump", 1f, 0f);
                    }
                    break;
                case S.Leap:
                    if (!body.grounded) airborne = true;
                    if (airborne && body.grounded) { Slam(); }
                    else if (timer <= 0f) { state = S.Recover; timer = 0.4f; }
                    break;
                case S.RainWind:
                    body.vel.x = 0f;
                    if (timer <= 0f) { NeedleRain(); rainWaves--; if (rainWaves > 0) { timer = 0.9f; } else { state = S.Recover; timer = 1.1f / speedK; } }
                    break;
                case S.ThrowWind:
                    body.vel.x = 0f;
                    Face();
                    if (timer <= 0f && p != null)
                    {
                        Vector2 from = body.pos + new Vector2(dir * 0.8f, 1.6f);
                        Vector2 aim = (p.body.pos - from).normalized;
                        for (int i = -1; i <= 1; i++)
                        {
                            Vector2 v = Quaternion.Euler(0, 0, i * 13f) * aim;
                            var pr = Projectile.Spawn(Art.ThrownNeedle, from, v * 17f, new Vector2(0.3f, 0.3f), false, 1, 3f, false, true);
                            pr.Tint(new Color(0.9f, 0.7f, 1f));
                        }
                        Sfx.Play("throw", 0.9f);
                        state = S.Recover; timer = 0.8f;
                    }
                    break;
                case S.Slam:
                case S.Recover:
                    body.vel.x = Mathf.MoveTowards(body.vel.x, 0f, 40f * dt);
                    if (timer <= 0f) { state = S.Idle; timer = (Phase2 ? 0.3f : 0.55f) + Random.value * 0.3f; }
                    break;
                case S.Dying:
                    body.vel.x = 0f;
                    contactDamage = 0;
                    vis.localPosition = new Vector3(Random.Range(-0.08f, 0.08f), Random.Range(-0.05f, 0.05f), 0f);
                    if (Random.value < 0.4f) Fx.I.Burst(body.pos + Random.insideUnitCircle * 1.6f, 3, new Color(0.9f, 0.7f, 1f), 6f, 0.6f, 1.6f, 0f);
                    if (timer <= 0f)
                    {
                        Fx.I.Burst(body.pos, 70, new Color(1f, 0.9f, 1f), 16f, 1.4f, 2.4f, 2f);
                        Fx.I.Ring(body.pos, Color.white, 1f, 9f, 0.6f);
                        Game.I.Shake(0.8f);
                        Sfx.Play("slam", 1f, 0f);
                        Game.I.enemies.Remove(this);
                        Destroy(gameObject);
                        return;
                    }
                    break;
            }
            ApplyGravity(dt, 60f);
            body.Move(room, dt);
            Animate();
        }

        void ChooseAttack()
        {
            var p = P;
            float dist = p != null ? Mathf.Abs(p.body.pos.x - body.pos.x) : 10f;
            int pick;
            int options = Phase2 ? 4 : 3;
            do
            {
                pick = Random.Range(0, options);
                if (dist < 4f && Random.value < 0.5f) pick = 1;      // too close: leap away/over
            } while (pick == last && Random.value < 0.75f);
            last = pick;
            float tell = Phase2 ? 0.38f : 0.55f;
            switch (pick)
            {
                case 0: state = S.DashWind; timer = tell; Sfx.Play("tele", 0.6f, 0f); break;
                case 1: state = S.LeapWind; timer = tell * 0.7f; break;
                case 2: state = S.RainWind; timer = 0.55f; rainWaves = Phase2 ? 2 : 1; break;
                default: state = S.ThrowWind; timer = tell; Sfx.Play("tele", 0.6f, 0f); break;
            }
        }

        void Slam()
        {
            state = S.Slam;
            timer = 0.6f;
            body.vel = Vector2.zero;
            Game.I.Shake(0.6f);
            Sfx.Play("slam", 1f, 0f);
            Vector2 feet = new Vector2(body.pos.x, body.pos.y - body.hy);
            Fx.I.Dust(feet, 14, 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                var pr = Projectile.Spawn(Art.Shockwave, feet + new Vector2(s * 1.3f, 0f), new Vector2(s * 12f, 0f), new Vector2(0.5f, 0.45f), false, 1, 2.6f, false, true);
                pr.offsetY = 0.45f;
                pr.transform.localScale = new Vector3(s * 1.2f, 1.2f, 1f);
                pr.noRotate = true;
            }
        }

        void NeedleRain()
        {
            float y = room.H - 5.6f;
            int count = Phase2 ? 10 : 8;
            float span = room.W - 12f;
            float safe = Random.Range(8f, room.W - 8f);
            for (int i = 0; i < count; i++)
            {
                float x = 6.5f + span * (i + Random.Range(0.15f, 0.85f)) / count;
                if (Mathf.Abs(x - safe) < 1.3f) continue;
                var pr = Projectile.Spawn(Art.BossNeedle, new Vector2(x, y), new Vector2(0f, -24f), new Vector2(0.18f, 0.5f), false, 1, 2.5f, false, true, 0.75f);
                pr.noRotate = true;
            }
            Sfx.Play("tele", 0.7f, 0f);
        }

        void Animate()
        {
            vis.localScale = new Vector3(-dir, 1f, 1f);      // art faces left by default
            float breathe = Mathf.Sin(t * 3f) * 0.04f;
            float armA = 25f, armB = -20f, crouch = 0f;
            switch (state)
            {
                case S.Intro: armA = 160f + Mathf.Sin(t * 20f) * 10f; armB = -160f; break;
                case S.DashWind: armA = -110f; armB = -80f; crouch = 0.15f; break;
                case S.Dash: armA = 90f; armB = 70f; crouch = 0.1f; break;
                case S.LeapWind: crouch = 0.25f; armA = 40f; armB = -40f; break;
                case S.Leap: armA = 170f; armB = -170f; break;
                case S.Slam: armA = 120f; armB = -120f; crouch = 0.2f; break;
                case S.RainWind: armA = 175f + Mathf.Sin(t * 25f) * 5f; armB = -175f; break;
                case S.ThrowWind: armA = 100f; armB = -30f; break;
            }
            bodySR.transform.localScale = new Vector3(1f + crouch * 0.4f, 1f - crouch + breathe, 1f);
            headSR.transform.localPosition = new Vector3(0.1f, 1.2f - crouch * 2.5f + breathe * 2f, 0f);
            armL.transform.localPosition = new Vector3(-0.95f, 0.6f - crouch * 2f, 0f);
            armR.transform.localPosition = new Vector3(0.95f, 0.6f - crouch * 2f, 0f);
            armL.transform.localRotation = Quaternion.Lerp(armL.transform.localRotation, Quaternion.Euler(0, 0, armA), 0.25f);
            armR.transform.localRotation = Quaternion.Lerp(armR.transform.localRotation, Quaternion.Euler(0, 0, armB), 0.25f);
            aura.color = new Color(Phase2 ? 1f : 0.8f, 0.5f, 1f, (Phase2 ? 0.2f : 0.12f) + Mathf.Sin(t * 4f) * 0.03f);
        }

        public override void Hit(int dmg, Vector2 from)
        {
            if (!Active) return;
            bool wasP2 = Phase2;
            base.Hit(dmg, from);
            if (!wasP2 && Phase2 && alive)
            {
                Sfx.Play("roar", 0.8f, 0f);
                Game.I.Shake(0.5f);
                Fx.I.Ring(body.pos, new Color(1f, 0.6f, 0.9f), 1f, 6f, 0.5f);
            }
        }

        protected override void OnHit(Vector2 d) { }   // too heavy to knock back

        protected override void Die()
        {
            alive = true;          // stay in the scene for the death animation
            hp = 0;
            state = S.Dying;
            timer = 2.2f;
            Sfx.Play("roar", 1f, 0f);
            Game.I.OnBossDefeated(this);
        }
    }
}

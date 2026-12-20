using System.Collections.Generic;
using UnityEngine;

namespace Threadbound
{
    // The hooded weaver. Silksong-style kit: run, variable jump, dash, wall cling + wall jump,
    // needle strikes in 3 directions, down-strike pogo, Bind (heal with silk) and a thrown needle.
    public class Player : MonoBehaviour
    {
        public Body body = new Body(0.34f, 0.7f);
        public int facing = 1;
        public int masks = 5, maxMasks = 5;
        public int silk;
        public const int SilkMax = 9;
        public bool hasClaw;
        public bool dead, sitting, respawning;
        public float invuln;
        public float lastHurtTime = -10f;

        // ---- tuning (units are tiles / second) ----
        const float Gravity = 62f, MaxFall = 20f, RunSpeed = 8.6f, GroundAccel = 115f, AirAccel = 78f;
        const float JumpV = 24.5f, WallSlide = 3.8f, WallJumpX = 10.5f, WallJumpY = 22.5f;
        const float DashSpeed = 23f, DashTime = 0.15f, DashCooldown = 0.32f;
        const float CoyoteTime = 0.1f, BufferTime = 0.13f, PogoV = 19.5f;
        const float AttackTime = 0.22f, AttackActive = 0.11f, AttackCooldown = 0.28f;
        const float BindTime = 0.55f;

        float coyote, jumpBuf, dashT, dashCd, wallLock, attackT, attackCd, hurtLock, bindT, throwCd;
        float dropT, ghostT, flashT, footT, slideFxT, slashT, runPhase;
        bool airDash = true, jumping, wallSliding, pogoUsed;
        int attackDir, wallDir, slashFlip = 1;
        readonly HashSet<Enemy> hitThisSwing = new HashSet<Enemy>();
        readonly List<Enemy> tmp = new List<Enemy>();
        Vector2 lastSafe;
        Vector2 scale = Vector2.one;

        Transform root, bodyT;
        SpriteRenderer bodySR, legL, legR, capeSR, needleSR, slashSR, glowSR;

        public Vector2 Feet { get { return new Vector2(body.pos.x, body.pos.y - body.hy); } }
        public bool Binding { get { return bindT > 0f; } }
        public Rect HurtBox { get { var b = body.Bounds; return new Rect(b.x + 0.06f, b.y + 0.05f, b.width - 0.12f, b.height - 0.15f); } }

        public static Player Create()
        {
            var go = new GameObject("Player");
            var p = go.AddComponent<Player>();
            p.BuildVisuals();
            return p;
        }

        void BuildVisuals()
        {
            root = new GameObject("Visual").transform;
            root.SetParent(transform, false);
            glowSR = Art.NewSR("Glow", root, Art.Glow, 15);
            glowSR.transform.localPosition = new Vector3(0, 0.8f, 0);
            glowSR.transform.localScale = Vector3.one * 2.2f;
            glowSR.color = new Color(1f, 0.9f, 0.7f, 0.06f);
            capeSR = Art.NewSR("Cape", root, Art.PlayerCape.normal, 19);
            legL = Art.NewSR("LegL", root, Art.PlayerLeg.normal, 19);
            legR = Art.NewSR("LegR", root, Art.PlayerLeg.normal, 21);
            bodySR = Art.NewSR("Body", root, Art.PlayerBody.normal, 20);
            bodyT = bodySR.transform;
            needleSR = Art.NewSR("Needle", root, Art.Needle, 22);
            needleSR.enabled = false;
            slashSR = Art.NewSR("Slash", transform, Art.Slash, 24);
            slashSR.enabled = false;
        }

        public void PlaceAt(Vector2 feet, int face)
        {
            body.pos = new Vector2(feet.x, feet.y + body.hy + 0.01f);
            body.vel = Vector2.zero;
            facing = face;
            lastSafe = body.pos;
            dashT = attackT = bindT = 0f;
            transform.position = body.pos;
        }

        public void Respawn(Vector2 benchFeet)
        {
            dead = false; respawning = false;
            masks = maxMasks; silk = 0; invuln = 0f; hurtLock = 0f;
            PlaceAt(benchFeet, 1);
            sitting = true;
        }

        public void SitAt(Vector2 benchFeet)
        {
            PlaceAt(benchFeet, facing);
            sitting = true;
            masks = maxMasks;
        }

        void Update()
        {
            var g = Game.I;
            float dt = Time.deltaTime;
            if (g == null || g.room == null) return;
            if (g.State != GState.Playing || dead || respawning || dt <= 0f || Time.frameCount == g.resumeFrame) { Animate(dt); return; }
            Room room = g.room;

            float ix = GameInput.X, iy = GameInput.Y;
            bool jumpDown = GameInput.Down(Btn.Jump), jumpHeld = GameInput.Held(Btn.Jump);

            if (sitting)
            {
                if (Mathf.Abs(ix) > 0.1f || jumpDown || GameInput.Down(Btn.Attack) || GameInput.Down(Btn.Dash)) { sitting = false; jumpDown = false; }
                else { body.vel = Vector2.zero; Animate(dt); return; }
            }

            invuln -= dt; dashCd -= dt; attackCd -= dt; throwCd -= dt; wallLock -= dt; hurtLock -= dt; flashT -= dt; dropT -= dt;
            if (jumpDown) jumpBuf = BufferTime; else jumpBuf -= dt;
            if (body.grounded) { coyote = CoyoteTime; airDash = true; } else coyote -= dt;
            body.dropThrough = dropT > 0f;

            // ---------- Bind (heal) ----------
            if (bindT > 0f)
            {
                bindT -= dt;
                body.vel.x = Mathf.MoveTowards(body.vel.x, 0f, 60f * dt);
                body.vel.y = Mathf.Max(body.vel.y - Gravity * 0.35f * dt, -3f);
                if (Random.value < 0.6f)
                {
                    Vector2 off = Random.insideUnitCircle.normalized * Random.Range(1.2f, 2f);
                    Fx.I.Spawn(Art.Dot, body.pos + off, -off * 3.2f, 0.3f, 1.4f, 0.4f, new Color(1f, 0.95f, 0.8f, 0.9f), new Color(1f, 0.85f, 0.5f, 0f), 0f, 0f, 33);
                }
                if (bindT <= 0f) FinishBind();
                Integrate(room, dt);
                Animate(dt);
                return;
            }

            if (GameInput.Down(Btn.Bind) && hurtLock <= 0f && dashT <= 0f) TryBind();
            if (GameInput.Down(Btn.Throw) && hurtLock <= 0f && dashT <= 0f) TryThrow();

            // ---------- Dash ----------
            if (GameInput.Down(Btn.Dash) && dashCd <= 0f && dashT <= 0f && (body.grounded || airDash) && hurtLock <= 0f)
            {
                if (Mathf.Abs(ix) > 0.1f) facing = ix > 0 ? 1 : -1;
                else if (wallSliding) facing = -wallDir;
                dashT = DashTime; dashCd = DashCooldown;
                if (!body.grounded) airDash = false;
                wallSliding = false;
                attackT = 0f;
                scale = new Vector2(1.35f, 0.75f);
                Sfx.Play("dash", 0.7f);
                Fx.I.Dust(Feet, 5, -facing);
            }

            if (dashT > 0f)
            {
                dashT -= dt;
                body.vel = new Vector2(facing * DashSpeed, 0f);
                ghostT -= dt;
                if (ghostT <= 0f)
                {
                    ghostT = 0.03f;
                    Fx.I.Ghost(Art.PlayerBody.normal, bodyT.position, new Vector3(facing * scale.x, scale.y, 1f), new Color(0.4f, 0.95f, 0.9f, 0.5f), 0.22f);
                }
                if (dashT <= 0f) body.vel.x = facing * RunSpeed;
                if (jumpBuf > 0f && coyote > 0f) { dashT = 0f; DoJump(room, iy); }
            }
            else
            {
                // ---------- Run ----------
                float target = ix * RunSpeed;
                float accel = body.grounded ? GroundAccel : AirAccel;
                if (wallLock > 0f) accel *= 0.25f;
                if (hurtLock > 0f) accel = 10f;
                body.vel.x = Mathf.MoveTowards(body.vel.x, target, accel * dt);
                if (Mathf.Abs(ix) > 0.1f && hurtLock <= 0f && attackT <= 0f && wallLock <= 0f) facing = ix > 0 ? 1 : -1;

                // ---------- Wall cling ----------
                wallDir = body.TouchingWall(room, 1) ? 1 : (body.TouchingWall(room, -1) ? -1 : 0);
                bool was = wallSliding;
                wallSliding = hasClaw && !body.grounded && wallDir != 0 && body.vel.y <= 0f &&
                              Mathf.Abs(ix) > 0.1f && (int)Mathf.Sign(ix) == wallDir && hurtLock <= 0f;
                if (wallSliding)
                {
                    airDash = true;
                    if (!was) { Sfx.Play("wall", 0.5f); scale = new Vector2(0.85f, 1.1f); }
                    slideFxT -= dt;
                    if (slideFxT <= 0f)
                    {
                        slideFxT = 0.07f;
                        Fx.I.Dust(new Vector2(body.pos.x + wallDir * body.hx, body.pos.y + 0.4f), 1, -wallDir * 0.4f);
                    }
                }

                // ---------- Gravity ----------
                float grav = Gravity;
                if (body.vel.y > 0f && jumpHeld && body.vel.y < 4f) grav *= 0.5f;     // floaty apex
                body.vel.y -= grav * dt;
                if (body.vel.y < -MaxFall) body.vel.y = -MaxFall;
                if (wallSliding && body.vel.y < -WallSlide) body.vel.y = -WallSlide;

                // ---------- Jump ----------
                if (jumpBuf > 0f && hurtLock <= 0f)
                {
                    if (coyote > 0f) DoJump(room, iy);
                    else if (hasClaw && wallDir != 0) DoWallJump(wallDir);
                }
                if (jumping && !jumpHeld && body.vel.y > 0f) { body.vel.y *= 0.45f; jumping = false; }
                if (body.vel.y <= 0f) jumping = false;
            }

            // ---------- Needle strikes ----------
            if (GameInput.Down(Btn.Attack) && attackCd <= 0f && hurtLock <= 0f && dashT <= 0f) StartAttack(iy);
            if (attackT > 0f)
            {
                attackT -= dt;
                if (attackT > AttackTime - AttackActive) AttackHits(room);
            }

            // ---------- Bench ----------
            if (NearBench(out Vector2 bench) && GameInput.Down(Btn.Up) && body.grounded) g.Rest(bench);

            Integrate(room, dt);
            Animate(dt);
        }

        public bool NearBench(out Vector2 bench)
        {
            bench = Vector2.zero;
            var room = Game.I.room;
            if (room == null || sitting || !body.grounded) return false;
            foreach (var b in room.benches)
                if (Mathf.Abs(b.x - body.pos.x) < 1.4f && Mathf.Abs(b.y - Feet.y) < 0.6f) { bench = b; return true; }
            return false;
        }

        void Integrate(Room room, float dt)
        {
            bool wasG = body.grounded;
            float vyBefore = body.vel.y;
            body.Move(room, dt);
            if (body.grounded && !wasG && vyBefore < -6f)
            {
                scale = new Vector2(1.3f, 0.75f);
                Fx.I.Dust(Feet, 6, 0f);
                Sfx.Play("land", 0.5f);
            }
            if (body.grounded && hurtLock <= 0f && room.SafeGround(body.pos, body.hy)) lastSafe = body.pos;

            if (room.HazardOverlap(HurtBox)) { HazardHit(); return; }
            if (body.pos.x < -0.3f || body.pos.x > room.W + 0.3f) Game.I.TryDoor(this);
            if (body.pos.y < -3f) HazardHit();
        }

        void DoJump(Room room, float iy)
        {
            jumpBuf = 0f;
            if (iy < -0.5f && body.grounded && body.OnOneWayOnly(room))
            {
                dropT = 0.25f;
                body.dropThrough = true;
                body.pos.y -= 0.05f;
                return;
            }
            body.vel.y = JumpV;
            jumping = true;
            coyote = 0f;
            scale = new Vector2(0.75f, 1.3f);
            Sfx.Play("jump", 0.6f);
            Fx.I.Dust(Feet, 4, 0f);
        }

        void DoWallJump(int dir)
        {
            jumpBuf = 0f;
            body.vel = new Vector2(-dir * WallJumpX, WallJumpY);
            facing = -dir;
            wallLock = 0.15f;
            jumping = true;
            wallSliding = false;
            airDash = true;
            scale = new Vector2(0.8f, 1.25f);
            Sfx.Play("jump", 0.6f);
            Fx.I.Dust(new Vector2(body.pos.x + dir * body.hx, body.pos.y), 4, -dir);
        }

        void StartAttack(float iy)
        {
            attackDir = iy > 0.5f ? 1 : (iy < -0.5f && !body.grounded ? -1 : 0);
            attackT = AttackTime;
            attackCd = AttackCooldown;
            slashT = 0.13f;
            slashFlip = -slashFlip;
            hitThisSwing.Clear();
            pogoUsed = false;
            Sfx.Play("slash", 0.55f, 0.12f);
        }

        Rect AttackBox()
        {
            Vector2 c, s;
            if (attackDir == 1) { c = body.pos + new Vector2(0f, 1.35f); s = new Vector2(1.6f, 1.8f); }
            else if (attackDir == -1) { c = body.pos + new Vector2(0f, -1.3f); s = new Vector2(1.6f, 1.8f); }
            else { c = body.pos + new Vector2(facing * 1.15f, 0.1f); s = new Vector2(2f, 1.3f); }
            return new Rect(c - s * 0.5f, s);
        }

        void AttackHits(Room room)
        {
            Rect box = AttackBox();
            tmp.Clear();
            tmp.AddRange(Game.I.enemies);
            foreach (var e in tmp)
            {
                if (e == null || !e.alive || hitThisSwing.Contains(e)) continue;
                if (!box.Overlaps(e.HurtBox)) continue;
                hitThisSwing.Add(e);
                Vector2 dir = attackDir == 0 ? new Vector2(facing, 0f) : new Vector2(0f, attackDir);
                e.Hit(1, dir);
                GainSilk(1);
                Game.I.HitStop(0.05f);
                Game.I.Shake(0.12f);
                Fx.I.HitSpark(Vector2.Lerp(body.pos, e.body.pos, 0.6f), new Color(1f, 0.95f, 0.85f));
                if (attackDir == -1) Pogo();
                else if (attackDir == 0) body.vel.x = -facing * 6f;
            }
            if (attackDir == -1 && !pogoUsed && room.HazardOverlap(box))
            {
                Fx.I.HitSpark(new Vector2(box.center.x, box.yMin + 0.4f), Color.white);
                Pogo();
            }
        }

        void Pogo()
        {
            if (pogoUsed) return;
            pogoUsed = true;
            body.vel.y = PogoV;
            airDash = true;
            jumping = false;
            dashT = 0f;
            scale = new Vector2(0.8f, 1.25f);
            Sfx.Play("pogo", 0.6f);
        }

        public void GainSilk(int n) { silk = Mathf.Min(SilkMax, silk + n); }

        void TryBind()
        {
            if (silk < SilkMax || masks >= maxMasks) return;
            silk = 0;
            bindT = BindTime;
            attackT = 0f;
            Fx.I.Ring(body.pos, new Color(1f, 0.9f, 0.7f, 0.9f), 3f, 0.6f, BindTime);
            Sfx.Play("tele", 0.6f, 0f);
        }

        void FinishBind()
        {
            masks = Mathf.Min(maxMasks, masks + 3);
            flashT = 0.12f;
            scale = new Vector2(1.2f, 0.85f);
            Fx.I.Ring(body.pos, new Color(1f, 0.85f, 0.5f, 1f), 0.6f, 4f, 0.35f);
            Fx.I.Burst(body.pos, 22, new Color(1f, 0.9f, 0.6f), 8f, 0.6f, 1.6f, -2f);
            Sfx.Play("heal", 0.9f, 0f);
        }

        void TryThrow()
        {
            if (throwCd > 0f || silk < 3) return;
            silk -= 3;
            throwCd = 0.45f;
            Projectile.Spawn(Art.ThrownNeedle, body.pos + new Vector2(facing * 0.6f, 0.15f), new Vector2(facing * 30f, 0f),
                             new Vector2(0.7f, 0.2f), true, 3, 0.5f, true, true);
            body.vel.x -= facing * 3f;
            scale = new Vector2(1.15f, 0.9f);
            Sfx.Play("throw", 0.7f);
        }

        public void Hurt(int dmg, Vector2 from)
        {
            if (invuln > 0f || dead || respawning || Game.I.State != GState.Playing) return;
            masks -= dmg;
            lastHurtTime = Time.unscaledTime;
            bindT = 0f; dashT = 0f; attackT = 0f; sitting = false;
            invuln = 1.25f;
            hurtLock = 0.25f;
            float dir = Mathf.Sign(body.pos.x - from.x);
            if (dir == 0f) dir = -facing;
            body.vel = new Vector2(dir * 10f, 12f);
            flashT = 0.1f;
            Game.I.HitStop(0.14f);
            Game.I.Shake(0.4f);
            Sfx.Play("hurt", 0.8f);
            Fx.I.Burst(body.pos, 14, new Color(0.1f, 0.05f, 0.15f), 10f, 0.5f, 2f, 10f);
            Fx.I.HitSpark(body.pos, Color.white);
            if (masks <= 0) Die();
        }

        void HazardHit()
        {
            if (dead || respawning) return;
            masks -= 1;
            lastHurtTime = Time.unscaledTime;
            Sfx.Play("hurt", 0.8f);
            Game.I.Shake(0.35f);
            Fx.I.Burst(body.pos, 14, new Color(0.1f, 0.05f, 0.15f), 10f, 0.5f, 2f, 10f);
            if (masks <= 0) { Die(); return; }
            respawning = true;
            bindT = dashT = attackT = 0f;
            Game.I.HazardRespawn(this);
        }

        public void FinishHazardRespawn()
        {
            body.pos = lastSafe;
            body.vel = Vector2.zero;
            invuln = 1.2f;
            respawning = false;
            transform.position = body.pos;
        }

        void Die()
        {
            if (dead) return;
            dead = true;
            masks = 0;
            body.vel = Vector2.zero;
            Sfx.Play("die", 1f, 0f);
            Fx.I.Burst(body.pos, 40, new Color(0.95f, 0.9f, 0.8f), 12f, 1f, 2f, 4f);
            Game.I.OnPlayerDied();
        }

        // ---------------- Animation ----------------
        void Animate(float dt)
        {
            transform.position = new Vector3(body.pos.x, body.pos.y, 0f);
            scale = Vector2.Lerp(scale, Vector2.one, 1f - Mathf.Exp(-14f * Mathf.Max(dt, 0.001f)));
            root.localScale = new Vector3(facing * scale.x, scale.y, 1f);
            root.localPosition = new Vector3(0f, -body.hy, 0f);
            root.gameObject.SetActive(!dead);
            if (dead) { slashSR.enabled = false; return; }

            bool running = body.grounded && Mathf.Abs(body.vel.x) > 0.5f && dashT <= 0f && !sitting;
            float bob = 0f, sit = sitting ? -0.2f : 0f;
            if (running)
            {
                runPhase += dt * Mathf.Abs(body.vel.x) * 1.9f;
                bob = Mathf.Abs(Mathf.Sin(runPhase)) * 0.06f;
                footT -= dt;
                if (footT <= 0f) { footT = 0.28f; Fx.I.Dust(Feet, 1, -facing * 0.5f); }
            }
            else
            {
                runPhase = 0f;
                if (body.grounded) bob = Mathf.Sin(Time.time * 2.4f) * 0.015f;
            }

            float lean = 0f;
            if (running) lean = -7f * Mathf.Abs(body.vel.x) / RunSpeed;
            if (dashT > 0f) lean = -14f;
            bodyT.localPosition = new Vector3(0f, 0.22f + bob + sit, 0f);
            bodyT.localRotation = Quaternion.Euler(0f, 0f, lean);

            // legs
            Vector3 l, r;
            float legRot = 0f;
            if (sitting) { l = new Vector3(-0.05f, 0.18f, 0f); r = new Vector3(0.12f, 0.18f, 0f); legRot = 80f; }
            else if (running)
            {
                l = new Vector3(-0.12f + Mathf.Sin(runPhase) * 0.16f, 0.27f + Mathf.Max(0f, Mathf.Cos(runPhase)) * 0.09f, 0f);
                r = new Vector3(0.12f + Mathf.Sin(runPhase + Mathf.PI) * 0.16f, 0.27f + Mathf.Max(0f, Mathf.Cos(runPhase + Mathf.PI)) * 0.09f, 0f);
            }
            else if (!body.grounded) { l = new Vector3(-0.15f, 0.36f, 0f); r = new Vector3(0.13f, 0.31f, 0f); legRot = body.vel.y > 0 ? 10f : -8f; }
            else { l = new Vector3(-0.12f, 0.27f, 0f); r = new Vector3(0.12f, 0.27f, 0f); }
            legL.transform.localPosition = l; legR.transform.localPosition = r;
            legL.transform.localRotation = legR.transform.localRotation = Quaternion.Euler(0f, 0f, legRot);

            // cape
            float sf = Mathf.Clamp01(Mathf.Abs(body.vel.x) / RunSpeed);
            float cape = sf * 38f + (body.vel.y < -2f ? 28f : 0f) + (body.vel.y > 2f ? -12f : 0f) + Mathf.Sin(Time.time * 7f) * (3f + sf * 5f);
            if (dashT > 0f) cape = 70f;
            if (wallSliding) cape = 50f;
            if (sitting) cape = -5f;
            capeSR.transform.localPosition = new Vector3(-0.1f, 0.22f + 0.78f + bob + sit, 0f);
            capeSR.transform.localRotation = Quaternion.Lerp(capeSR.transform.localRotation, Quaternion.Euler(0f, 0f, -cape), 1f - Mathf.Exp(-18f * Mathf.Max(dt, 0.001f)));

            // needle + slash arc
            needleSR.enabled = attackT > AttackTime - 0.16f || throwCd > 0.32f;
            if (needleSR.enabled)
            {
                float ang = attackDir == 1 ? 90f : (attackDir == -1 ? -90f : 0f);
                needleSR.transform.localPosition = new Vector3(0.28f, 0.6f + bob, 0f);
                needleSR.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
            }
            if (slashT > 0f)
            {
                slashT -= dt;
                slashSR.enabled = true;
                float a = Mathf.Clamp01(slashT / 0.13f);
                slashSR.color = new Color(1f, 1f, 1f, a);
                Transform st = slashSR.transform;
                if (attackDir == 1) { st.localPosition = new Vector3(0f, 0.55f, 0f); st.localRotation = Quaternion.Euler(0, 0, 90f); st.localScale = new Vector3(0.75f, 0.75f * facing, 1f); }
                else if (attackDir == -1) { st.localPosition = new Vector3(0f, -0.5f, 0f); st.localRotation = Quaternion.Euler(0, 0, -90f); st.localScale = new Vector3(0.75f, -0.75f * facing, 1f); }
                else { st.localPosition = new Vector3(facing * 0.45f, 0.1f, 0f); st.localRotation = Quaternion.identity; st.localScale = new Vector3(0.75f * facing, 0.75f * slashFlip, 1f); }
            }
            else slashSR.enabled = false;

            // flash / blink / bind glow
            bool white = flashT > 0f;
            bodySR.sprite = white ? Art.PlayerBody.white : Art.PlayerBody.normal;
            capeSR.sprite = white ? Art.PlayerCape.white : Art.PlayerCape.normal;
            legL.sprite = legR.sprite = white ? Art.PlayerLeg.white : Art.PlayerLeg.normal;
            float alpha = (invuln > 0f && hurtLock <= 0f && ((int)(invuln * 14f) % 2 == 0)) ? 0.35f : 1f;
            Color tint = Color.white;
            if (bindT > 0f) tint = Color.Lerp(Color.white, new Color(1f, 0.85f, 0.55f), 0.5f + 0.5f * Mathf.Sin(Time.time * 30f));
            tint.a = alpha;
            bodySR.color = capeSR.color = legL.color = legR.color = tint;
            glowSR.color = new Color(1f, 0.9f, 0.7f, bindT > 0f ? 0.25f : (silk >= SilkMax ? 0.1f + 0.05f * Mathf.Sin(Time.time * 4f) : 0.05f));
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Threadbound
{
    public enum GState { Title, Playing, Paused, Message, Dead, Victory }

    // Owns the run: rooms, transitions, benches, death/respawn, boss fight, pause and time scale.
    public class Game : MonoBehaviour
    {
        public static Game I;
        public GState State = GState.Title;
        public Room room;
        public Player player;
        public CameraRig cam;
        public Hud hud;
        public readonly List<Enemy> enemies = new List<Enemy>();
        public readonly HashSet<string> collected = new HashSet<string>();
        public bool bossDefeated, bossActive;
        public string benchRoom = "hollow";
        public Vector2 benchPos;
        public float fade;
        public float playTime;
        public int deaths;
        public int resumeFrame = -1;
        public string msgTitle = "", msgBody = "";
        public float msgTime, victoryT;
        public string roomTitle = "";
        public float roomTitleT;

        float hitStopUntil, slowMoUntil;
        bool busy;
        readonly HashSet<string> visited = new HashSet<string>();

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 120;
            Art.Init();
            Sfx.Init(gameObject);

            var fxGo = new GameObject("Fx");
            fxGo.transform.SetParent(transform, false);
            fxGo.AddComponent<Fx>();

            Camera c = Camera.main;
            if (c == null)
            {
                var cg = new GameObject("Main Camera");
                cg.tag = "MainCamera";
                c = cg.AddComponent<Camera>();
            }
            if (Object.FindAnyObjectByType<AudioListener>() == null) c.gameObject.AddComponent<AudioListener>();
            cam = c.gameObject.GetComponent<CameraRig>();
            if (cam == null) cam = c.gameObject.AddComponent<CameraRig>();
            cam.Setup(c);

            hud = gameObject.AddComponent<Hud>();
            player = Player.Create();

            LoadRoom("hollow");
            benchPos = room.benches.Count > 0 ? room.benches[0] : new Vector2(6, 3);
            player.Respawn(benchPos);
            cam.Snap();
            Sfx.Music("ambient");
        }

        public void LoadRoom(string key)
        {
            if (room != null) Destroy(room.gameObject);
            enemies.Clear();
            if (Fx.I != null) Fx.I.Clear();
            var def = RoomData.Get(key);
            room = Room.Create(def);
            cam.cam.backgroundColor = new Color(room.bio.bg.r / 255f, room.bio.bg.g / 255f, room.bio.bg.b / 255f);
            if (def.music == "boss" && !bossDefeated) Sfx.Music("none");
            else Sfx.Music("ambient");
            if (!visited.Contains(key))
            {
                visited.Add(key);
                if (State != GState.Title) ShowRoomTitle();
            }
        }

        public void ShowRoomTitle()
        {
            roomTitle = room.def.name;
            roomTitleT = 3.4f;
        }

        void Update()
        {
            float udt = Time.unscaledDeltaTime;
            roomTitleT -= udt;
            switch (State)
            {
                case GState.Title:
                    if (GameInput.Down(Btn.Confirm) || GameInput.Down(Btn.Attack))
                    {
                        Resume();
                        ShowRoomTitle();
                    }
                    break;
                case GState.Playing:
                    playTime += udt;
                    if (GameInput.Down(Btn.Pause)) State = GState.Paused;
                    if (room.boss != null && !bossActive && !bossDefeated && !player.dead && player.body.pos.x > 12f && player.body.grounded) StartBoss();
                    break;
                case GState.Paused:
                    if (GameInput.Down(Btn.Pause) || GameInput.Down(Btn.Confirm)) Resume();
                    else if (GameInput.Down(Btn.Restart)) { Resume(); StartCoroutine(RespawnCo(false)); }
                    break;
                case GState.Message:
                    msgTime += udt;
                    if (msgTime > 0.8f && (GameInput.Down(Btn.Confirm) || GameInput.Down(Btn.Attack))) Resume();
                    break;
                case GState.Victory:
                    victoryT += udt;
                    if (victoryT > 2f && (GameInput.Down(Btn.Confirm) || GameInput.Down(Btn.Attack))) Resume();
                    break;
            }

            float ts = 1f;
            if (State == GState.Paused || State == GState.Message || State == GState.Victory) ts = 0f;
            else if (Time.unscaledTime < hitStopUntil) ts = 0.03f;
            else if (Time.unscaledTime < slowMoUntil) ts = 0.3f;
            Time.timeScale = ts;
        }

        void Resume()
        {
            State = GState.Playing;
            resumeFrame = Time.frameCount;
        }

        public void HitStop(float t) { hitStopUntil = Mathf.Max(hitStopUntil, Time.unscaledTime + t); }
        public void Shake(float a) { if (cam != null) cam.AddShake(a); }

        IEnumerator Fade(float target, float dur)
        {
            float start = fade, t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                fade = Mathf.Lerp(start, target, Mathf.Clamp01(t / dur));
                yield return null;
            }
            fade = target;
        }

        // ---------------- doors ----------------
        public void TryDoor(Player p)
        {
            if (busy) return;
            int side = p.body.pos.x < room.W * 0.5f ? -1 : 1;
            char d;
            if (!room.FindDoor(side, p.body.pos.y, out d))
            {
                p.body.pos.x = Mathf.Clamp(p.body.pos.x, 0.5f, room.W - 0.5f);
                return;
            }
            char toD;
            string to = room.RoomTarget(d, out toD);
            if (to == null) return;
            StartCoroutine(DoorCo(to, toD));
        }

        IEnumerator DoorCo(string to, char toDigit)
        {
            busy = true;
            player.respawning = true;
            yield return Fade(1f, 0.15f);
            LoadRoom(to);
            int face;
            Vector2 feet = room.DoorSpawn(toDigit, out face);
            player.PlaceAt(feet, face);
            player.body.vel.x = face * 6f;
            player.respawning = false;
            cam.Snap();
            yield return Fade(0f, 0.22f);
            busy = false;
        }

        // ---------------- hazards / death ----------------
        public void HazardRespawn(Player p) { StartCoroutine(HazardCo(p)); }

        IEnumerator HazardCo(Player p)
        {
            HitStop(0.1f);
            yield return new WaitForSecondsRealtime(0.25f);
            yield return Fade(1f, 0.18f);
            p.FinishHazardRespawn();
            cam.Snap();
            yield return new WaitForSecondsRealtime(0.1f);
            yield return Fade(0f, 0.25f);
        }

        public void OnPlayerDied()
        {
            StartCoroutine(RespawnCo(true));
        }

        IEnumerator RespawnCo(bool died)
        {
            if (busy) yield break;
            busy = true;
            if (died)
            {
                State = GState.Dead;
                slowMoUntil = Time.unscaledTime + 1f;
                yield return new WaitForSecondsRealtime(1.3f);
                deaths++;
            }
            yield return Fade(1f, died ? 0.9f : 0.3f);
            bossActive = false;
            LoadRoom(benchRoom);
            player.Respawn(benchPos);
            cam.Snap();
            Sfx.Music("ambient");
            Resume();
            yield return new WaitForSecondsRealtime(0.2f);
            yield return Fade(0f, 0.6f);
            busy = false;
        }

        // ---------------- benches / pickups ----------------
        public void Rest(Vector2 bench)
        {
            benchRoom = room.def.key;
            benchPos = bench;
            player.SitAt(bench);
            Sfx.Play("rest", 0.9f, 0f);
            Fx.I.Ring(bench + new Vector2(0f, 1f), new Color(1f, 0.95f, 0.8f, 0.8f), 0.5f, 5f, 0.6f);
            hud.Toast("Rested. Masks restored, return point set.");
        }

        public void Collect(Pickup p)
        {
            collected.Add(p.id);
            Sfx.Play("pickup", 1f, 0f);
            if (p.kind == Pickup.Kind.Claw)
            {
                player.hasClaw = true;
                ShowMessage("CLING CLAW",
                    "In midair, hold toward a wall to cling and slide down it.\n" +
                    "Press Jump while touching a wall to spring off it.\n" +
                    "Leap between two walls to climb narrow shafts.");
            }
            else
            {
                player.maxMasks++;
                player.masks = player.maxMasks;
                ShowMessage("ANCIENT MASK", "Your maximum masks increase by one.");
            }
        }

        public void ShowMessage(string title, string body)
        {
            msgTitle = title; msgBody = body; msgTime = 0f;
            State = GState.Message;
        }

        // ---------------- boss ----------------
        void StartBoss()
        {
            bossActive = true;
            room.SetGates(true);
            Sfx.Music("boss");
            room.boss.Activate();
        }

        public void OnBossDefeated(Boss b)
        {
            bossDefeated = true;
            bossActive = false;
            slowMoUntil = Time.unscaledTime + 1.4f;
            Sfx.Music("none");
            StartCoroutine(VictoryCo());
        }

        IEnumerator VictoryCo()
        {
            yield return new WaitForSecondsRealtime(3.4f);
            if (room != null) room.SetGates(false);
            Sfx.Play("victory", 1f, 0f);
            Sfx.Music("ambient");
            if (State == GState.Playing) { State = GState.Victory; victoryT = 0f; }
        }

        public int MasksFound()
        {
            int n = 0;
            foreach (var id in collected) if (id.EndsWith(":M")) n++;
            return n;
        }
    }
}

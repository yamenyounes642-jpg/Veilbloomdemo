using UnityEngine;

namespace Threadbound
{
    // Immediate-mode HUD (OnGUI) so the project needs no Canvas, prefabs or TextMeshPro.
    public class Hud : MonoBehaviour
    {
        GUIStyle big, title, mid, small, tiny, center;
        float hintAlpha;
        string hintText = "";
        string toast = "";
        float toastT;
        float bossShown = 1f;

        const string Controls =
            "Move  A / D or Arrows      Jump  Space / Z / K      Strike  J / X  (hold W or S to aim)\n" +
            "Dash  Shift / C / L      Bind (heal)  F / V      Needle throw  E / U      Rest at bench  W / Up      Pause  Esc\n" +
            "Gamepad:  A jump  ·  X strike  ·  RT dash  ·  Y bind  ·  B throw  ·  Start pause";

        public void Toast(string s) { toast = s; toastT = 3f; }

        GUIStyle Make(int size, FontStyle fs, TextAnchor a)
        {
            var st = new GUIStyle(GUI.skin.label);
            st.fontSize = size;
            st.fontStyle = fs;
            st.alignment = a;
            st.wordWrap = true;
            st.normal.textColor = Color.white;
            return st;
        }

        void Styles()
        {
            if (big != null) return;
            big = Make(110, FontStyle.Bold, TextAnchor.MiddleCenter);
            title = Make(54, FontStyle.Bold, TextAnchor.MiddleCenter);
            mid = Make(32, FontStyle.Normal, TextAnchor.MiddleCenter);
            center = Make(26, FontStyle.Normal, TextAnchor.MiddleCenter);
            small = Make(22, FontStyle.Normal, TextAnchor.MiddleCenter);
            tiny = Make(19, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        void Text(Rect r, string s, GUIStyle st, Color c)
        {
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, c.a * 0.8f);
            GUI.Label(new Rect(r.x + 2, r.y + 3, r.width, r.height), s, st);
            GUI.color = c;
            GUI.Label(r, s, st);
            GUI.color = old;
        }

        void Box(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Art.White);
            GUI.color = old;
        }

        void OnGUI()
        {
            var g = Game.I;
            if (g == null || g.player == null || g.room == null) return;
            Styles();
            float s = Screen.height / 1080f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float W = Screen.width / s, H = 1080f;
            float udt = Time.unscaledDeltaTime;
            var p = g.player;

            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(0, 0, W, H), Art.Vignette);

            if (g.State != GState.Title)
            {
                // masks
                for (int i = 0; i < p.maxMasks; i++)
                {
                    float shake = (i == p.masks && Time.unscaledTime - p.lastHurtTime < 0.45f) ? Random.Range(-4f, 4f) : 0f;
                    var tex = i < p.masks ? Art.MaskFull : Art.MaskEmpty;
                    GUI.DrawTexture(new Rect(44 + i * 54 + shake, 34, 48, 54), tex);
                }
                // silk spool
                bool ready = p.silk >= Player.SilkMax;
                for (int i = 0; i < Player.SilkMax; i++)
                {
                    GUI.color = (ready && i < p.silk) ? new Color(1f, 1f, 1f, 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f)) : Color.white;
                    GUI.DrawTexture(new Rect(50 + i * 26, 100, 22, 32), i < p.silk ? Art.SilkFull : Art.SilkEmpty);
                }
                GUI.color = Color.white;
                if (ready && p.masks < p.maxMasks) Text(new Rect(50 + Player.SilkMax * 26 + 10, 98, 300, 36), "F  Bind", small, new Color(1f, 0.92f, 0.75f));
                else if (p.silk >= 3) Text(new Rect(50 + Player.SilkMax * 26 + 10, 98, 300, 36), "E  Throw", tiny, new Color(1f, 1f, 1f, 0.6f));
            }

            // hint text (bottom)
            var h = g.State == GState.Playing ? g.room.ActiveHint(p.body.pos) : null;
            if (h != null) { hintText = h.text; hintAlpha = Mathf.MoveTowards(hintAlpha, 1f, udt * 4f); }
            else hintAlpha = Mathf.MoveTowards(hintAlpha, 0f, udt * 4f);
            if (hintAlpha > 0.01f && hintText != "")
            {
                Box(new Rect(W * 0.5f - 560, H - 150, 1120, 70), new Color(0.03f, 0.02f, 0.06f, 0.6f * hintAlpha));
                Text(new Rect(W * 0.5f - 550, H - 150, 1100, 70), hintText, center, new Color(1f, 0.97f, 0.9f, hintAlpha));
            }

            // bench prompt
            Vector2 bench;
            if (g.State == GState.Playing && p.NearBench(out bench))
            {
                Vector3 sp = g.cam.cam.WorldToScreenPoint(new Vector3(bench.x, bench.y + 2.4f, 0f));
                Text(new Rect(sp.x / s - 120, (Screen.height - sp.y) / s - 20, 240, 40), "W / ↑   Rest", small, new Color(1f, 0.95f, 0.8f, 0.9f));
            }

            // room title
            if (g.roomTitleT > 0f && g.State != GState.Title)
            {
                float t = g.roomTitleT;
                float a = Mathf.Clamp01((3.4f - t) / 0.6f) * Mathf.Clamp01(t / 0.8f);
                Text(new Rect(0, 170, W, 80), g.roomTitle.ToUpper(), title, new Color(1f, 0.96f, 0.88f, a));
                Box(new Rect(W * 0.5f - 160 * a, 250, 320 * a, 2), new Color(1f, 0.95f, 0.85f, a * 0.8f));
            }

            // boss bar
            var boss = g.room.boss;
            if (boss != null && g.bossActive && boss.hp > 0)
            {
                float frac = boss.hp / (float)boss.maxHp;
                bossShown = Mathf.MoveTowards(bossShown, frac, udt * 0.6f);
                float bw = 900f, bx = W * 0.5f - bw * 0.5f, by = H - 90f;
                Text(new Rect(0, by - 52, W, 44), boss.title, mid, new Color(1f, 0.9f, 1f));
                Box(new Rect(bx - 3, by - 3, bw + 6, 20), new Color(0f, 0f, 0f, 0.7f));
                Box(new Rect(bx, by, bw * bossShown, 14), new Color(1f, 1f, 1f, 0.5f));
                Box(new Rect(bx, by, bw * frac, 14), boss.Phase2 ? new Color(0.95f, 0.35f, 0.6f) : new Color(0.7f, 0.45f, 0.95f));
            }
            else bossShown = 1f;

            // toast
            if (toastT > 0f)
            {
                toastT -= udt;
                Text(new Rect(0, H * 0.3f, W, 50), toast, center, new Color(1f, 0.95f, 0.85f, Mathf.Clamp01(toastT)));
            }

            // state overlays
            switch (g.State)
            {
                case GState.Title:
                    Box(new Rect(0, 0, W, H), new Color(0.02f, 0.02f, 0.05f, 0.55f));
                    Text(new Rect(0, 240, W, 140), "THREADBOUND", big, new Color(1f, 0.96f, 0.88f));
                    Text(new Rect(0, 370, W, 50), "a tiny needle-and-silk adventure", mid, new Color(0.75f, 0.95f, 0.9f));
                    float blink = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3f);
                    Text(new Rect(0, 520, W, 50), "Press Space, Enter or A to begin", mid, new Color(1f, 1f, 1f, blink));
                    Text(new Rect(W * 0.5f - 800, H - 230, 1600, 160), Controls, tiny, new Color(1f, 1f, 1f, 0.75f));
                    break;
                case GState.Paused:
                    Box(new Rect(0, 0, W, H), new Color(0.02f, 0.02f, 0.05f, 0.7f));
                    Text(new Rect(0, 300, W, 80), "PAUSED", title, Color.white);
                    Text(new Rect(0, 400, W, 50), "Esc  Resume        R  Return to last bench", center, new Color(1f, 0.95f, 0.85f));
                    Text(new Rect(W * 0.5f - 800, 520, 1600, 160), Controls, tiny, new Color(1f, 1f, 1f, 0.8f));
                    break;
                case GState.Message:
                    float ma = Mathf.Clamp01(g.msgTime * 3f);
                    Box(new Rect(0, 0, W, H), new Color(0.02f, 0.02f, 0.05f, 0.6f * ma));
                    Box(new Rect(W * 0.5f - 520, 330, 1040, 2), new Color(1f, 0.9f, 1f, ma * 0.7f));
                    Text(new Rect(0, 350, W, 80), g.msgTitle, title, new Color(1f, 0.92f, 1f, ma));
                    Text(new Rect(W * 0.5f - 520, 440, 1040, 160), g.msgBody, center, new Color(1f, 1f, 1f, ma));
                    Box(new Rect(W * 0.5f - 520, 610, 1040, 2), new Color(1f, 0.9f, 1f, ma * 0.7f));
                    if (g.msgTime > 0.8f) Text(new Rect(0, 640, W, 40), "Press Jump to continue", small, new Color(1f, 1f, 1f, 0.7f));
                    break;
                case GState.Dead:
                    Text(new Rect(0, H * 0.45f, W, 60), "The thread snaps...", mid, new Color(1f, 0.9f, 0.9f, Mathf.Clamp01(g.fade * 2f)));
                    break;
                case GState.Victory:
                    float va = Mathf.Clamp01(g.victoryT);
                    Box(new Rect(0, 0, W, H), new Color(0.02f, 0.02f, 0.05f, 0.7f * va));
                    Text(new Rect(0, 280, W, 80), "THE LOOM WARDEN IS UNRAVELLED", title, new Color(1f, 0.92f, 1f, va));
                    Text(new Rect(0, 380, W, 50), "Thank you for playing THREADBOUND", mid, new Color(1f, 1f, 1f, va));
                    int secs = Mathf.FloorToInt(g.playTime);
                    string stats = string.Format("Time  {0}:{1:00}        Deaths  {2}        Ancient Masks  {3} / 1", secs / 60, secs % 60, g.deaths, g.MasksFound());
                    Text(new Rect(0, 470, W, 50), stats, center, new Color(0.85f, 0.95f, 1f, va));
                    if (g.victoryT > 2f) Text(new Rect(0, 580, W, 40), "Press Jump to keep exploring", small, new Color(1f, 1f, 1f, 0.7f));
                    break;
            }

            if (g.fade > 0.001f) Box(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, g.fade));
        }
    }
}

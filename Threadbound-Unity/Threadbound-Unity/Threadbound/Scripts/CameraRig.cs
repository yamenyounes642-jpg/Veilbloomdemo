using UnityEngine;

namespace Threadbound
{
    // Smooth follow with look-ahead, room clamping, screen shake and pixel-perfect zoom.
    public class CameraRig : MonoBehaviour
    {
        public Camera cam;
        float shake;
        float lookX;
        Vector2 smooth;
        int lastH = -1;
        float unitsPerPixel = 1f / 64f;

        public void Setup(Camera c)
        {
            cam = c;
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.transform.rotation = Quaternion.identity;
            UpdateZoom();
        }

        void UpdateZoom()
        {
            if (Screen.height == lastH) return;
            lastH = Screen.height;
            // integer pixel scale so the art stays crisp; aims for ~14 tiles of height
            int zoom = Mathf.Max(1, Mathf.RoundToInt(Screen.height / (Art.PPU * 14f)));
            cam.orthographicSize = Screen.height / (Art.PPU * zoom) * 0.5f;
            unitsPerPixel = 1f / (Art.PPU * zoom);
        }

        public void AddShake(float amount) { shake = Mathf.Max(shake, amount); }

        public void Snap()
        {
            var p = Game.I.player;
            if (p == null) return;
            smooth = Target(p, true);
            Place();
        }

        Vector2 Target(Player p, bool instant)
        {
            float wantLook = p.facing * 2.2f;
            lookX = instant ? wantLook : Mathf.MoveTowards(lookX, wantLook, Time.deltaTime * 5f);
            return new Vector2(p.body.pos.x + lookX, p.body.pos.y + 1.4f);
        }

        void LateUpdate()
        {
            if (cam == null || Game.I == null || Game.I.player == null || Game.I.room == null) return;
            UpdateZoom();
            Vector2 t = Target(Game.I.player, false);
            float k = 1f - Mathf.Exp(-7f * Time.unscaledDeltaTime);
            smooth = Vector2.Lerp(smooth, t, k);
            Place();
            shake = Mathf.MoveTowards(shake, 0f, Time.unscaledDeltaTime * 1.6f);
        }

        void Place()
        {
            var room = Game.I.room;
            float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
            Vector2 p = smooth;
            p.x = room.W <= halfW * 2f ? room.W * 0.5f : Mathf.Clamp(p.x, halfW, room.W - halfW);
            p.y = room.H <= halfH * 2f ? room.H * 0.5f : Mathf.Clamp(p.y, halfH, room.H - halfH);
            if (shake > 0f) p += Random.insideUnitCircle * shake * 0.5f;
            p.x = Mathf.Round(p.x / unitsPerPixel) * unitsPerPixel;
            p.y = Mathf.Round(p.y / unitsPerPixel) * unitsPerPixel;
            cam.transform.position = new Vector3(p.x, p.y, -10f);
            room.UpdateParallax(cam.transform.position);
        }
    }
}

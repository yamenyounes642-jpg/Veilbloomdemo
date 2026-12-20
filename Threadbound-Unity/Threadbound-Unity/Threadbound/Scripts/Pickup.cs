using UnityEngine;

namespace Threadbound
{
    // Cling Claw (wall-jump ability) and Ancient Mask (+1 max health).
    public class Pickup : MonoBehaviour
    {
        public enum Kind { Claw, Mask }
        public Kind kind;
        public string id;
        Vector2 basePos;
        SpriteRenderer sr, glow;
        float t;

        public static Pickup Spawn(Room room, Kind kind, Vector2 pos, string id)
        {
            var go = new GameObject("Pickup_" + kind);
            go.transform.SetParent(room.transform, false);
            var p = go.AddComponent<Pickup>();
            p.kind = kind; p.id = id; p.basePos = pos;
            p.glow = Art.NewSR("glow", go.transform, Art.Glow, 4);
            p.glow.transform.localScale = Vector3.one * 3f;
            p.glow.color = kind == Kind.Claw ? new Color(0.9f, 0.6f, 1f, 0.35f) : new Color(1f, 0.95f, 0.8f, 0.35f);
            p.sr = Art.NewSR("item", go.transform, kind == Kind.Claw ? Art.ClawOrb : Art.MaskItem, 5);
            go.transform.position = pos;
            return p;
        }

        void Update()
        {
            t += Time.deltaTime;
            transform.position = new Vector3(basePos.x, basePos.y + Mathf.Sin(t * 2.5f) * 0.15f, 0f);
            glow.transform.localScale = Vector3.one * (3f + Mathf.Sin(t * 4f) * 0.3f);
            if (Random.value < 0.15f)
                Fx.I.Spawn(Art.Dot, basePos + Random.insideUnitCircle * 0.8f, new Vector2(0f, 0.8f), 0.8f, 1.2f, 0f, glow.color * 2f, new Color(1, 1, 1, 0), 0f, 0f, 6);

            var g = Game.I;
            if (g == null || g.State != GState.Playing || g.player == null || g.player.dead) return;
            if ((g.player.body.pos - (Vector2)transform.position).magnitude < 1.1f)
            {
                g.Collect(this);
                Fx.I.Ring(transform.position, Color.white, 0.5f, 5f, 0.5f);
                Fx.I.Burst(transform.position, 30, glow.color * 2f, 9f, 0.8f, 1.8f, 0f);
                Destroy(gameObject);
            }
        }
    }
}

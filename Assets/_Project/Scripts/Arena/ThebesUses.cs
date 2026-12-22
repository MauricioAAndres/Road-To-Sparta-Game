using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>What the player can do with E about Thebes besides the story: sit on a bench, drink at a fountain, pray
    /// at the agora's altar, sit by a camp fire. The body does it with the activities' clips (the same the townsfolk
    /// use); E again, or any move, and he gets up. Sitting and by a fire he gets his breath back a little; the fountain's
    /// water a little more.</summary>
    public static class ThebesUses
    {
        public enum Kind { None, Bench, Fountain, Altar, Fire, Wall }
        /// <summary>What the player is doing now (None when he is up).</summary>
        public static Kind Doing { get; private set; }
        static float since, healed, lastDrink = -999f;
        public static int Uses;

        public const float Reach = 1.6f;

        /// <summary>The nearest free place of each sort within reach (a bench's seat, a side of a fountain, a place at
        /// the altar, a place by a camp fire), the nearest of all.</summary>
        public static bool Nearest(Vector3 p, Vector3 facing, out Kind kind, out Vector3 at, out Vector3 face)
        {
            Kind bk = Kind.None; Vector3 ba = Vector3.zero, bf = Vector3.zero;
            kind = Kind.None; at = face = Vector3.zero;
            float bd = Reach;
            var crowd = ThebesCrowd.Instance;
            if (crowd != null)
            {
                Try(Kind.Bench, crowd.FreeSpot(0, p, Reach, out var a0, out var f0), a0, f0);
                Try(Kind.Fountain, crowd.FreeSpot(3, p, Reach, out var a1, out var f1), a1, f1);
                Try(Kind.Altar, crowd.FreeSpot(2, p, Reach, out var a2, out var f2), a2, f2);
            }
            foreach (var fc in ThebesCity.Fires)
            {
                Vector3 off = p - fc; off.y = 0f;
                float r = off.magnitude;
                if (r > 2.6f || r < 0.5f || Mathf.Abs(p.y - fc.y) > 1.2f) continue;
                Vector3 seat = fc + off / r * (Thebes.Night ? 1.3f : 1.55f); seat.y = ThebesGen.HeightAt(seat.x, seat.z);
                Try(Kind.Fire, true, seat, -off / r);
            }
            kind = bk; at = ba; face = bf;
            // a wall at his back or before him (only standing still: walking by a wall no prompt comes up)
            if (bk == Kind.None && still > 0.4f && WallAt(p, facing, out var wa, out var wn)) { bk = Kind.Wall; ba = wa; bf = wn; }
            kind = bk; at = ba; face = bf;
            return kind != Kind.None;

            void Try(Kind k, bool got, Vector3 a, Vector3 f)
            {
                if (!got) return;
                Vector3 d = a - p; d.y = 0f;
                float m = d.magnitude;
                if (m >= bd || Mathf.Abs(a.y - p.y) > 1.2f) return;
                bd = m; bk = k; ba = a; bf = f;
            }
        }

        static readonly RaycastHit[] hits = new RaycastHit[8];
        static float still; static Vector3 lastP;
        /// <summary>For the tests: why walls were turned down (no hit, not facing, no knees/shoulders, too narrow, ground).</summary>
        public static readonly int[] WallWhy = new int[6];
        public static string LastHit = "";
        public static readonly Dictionary<string, int> HitNames = new Dictionary<string, int>();
        /// <summary>For the tests: standing still this long.</summary>
        public static float Still { get => still; set => still = value; }

        /// <summary>A wall one can lean on: something built (no one, no cart, no animal) close behind or before him,
        /// upright, as high as his shoulders and down to his knees, the ground flat there; where his body goes (his back
        /// to it) and which way he looks (out from it).</summary>
        public static bool WallAt(Vector3 p, Vector3 fw, out Vector3 at, out Vector3 face)
        {
            at = face = Vector3.zero;
            float best = 0.95f; bool got = false;
            fw.y = 0f; if (fw.sqrMagnitude < 0.01f) fw = Vector3.forward; fw.Normalize();
            foreach (var dir in new[] { -fw, fw, Quaternion.Euler(0f, 90f, 0f) * fw, Quaternion.Euler(0f, -90f, 0f) * fw })
            {
                if (!Wall(p + Vector3.up * 1.15f, dir, best, out var h)) { WallWhy[0]++; continue; }
                LastHit = h.collider.name + "/" + (h.collider.transform.parent != null ? h.collider.transform.parent.name : "") + "/" + h.collider.transform.root.name + " " + h.collider.GetType().Name + " L" + h.collider.gameObject.layer + " b" + h.collider.bounds.size.ToString("0.0");
                HitNames[LastHit] = HitNames.TryGetValue(LastHit, out var hc) ? hc + 1 : 1;
                Vector3 n = h.normal; n.y = 0f; n.Normalize();
                if (Vector3.Dot(n, -dir) < 0.75f) { WallWhy[1]++; continue; }
                // knees and shoulders against it too, a flat face (not a post or a rail)
                // the same face from the knees to over the head (not a low wall with a house behind it)
                float d0 = Vector3.Dot(h.point - p, -n);
                bool Same(Vector3 from, out RaycastHit q) => Wall(from, -n, d0 + 0.4f, out q) && Mathf.Abs(Vector3.Dot(q.point - p, -n) - d0) < 0.15f;
                if (!Same(p + Vector3.up * 0.6f, out _) || !Same(p + Vector3.up * 1.45f, out _) || !Same(p + Vector3.up * 1.8f, out _)) { WallWhy[2]++; continue; }
                Vector3 side = Vector3.Cross(Vector3.up, n);
                if (!Same(p + Vector3.up * 1.15f + side * 0.3f, out _) || !Same(p + Vector3.up * 1.15f - side * 0.3f, out _)) { WallWhy[3]++; continue; }
                Vector3 a = h.point + n * 0.24f; a.y = p.y;
                if (Mathf.Abs(ThebesGen.HeightAt(a.x, a.z) - p.y) > 0.35f && !Physics.Raycast(a + Vector3.up * 0.4f, Vector3.down, 0.8f, Ragdoll.GroundMask, QueryTriggerInteraction.Ignore)) { WallWhy[4]++; continue; }
                best = h.distance; at = a; face = n; got = true;
            }
            return got;
        }
        static bool Wall(Vector3 from, Vector3 dir, float len, out RaycastHit hit)
        {
            hit = default;
            int n = Physics.RaycastNonAlloc(from, dir, hits, len, Ragdoll.GroundMask, QueryTriggerInteraction.Ignore);
            float bd = float.MaxValue; bool got = false;
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].collider;
                if (c.attachedRigidbody != null || c.GetComponentInParent<Fighter>() != null || c.GetComponentInParent<HorseRide>() != null) continue;
                if (c.transform.root.name.StartsWith("Cart_")) continue;
                if (Mathf.Abs(hits[i].normal.y) > 0.3f) continue;
                if (hits[i].distance < bd) { bd = hits[i].distance; hit = hits[i]; got = true; }
            }
            return got;
        }

        static string Label(Kind k) => k switch
        {
            Kind.Bench => "SENTARSE EN EL BANCO",
            Kind.Fountain => "BEBER DE LA FUENTE",
            Kind.Altar => "REZAR EN EL ALTAR",
            Kind.Fire => Thebes.Night ? "CALENTARSE LAS MANOS AL FUEGO" : "SENTARSE JUNTO AL FUEGO",
            Kind.Wall => "APOYARSE EN LA PARED",
            _ => null,
        };

        /// <summary>The E of these places (after the story's own: those come first).</summary>
        public static void Offer(Fighter player, GameHUD hud, Vector3 p, ref string want, ref System.Action act)
        {
            if (player == null) return;
            Vector3 mv = player.transform.position - lastP; mv.y = 0f; lastP = player.transform.position;
            if (mv.magnitude > 0.02f || player.State != FighterState.Idle) still = 0f; else still += Time.deltaTime;
            if (Doing != Kind.None)
            {
                if (!player.InActivity) { Doing = Kind.None; return; }
                if (player.ActivityLeaving || Time.time - since < 0.6f) return;
                want = Doing == Kind.Altar ? "DEJAR DE REZAR" : "LEVANTARSE";
                act = () => player.StopActivity();
                return;
            }
            if (!player.IsAlive || player.KnockedOut || player.Mounted != null || player.State != FighterState.Idle || !player.IsGrounded || player.Crouching) return;
            if (!Nearest(p, player.transform.forward, out var k, out var at, out var face)) return;
            want = Label(k);
            act = () => Use(player, hud, k, at, face);
        }

        /// <summary>Does it (public for the tests).</summary>
        public static bool Use(Fighter player, GameHUD hud, Kind k, Vector3 at, Vector3 face)
        {
            face.y = 0f; if (face.sqrMagnitude < 0.001f) face = player.transform.forward; face.Normalize();
            var pose = new Pose(at, Quaternion.LookRotation(face));
            bool ok = k switch
            {
                Kind.Bench => player.TryActivityAt(Fighter.ActChair, pose, at - face * 0.7f),
                Kind.Fountain => player.TryActivityAt(Fighter.ActDrink, pose, at),
                Kind.Altar => player.TryActivityAt(Fighter.ActPray, pose, at),
                Kind.Fire => player.TryActivityAt(Thebes.Night ? Fighter.ActWarm : Fighter.ActSitGround, pose, at),
                Kind.Wall => player.TryActivityAt(Fighter.ActLean, pose, at),
                _ => false,
            };
            if (!ok) { hud?.ShowMessage("AHORA NO", 1.2f); return false; }
            Doing = k; since = Time.time; healed = 0f; Uses++;
            switch (k)
            {
                case Kind.Fountain:
                    if (Time.time - lastDrink > 30f)
                    {
                        lastDrink = Time.time;
                        float h = player.Health.Max * 0.12f;
                        player.Health.Heal(h);
                        hud?.ShowMessage("BEBES AGUA FRESCA DE LA FUENTE  (+" + Mathf.RoundToInt(h) + " VIDA)", 2.5f);
                    }
                    else hud?.ShowMessage("YA NO TIENES SED", 1.8f);
                    break;
                case Kind.Altar:
                    hud?.ShowMessage(Thebes.Night ? "REZAS EN SILENCIO A LOS DIOSES DE TEBAS. NADIE TE MIRA" : "REZAS A LOS DIOSES DE TEBAS, ENTRE TEBANOS QUE NO SABEN QUIEN ERES", 3f);
                    break;
                case Kind.Fire:
                    if (Thebes.Night) hud?.ShowMessage("ACERCAS LAS MANOS AL FUEGO: EL CALOR TE AFLOJA LOS HOMBROS", 2.5f);
                    break;
            }
            Debug.Log($"[TEB] the player: {k} at ({ThebesGen.PX(at.x):0},{ThebesGen.PY(at.z):0})");
            return true;
        }

        /// <summary>Each frame: while sitting (on a bench, by a fire) he gets his breath back, slowly; a hit or a move
        /// and it is over.</summary>
        public static void Tick(Fighter player, float dt)
        {
            if (Doing == Kind.None || player == null) return;
            if (!player.InActivity) { Doing = Kind.None; return; }
            if (player.ActivityLeaving || Time.time - since < 2f) return;
            if (Doing == Kind.Bench || Doing == Kind.Fire)
            {
                float rate = player.Health.Max * (Doing == Kind.Fire && Thebes.Night ? 0.012f : 0.008f);
                float cap = player.Health.Max * 0.35f;   // a rest, not a cure
                if (healed < cap && player.Health.Current < player.Health.Max) { float h = Mathf.Min(rate * dt, cap - healed); player.Health.Heal(h); healed += h; }
            }
        }

        public static void Reset() { Doing = Kind.None; lastDrink = -999f; Uses = 0; }
    }
}

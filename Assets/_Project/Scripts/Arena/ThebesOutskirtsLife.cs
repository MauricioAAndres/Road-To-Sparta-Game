using System.Collections;
using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The outskirts' people: the stonecutters at the quarry, the woodcutters, the potters, the farmers (by day), the
    /// Thebans in the Persians' cage (always). The tomb of the Minyans: three robbers camp in it (they fight whoever comes
    /// near); the larnax at its back holds the old king's gold; the stele in the grave circle tells who lies there.
    /// </summary>
    public partial class ThebesMain
    {
        class OutWorker { public Fighter F; public string Mark; public int Act; public bool Always, Night; public Vector3 At, Face; public bool Naps; }
        /// <summary>For the tests: those warming their hands at the camp fires at night, those resting at midday now.</summary>
        public int FireFolk { get { int n = 0; foreach (var w in outWorkers) if (w.Night) n++; return n; } }
        public int Napping { get { int n = 0; foreach (var w in outWorkers) if (w.F != null && w.F.gameObject.activeSelf && w.F.InActivity && w.F.ActivityKind == Fighter.ActRest) n++; return n; } }
        public Fighter Napper { get { foreach (var w in outWorkers) if (w.F != null && w.F.gameObject.activeSelf && w.F.InActivity && w.F.ActivityKind == Fighter.ActRest) return w.F; return null; } }
        public int Warming { get { int n = 0; foreach (var w in outWorkers) if (w.F != null && w.F.gameObject.activeSelf && w.F.InActivity && w.F.ActivityKind == Fighter.ActWarm) n++; return n; } }
        readonly List<OutWorker> outWorkers = new List<OutWorker>();
        public readonly List<Fighter> Robbers = new List<Fighter>();
        float outT;
        public int OutWorkers => outWorkers.Count;
        public int OutWorkersShown { get { int n = 0; foreach (var w in outWorkers) if (w.F != null && w.F.gameObject.activeSelf) n++; return n; } }

        void BuildOutskirtsLife()
        {
            var M = ThebesCity.Marks; var F = ThebesCity.Faces;
            int seed = 7801;
            void Add(string mark, string name, bool woman, Color cloth, string kind, int act, bool always = false)
            {
                if (!M.TryGetValue(mark, out var at)) return;
                var face = F.TryGetValue(mark, out var fc) ? fc : Vector3.forward;
                var f = Civil(name, seed++, at, face, woman, cloth, kind);
                if (f == null) return;
                f.gameObject.SetActive(false);
                // every other worker by day lies down a while at midday (not the potters' wheel, not the prisoners)
                outWorkers.Add(new OutWorker { F = f, Mark = mark, Act = act, Always = always, At = at, Face = face, Naps = !always && (outWorkers.Count & 1) == 0 });
            }
            Color dust = new Color(0.72f, 0.68f, 0.58f), brown = new Color(0.48f, 0.38f, 0.26f), green = new Color(0.4f, 0.42f, 0.28f), rag = new Color(0.5f, 0.45f, 0.38f);
            for (int i = 0; i < 5; i++) Add("q_work" + i, "Cantero", false, dust, "Aldeano", Fighter.ActHammer);
            for (int i = 0; i < 4; i++) Add("w_cut" + i, "Leñador", false, brown, "Aldeano", Fighter.ActHammer);
            Add("p_work0", "Alfarero", false, new Color(0.55f, 0.4f, 0.3f), "Aldeano", Fighter.ActHammer);
            Add("p_work1", "Alfarero", false, new Color(0.5f, 0.36f, 0.28f), "Aldeano", -1);
            foreach (var farm in new[] { "farm_ismenos", "farm_dirce", "farm_south", "farm_postern" })
            {
                Add(farm + "_work0", "Campesino", false, green, "Aldeano", -1);
                Add(farm + "_work1", "Campesina", true, new Color(0.6f, 0.5f, 0.4f), "Aldeana", Fighter.ActCook);
            }
            Add("pc_cage0", "Preso tebano", false, rag, "Tebano", Fighter.ActSitGround, true);
            Add("pc_cage1", "Preso tebano", false, rag * 0.9f, "Tebano", Fighter.ActSitGround, true);
            // at night, two by each camp fire outside the walls (not the Persians': theirs are soldiers'), warming
            // their hands, the people of the place it is in
            int fires = 0;
            foreach (var fc in ThebesCity.Fires)
            {
                float X = ThebesGen.PX(fc.x), Y = ThebesGen.PY(fc.z);
                if (ThebesGen.CityDepth(X, Y) > -6f) continue;
                string where = ThebesDirector.Region(fc);
                if (where.Contains("PERSA")) continue;
                string who = where.Contains("LEÑADOR") ? "Leñador" : where.Contains("CANTERA") ? "Cantero" : where.Contains("ALFARER") ? "Alfarero" : where.Contains("GRANJA") ? "Campesino" : where.Contains("ARRABAL") ? "Vecino del arrabal" : where.Contains("TUMBA") || where.Contains("TESORO") || where.Contains("NECROP") ? null : "Pastor";
                if (who == null) continue;
                fires++;
                float a0 = (X * 13f + Y * 7f) % 360f;
                for (int k = 0; k < 2; k++)
                {
                    Vector3 off = Quaternion.Euler(0f, a0 + k * 140f, 0f) * Vector3.forward;
                    Vector3 at = fc + off * 1.3f; at.y = ThebesGen.HeightAt(at.x, at.z);
                    if (Physics.CheckCapsule(at + Vector3.up * 0.4f, at + Vector3.up * 1.2f, 0.25f, Ragdoll.GroundMask, QueryTriggerInteraction.Ignore)) continue;
                    var f = Civil(who, seed++, at, -off, false, k == 0 ? new Color(0.5f, 0.4f, 0.3f) : new Color(0.42f, 0.4f, 0.32f), "Aldeano");
                    if (f == null) continue;
                    f.gameObject.SetActive(false);
                    outWorkers.Add(new OutWorker { F = f, Mark = null, Act = Fighter.ActWarm, Night = true, At = at, Face = -off });
                }
            }
            Debug.Log($"[TEB] the outskirts' people: {outWorkers.Count} ({FireFolk} by {fires} camp fires at night)");
        }

        void OutskirtsUpdate(float dt)
        {
            if ((outT -= dt) > 0f) return;
            outT = 0.5f;
            float hr = Thebes.Hour;
            bool day = hr >= 7f && hr < 19f, night = hr >= 20f || hr < 5f, noon = hr >= 12.5f && hr < 14.5f;
            Vector3 pp = player.transform.position;
            foreach (var w in outWorkers)
            {
                if (w.F == null) continue;
                var at = w.At;
                bool on = (w.Night ? night : day || w.Always) && Flat(pp - at) < 160f;
                if (w.F.gameObject.activeSelf != on)
                {
                    w.F.gameObject.SetActive(on);
                    if (on) ThebesDirector.Put(w.F, at);
                }
                if (!on || !w.F.IsAlive || w.F.KnockedOut) continue;
                // midday: the nappers down on the ground a little back from their work; after it, back to it
                int act = w.Naps && noon ? Fighter.ActRest : w.Act;
                if (w.F.InActivity)
                {
                    if (w.F.ActivityKind != act && !w.F.ActivityLeaving && (act == Fighter.ActRest || w.F.ActivityKind == Fighter.ActRest)) w.F.StopActivity();
                    continue;
                }
                if (act < 0 || !w.F.IsGrounded || w.F.State != FighterState.Idle) continue;
                var face = w.Face; face.y = 0f; if (face.sqrMagnitude < 0.01f) face = Vector3.forward; face.Normalize();
                if (act == Fighter.ActRest)
                {
                    Vector3 lie = at - face * 1.6f; lie.y = ThebesGen.HeightAt(lie.x, lie.z);
                    w.F.TryActivityAt(Fighter.ActRest, new Pose(lie, Quaternion.LookRotation(face)), at, false);
                }
                else if (act == Fighter.ActSitGround) w.F.TryActivity(Fighter.ActSitGround, true);
                else w.F.TryActivityAt(act, new Pose(at, Quaternion.LookRotation(face)), at, false);
            }
            RobbersUpdate(pp);
        }

        // ------------------------------------------------------------------ the robbers in the tomb
        void RobbersUpdate(Vector3 pp)
        {
            if (boot == null || !ThebesCity.Marks.TryGetValue("tholos", out var tomb)) return;
            if (!Leads) return; // online the leader's game runs them, for whoever goes in
            if (Robbers.Count == 0)
            {
                if (Has("robbers_done") || D.InScene || D.NearestPlayer(tomb) > 45f) return;
                for (int i = 0; i < 3; i++)
                {
                    var at = ThebesCity.Marks["tholos_robber" + i];
                    var f = boot.SpawnBandit(at, i, 2);
                    if (f == null) continue;
                    ThebesDirector.Put(f, at);
                    f.DisplayName = i == 0 ? "Saqueador de tumbas" : "Saqueador";
                    Robbers.Add(f);
                }
                if (Net != null) Gladiator.Net.NetArena.Instance?.AddBots(new List<Fighter>(Robbers));
                D.SayAll("¡HAY ALGUIEN DENTRO DE LA TUMBA!", 3f);
                Debug.Log($"[TEB] the tomb robbers: {Robbers.Count}");
                return;
            }
            bool alive = false; foreach (var f in Robbers) if (f != null && f.IsAlive && !f.KnockedOut) alive = true;
            if (!alive)
            {
                ClearRobbers();
                D.Act("m_robbers_done");
                D.SayAll("LOS SAQUEADORES YA NO MOLESTARAN A LOS MUERTOS", 3.5f);
                return;
            }
            // gone far, or fallen: they go back to their digging (and wait for the next one)
            if (D.NearestPlayer(tomb) > 110f || PlayerDown && Companions == 0) ClearRobbers();
        }

        /// <summary>The robbers on their feet, as this game sees them.</summary>
        bool RobbersUp
        {
            get
            {
                var l = Leads || Gladiator.Net.NetArena.Instance == null ? Robbers : Gladiator.Net.NetArena.Instance.Rivals;
                foreach (var f in l) if (f != null && f.IsAlive && !f.KnockedOut && f.DisplayName.StartsWith("Saqueador")) return true;
                return false;
            }
        }

        void ClearRobbers()
        {
            if (Net != null && Robbers.Count > 0) Gladiator.Net.NetArena.Instance?.RemoveBots(new List<Fighter>(Robbers));
            foreach (var f in Robbers) if (f != null) { boot?.Enemies.Remove(f); Destroy(f.gameObject); }
            Robbers.Clear();
        }

        bool OutskirtsOffer(Vector3 p, ref string want, ref System.Action act)
        {
            var M = ThebesCity.Marks;
            if (M.TryGetValue("tholos_chest", out var ch) && Flat(p - ch) < 1.8f && Mathf.Abs(p.y - ch.y) < 1.5f)
            {
                if (Has("tholos_found")) { want = "EL LARNAX (VACIO)"; act = () => hud?.ShowMessage("YA NO QUEDA NADA: SOLO POLVO Y HUESOS", 3f); return true; }
                want = "ABRIR EL LARNAX DEL REY";
                act = () =>
                {
                    if (RobbersUp) { hud?.ShowMessage("LOS SAQUEADORES NO TE DEJAN ACERCARTE", 3f); return; }
                    StartCoroutine(OpenLarnax());
                };
                return true;
            }
            if (M.TryGetValue("c_stele", out var st) && Flat(p - st) < 2.2f)
            { want = "LEER LAS ESTELAS"; act = () => StartCoroutine(ReadStele()); return true; }
            return false;
        }

        IEnumerator OpenLarnax()
        {
            if (!Claim("tholos_found")) yield break;
            talking = true;
            yield return Say("EL LARNAX", "LEVANTAS LA TAPA DE BARRO PINTADO. DENTRO, ENTRE HUESOS MUY VIEJOS, BRILLA EL ORO: UNA MASCARA CON UN ROSTRO BARBADO, ANILLOS, UNA COPA.");
            if (Taken("tholos_found")) { TooLate(); yield break; }
            hud?.Dialogue?.Hide();
            talking = false;
            Purse += 60;
            hud?.ShowMessage("EL ORO DEL REY MINIAS: +60 DRACMAS  (TIENES " + Purse + ")", 4f);
            D.Act("m_tholos_found");
            Gladiator.Audio.AudioManager.Flat2D("horn_start", 0.25f);
        }

        IEnumerator ReadStele()
        {
            talking = true;
            yield return Say("LAS ESTELAS", "LAS LETRAS SON MAS VIEJAS QUE LAS DE TEBAS. UN CARRO, UN GUERRERO, UN LEON. DICEN LOS PASTORES QUE AQUI ESTAN LOS REYES MINIAS, LOS DE ORCOMENO.");
            yield return Say("LAS ESTELAS", "EL MAS RICO DE TODOS NO ESTA AQUI: DICEN QUE DUERME BAJO LA COLINA DEL SUR, EN SU TESORO DE PIEDRA, CON TODO SU ORO.");
            hud?.Dialogue?.Hide();
            talking = false;
        }
    }
}

using System.Collections.Generic;
using Gladiator.Combat;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The One-Eye's, seen: the garrison's soldier off duty on the empty bench of the left table in the evening (E: a cup
    /// of wine for him, the guard change), and, for the man who did Kleandros's three jobs in Boeotia (and never fought for
    /// the Persians), two of Kleandros's mercenaries on the bench by the door, now paid by the Persians to keep their gates.
    /// </summary>
    public partial class ThebesMain
    {
        public Fighter Soldier { get; private set; }
        public readonly List<Fighter> Mercs = new List<Fighter>();
        const string SoldierSeat = "inn_tuerto_seat1";

        bool SoldierShown => Given && !Has("guardchange") && Evening;
        bool MercsShown => Given && !Has("guardchange") && Has("ch1_kleandros") && !Has("ch1_persians");

        void BuildTuerto()
        {
            var M = ThebesCity.Marks; var F = ThebesCity.Faces;
            if (M.TryGetValue(SoldierSeat, out var s))
            {
                Soldier = Civil("Tebano", 7701, s + Vector3.up * 0.1f, F[SoldierSeat], false, new Color(0.55f, 0.18f, 0.15f), "Tebano");
                if (Soldier != null) Soldier.gameObject.SetActive(false);
            }
            if (M.TryGetValue("inn_tuerto_door", out var d))
            {
                Vector3 face = F.TryGetValue("inn_tuerto_in", out var fi) ? -fi : Vector3.forward; // (looking out of the door)
                Vector3 side = Vector3.Cross(Vector3.up, face);
                for (int i = 0; i < 2; i++)
                {
                    var m = Civil(i == 0 ? "Mercenario de Kleandros" : "Mercenario", 7711 + i, d + side * (2.6f + i * 0.9f) - face * 0.3f + Vector3.up * 0.1f, -side * (i == 0 ? 1f : -1f) + face * 0.3f, false, new Color(0.36f, 0.33f, 0.24f), "Mercenario");
                    if (m == null) continue;
                    m.gameObject.SetActive(false);
                    Mercs.Add(m);
                }
            }
        }

        void TuertoPeople()
        {
            if (Soldier != null)
            {
                bool on = SoldierShown;
                if (Soldier.gameObject.activeSelf != on)
                {
                    Soldier.gameObject.SetActive(on);
                    if (on) ThebesDirector.Put(Soldier, ThebesCity.Marks[SoldierSeat]);
                }
                if (on && !Soldier.InActivity && Soldier.IsGrounded)
                {
                    var at = ThebesCity.Marks[SoldierSeat]; var face = ThebesCity.Faces[SoldierSeat];
                    Soldier.TryActivityAt(Fighter.ActChair, new Pose(at, Quaternion.LookRotation(face)), at - face * 0.7f, true);
                }
            }
            bool mo = MercsShown;
            foreach (var m in Mercs) if (m != null && m.gameObject.activeSelf != mo) m.gameObject.SetActive(mo);
        }

        bool TuertoOffer(Vector3 p, ref string want, ref System.Action act)
        {
            if (Soldier != null && Soldier.gameObject.activeSelf && Flat(p - Soldier.transform.position) < 2.2f && Mathf.Abs(p.y - Soldier.transform.position.y) < 1.5f)
            {
                if (Purse < WinePrice) { want = "EL SOLDADO DEL RINCON  (UN VINO CUESTA " + WinePrice + " DRACMAS)"; act = () => hud?.ShowMessage("NO TIENES " + WinePrice + " DRACMAS PARA INVITARLE", 3f); return true; }
                want = "INVITAR UN VINO AL SOLDADO  (" + WinePrice + " DRACMAS)";
                act = () => { Purse -= WinePrice; hud?.ShowMessage("POLIDORO LE SIRVE UN VINO AL SOLDADO  (TE QUEDAN " + Purse + ")", 2.5f); StartCoroutine(SoldierTalk()); };
                return true;
            }
            foreach (var m in Mercs)
                if (m != null && m.gameObject.activeSelf && Flat(p - m.transform.position) < 2.4f)
                {
                    want = "SALUDAR A LOS MERCENARIOS DE KLEANDROS";
                    act = () => StartCoroutine(MercsTalk());
                    return true;
                }
            return false;
        }
    }
}

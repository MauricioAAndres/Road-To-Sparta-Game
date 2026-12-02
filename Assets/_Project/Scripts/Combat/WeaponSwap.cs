using UnityEngine;

namespace Gladiator.Combat
{
    /// <summary>
    /// A second weapon carried and not in the hand (the hoplite's spear and his short sword): the swap key puts the
    /// one in the hand away and takes the other. The one put away is worn where it is carried (the spear across the
    /// back, the sword at the belt: HumanoidPoser places it every frame) and is not on the ground for anybody.
    /// </summary>
    public class WeaponSwap : MonoBehaviour
    {
        public Weapon Spare { get; private set; }
        Fighter fighter;

        public static WeaponSwap Give(Fighter f, Weapon spare)
        {
            var s = f.GetComponent<WeaponSwap>() ?? f.gameObject.AddComponent<WeaponSwap>();
            s.fighter = f;
            if (s.Spare != null && s.Spare != spare) Destroy(s.Spare.gameObject);
            s.Spare = spare;
            spare.AttachTo(f, f.transform); // held (no physics, nobody can pick it up)
            spare.gameObject.SetActive(true);
            return s;
        }

        /// <summary>Puts the weapon in the hand away and takes the spare. False when busy (attacking, staggered...).</summary>
        public bool Swap()
        {
            if (fighter == null) fighter = GetComponent<Fighter>();
            if (fighter == null || !fighter.IsAlive || Spare == null) return false;
            if (fighter.State != FighterState.Idle && fighter.State != FighterState.Blocking) return false;
            bool wasAway = fighter.Sheathed && fighter.SheathPhase < 0f;
            var held = fighter.CurrentWeapon;
            var next = Spare;
            if (held != null)
            {
                fighter.DropWeapon(Vector3.zero);
                held.AttachTo(fighter, transform); // to the back / the belt
                // a second weapon promoted to the hand by the drop goes back to the left hand: there is none with a shield
            }
            next.gameObject.SetActive(true);
            fighter.Equip(next);
            Spare = held;
            // the hand goes to where the new one hangs and draws it (unless everything was put away)
            fighter.SetSheathed(true, true);
            if (!wasAway) fighter.SetSheathed(false, false, Fighter.QuickDrawSeconds + 0.1f);
            return true;
        }

        /// <summary>The spare taken off (to the backpack or the ground): it is gone from him.</summary>
        public void Clear()
        {
            if (Spare != null) Destroy(Spare.gameObject);
            Spare = null;
        }

        void OnDestroy()
        {
            if (Spare != null && Spare.Holder == fighter) Destroy(Spare.gameObject);
        }
    }
}

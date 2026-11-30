using UnityEngine;

namespace Gladiator.Combat
{
    /// <summary>
    /// A blade at the belt: when the fighter loses its weapon (disarmed), it draws this one a moment later, once.
    /// (The Persians carry a dagger, the bandits a knife.)
    /// </summary>
    public class Sidearm : MonoBehaviour
    {
        WeaponStats stats;
        Fighter f;
        float emptySince = -1f;
        public bool Drawn { get; private set; }

        public static void Give(Fighter f, WeaponStats s)
        {
            if (f == null || s == null) return;
            var a = f.gameObject.AddComponent<Sidearm>();
            a.stats = s;
            a.f = f;
        }

        void Update()
        {
            if (Drawn || f == null || !f.IsAlive) return;
            if (f.CurrentWeapon != null) { emptySince = -1f; return; }
            if (emptySince < 0f) { emptySince = Time.time; return; }
            if (Time.time - emptySince < 0.12f || f.IsAttacking) return; // at once: before it stoops for what it dropped
            Drawn = true;
            f.Equip(WeaponFactory.Create(stats));
        }
    }
}

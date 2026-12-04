using Gladiator.Combat;
using Gladiator.Town;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The homes of Thebes you walk into (<see cref="ThebesCity.Homes"/>): a door opens as one comes up to it and shuts
    /// behind him; inside (or at its door) its roof hides and its hearth is lit, so the camera looks in.
    /// </summary>
    public class ThebesHomes : MonoBehaviour
    {
        public static ThebesHomes Instance { get; private set; }
        Fighter player;
        HouseInterior homeIn;
        /// <summary>The home the player is in now (its roof hidden), for the tests.</summary>
        public HouseInterior HomeIn => homeIn;
        float lookT;

        public static ThebesHomes Attach(GameObject host, Fighter p)
        {
            var h = host.AddComponent<ThebesHomes>();
            h.player = p; Instance = h;
            return h;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            var homes = ThebesCity.Homes;
            if (homes.Count == 0 || player == null) return;
            if ((lookT -= Time.deltaTime) > 0f) return;
            lookT = 0.1f;
            Vector3 p = player.transform.position;
            HouseInterior inside = null;
            foreach (var h in homes)
            {
                if (h == null) continue;
                var dr = h.Door;
                if (dr == null) { if (h.Contains(p)) inside = h; continue; }
                Vector3 c = dr.Center;
                float dd = new Vector3(p.x - c.x, 0f, p.z - c.z).magnitude, dy = Mathf.Abs(p.y - c.y);
                if (dd > 40f) { if (dr.IsOpen) dr.SetOpen(false); continue; }
                if (h.Contains(p)) inside = h;
                if (dd < 1.9f && dy < 1.6f && !dr.IsOpen) dr.SetOpen(true);
                else if (dr.IsOpen && dd > 4.5f) dr.SetOpen(false);
                if (inside == null && dd < 2.4f && dy < 1.6f) inside = h;
            }
            if (inside == homeIn) return;
            if (homeIn != null) { homeIn.ShowUpper(true); homeIn.SetLights(false); }
            homeIn = inside;
            if (homeIn != null) { homeIn.ShowUpper(false); homeIn.SetLights(true); }
        }
    }
}

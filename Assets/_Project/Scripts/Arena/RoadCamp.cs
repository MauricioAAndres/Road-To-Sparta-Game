using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// A camp on the road: a ring of stones with the fire burning (its light flickers), a couple of logs to sit on and
    /// two tents behind it. The enemies wait in one beside the road (the ambushes); the hoplites pitch one for the night.
    /// </summary>
    public static class RoadCamp
    {
        /// <summary>Builds the camp with the fire at <paramref name="fire"/> and the tents towards <paramref name="back"/>
        /// (a unit direction on the ground). <paramref name="enemy"/>: dark, worn cloth; else the hoplites' pale linen.</summary>
        public static Transform Build(Vector3 fire, Vector3 back, bool enemy)
        {
            var root = new GameObject(enemy ? "EnemyCamp" : "HopliteCamp").transform;
            root.position = fire;
            var cols = new GameObject("Colliders").transform; // at the origin: the colliders are placed in world space
            fire.y = 0f;
            back.y = 0f;
            back = back.sqrMagnitude > 0.01f ? back.normalized : Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, back);

            Material cloth = enemy ? PS2Materials.Get("camp_tent_dark", PS2Textures.Cloth, new Color(0.42f, 0.33f, 0.26f))
                                   : PS2Materials.Get("pass_tent", PS2Textures.Cloth, new Color(0.82f, 0.76f, 0.62f));
            Material wood = PS2Materials.Get("wood", PS2Textures.Wood, Color.white);
            Material stone = PS2Materials.Get("pass_rock_dark", PS2Textures.Sand, new Color(0.42f, 0.4f, 0.38f));
            Material ember = PS2Materials.Flat(new Color(1f, 0.55f, 0.12f), 0.3f);
            Material flame = PS2Materials.Flat(new Color(1f, 0.78f, 0.3f), 0.2f);

            // the fire: stones, embers, crossed logs, a flame that flickers with its light (the generated model when it is there)
            bool model = ModelProps.Spawn(root, "campfire", fire, 0.75f, Random.Range(0f, 360f)) != null;
            if (!model)
            for (int k = 0; k < 7; k++)
            {
                float a = k / 7f * Mathf.PI * 2f;
                PS2Spawn.Box(root, "FireStone", new Vector3(0.35f, 0.22f, 0.3f), new Vector3(Mathf.Cos(a) * 0.7f, 0.11f, Mathf.Sin(a) * 0.7f), stone, Quaternion.Euler(0, a * Mathf.Rad2Deg, 0));
            }
            if (!model)
            {
                PS2Spawn.Box(root, "Embers", new Vector3(0.8f, 0.1f, 0.8f), Vector3.up * 0.06f, ember);
                PS2Spawn.Box(root, "Log", new Vector3(0.9f, 0.12f, 0.12f), Vector3.up * 0.16f, wood, Quaternion.Euler(0, 30f, 0));
                PS2Spawn.Box(root, "Log", new Vector3(0.9f, 0.12f, 0.12f), Vector3.up * 0.2f, wood, Quaternion.Euler(0, -40f, 0));
            }
            var fl = PS2Spawn.Box(root, "Flame", model ? new Vector3(0.22f, 0.4f, 0.22f) : new Vector3(0.32f, 0.55f, 0.32f), Vector3.up * (model ? 0.55f : 0.48f), flame, Quaternion.Euler(0, 45f, 0));
            var light = new GameObject("CampFire").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.localPosition = Vector3.up * 1f;
            light.type = LightType.Point; light.range = 8f; light.intensity = 1.6f; light.color = new Color(1f, 0.62f, 0.3f); light.shadows = LightShadows.None;
            var flick = root.gameObject.AddComponent<TorchFlicker>();
            flick.Light = light; flick.Flame = fl.transform; flick.BaseIntensity = 1.6f;

            // two logs to sit on, either side of the fire
            foreach (float s in new[] { -1f, 1f })
                PS2Spawn.Box(root, "SeatLog", new Vector3(1.6f, 0.22f, 0.26f), Quaternion.Inverse(root.rotation) * (side * s * 1.9f) + Vector3.up * 0.11f, wood,
                             Quaternion.LookRotation(back));

            // the tents behind, side by side, their doors to the fire
            float yaw = Quaternion.LookRotation(side).eulerAngles.y;
            foreach (float s in new[] { -1f, 1f })
                PassBuilder.Tent(root, cols, fire + back * 4.6f + side * s * 2.3f, cloth, wood, yaw + s * 6f);
            // the camp's gear beside the tents: spears and shields, a stack of supplies, jars
            Vector3 gear = fire + back * 3.2f + side * 4.8f;
            if (ModelProps.Spawn(root, "weapon_rack", gear, 1.8f, yaw + 90f) != null)
                PS2Spawn.BoxCollider(cols, gear + Vector3.up * 0.9f, new Vector3(1.2f, 1.8f, 1.2f));
            Vector3 sup = fire + back * 3f - side * 4.8f;
            if (ModelProps.Spawn(root, "crates_sacks", sup, 1.1f, yaw + 30f) != null)
                PS2Spawn.BoxCollider(cols, sup + Vector3.up * 0.5f, new Vector3(1.3f, 1f, 1.3f));
            ModelProps.Spawn(root, "greek_amphora", fire - back * 1.6f + side * 2.9f, 0.7f, yaw, null, false);
            // the messengers' horse, tethered beyond the supplies
            Vector3 hp = fire + back * 1.5f - side * 7f;
            var horse = ModelProps.Spawn(root, "horse", hp, 2.05f, yaw + 15f, new Color(0.62f, 0.5f, 0.44f));
            AnimalLife.Add(horse, "horse", AnimalLife.Kind.Tethered);
            if (horse != null)
                Gladiator.Combat.HorseRide.Make(horse, PS2Spawn.BoxCollider(cols, hp + Vector3.up * 0.8f, new Vector3(0.7f, 1.6f, 1.9f), Quaternion.Euler(0f, yaw + 15f, 0f)));
            cols.SetParent(root, true);
            return root;
        }
    }
}

using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// Insides: the barracks' two halls (to the north where the soldiers sleep: bunks of two, chests, the shields and spears
    /// on the walls, two long tables; to the south the mess and the armoury: the hearth with its cauldron, the long tables,
    /// the racks of weapons, the armour on its stands, the stores) and the jail (the guards' room by the door, a passage,
    /// cells behind iron bars along the back and the east, the stores and the chains in the west). Each with its own dice.
    /// </summary>
    public static partial class ThebesCity
    {
        static readonly float[] HelmShape = { 0.5f, 0f, 0.56f, 0.4f, 0.45f, 0.85f, 0f, 1f };
        static readonly float[] PotShape = { 0.45f, 0f, 0.8f, 0.3f, 0.85f, 0.75f, 0.75f, 1f };
        static readonly Color Theban = new Color(0.16f, 0.2f, 0.42f);

        /// <summary>A bronze brazier indoors: the model (its own coals and flames) and its light, no flat flames over it.</summary>
        static void IndoorBrazier(Frame f, float x, float z, float range)
        {
            var p = f.Plan(x, z);
            Model("bronze_brazier", p.x, p.y, 1.3f, R(0f, 360f), null, f.Floor);
            var l = new GameObject("Fire").AddComponent<Light>();
            l.transform.SetParent(models, false); l.transform.position = f.At(x, 1.7f, z);
            l.type = LightType.Point; l.range = range; l.intensity = 1.6f; l.color = new Color(1f, 0.62f, 0.3f); l.shadows = LightShadows.None;
            var fk = l.gameObject.AddComponent<TorchFlicker>(); fk.Light = l; fk.BaseIntensity = 1.6f;
            Lights.Add(f.At(x, 0f, z));
        }

        /// <summary>A helmet on a peg: the bowl, the cheek pieces, a crest of red horsehair.</summary>
        static void PegHelmet(Frame f, float x, float y, float z)
        {
            Color b = J(Bronze);
            Lathe(k.Iron, f.At(x, y, z), 0.32f, HelmShape, b);
            foreach (float s in new[] { -1f, 1f }) Box(k.Iron, f.At(x + s * 0.12f, y - 0.06f, z + 0.05f), new Vector3(0.04f, 0.2f, 0.14f), f.Yaw, b * 0.9f);
            Box(k.Cloth, f.At(x, y + 0.38f, z), new Vector3(0.06f, 0.14f, 0.38f), f.Yaw, J(new Color(0.62f, 0.14f, 0.12f)));
            Box(k.Cloth, f.At(x, y + 0.3f, z - 0.2f), new Vector3(0.06f, 0.28f, 0.08f), f.Yaw, J(new Color(0.62f, 0.14f, 0.12f)));
        }

        /// <summary>A hall's shell inside a hollow house: walls round it (the door's gap at dx in the front), the floor, the
        /// painted band, the ceiling on its beams, lights. w, d, h: the house's; t: the walls' thickness.</summary>
        static void HallShell(Frame f, float w, float d, float h, float dx, Color wall, Color floorC, Color dado, Color stripe, float t = 0.35f)
        {
            float x0 = -w * 0.5f, x1 = w * 0.5f, z0 = -d * 0.5f, z1 = d * 0.5f, dw = 0.9f;
            FWall(k.Plaster, f, x0, z0 + t * 0.5f, x1, z0 + t * 0.5f, 0f, h, t, wall);
            FWall(k.Plaster, f, x0 + t * 0.5f, z0, x0 + t * 0.5f, z1, 0f, h, t, wall);
            FWall(k.Plaster, f, x1 - t * 0.5f, z0, x1 - t * 0.5f, z1, 0f, h, t, wall);
            FWall(k.Plaster, f, x0, z1 - t * 0.5f, dx - dw, z1 - t * 0.5f, 0f, h, t, wall);
            FWall(k.Plaster, f, dx + dw, z1 - t * 0.5f, x1, z1 - t * 0.5f, 0f, h, t, wall);
            FWall(k.Plaster, f, dx - dw, z1 - t * 0.5f, dx + dw, z1 - t * 0.5f, 2.5f, h - 2.5f, t, wall);
            // the door's frame, the leaf swung in against the wall
            Box(k.Wood, f.At(dx, 2.45f, z1 - t * 0.5f), new Vector3(2f, 0.16f, t + 0.1f), f.Yaw, J(Timber * 0.85f));
            foreach (float s in new[] { -1f, 1f }) Box(k.Wood, f.At(dx + s * dw, 1.25f, z1 - t * 0.5f), new Vector3(0.14f, 2.5f, t + 0.1f), f.Yaw, J(Timber * 0.85f));
            BoxP(k.Wood, f.At(dx - dw + 0.06f + 0.66f * Mathf.Cos(80f * Mathf.Deg2Rad), 1.2f, z1 - t - 0.66f * Mathf.Sin(80f * Mathf.Deg2Rad)),
                 new Vector3(1.4f, 2.35f, 0.08f), f.Q * Quaternion.Euler(0f, 80f, 0f), J(Door));
            RoomFloor(f, x0 + t, z0 + t, x1 - t, z1 - t, floorC);
            RoomPaint(f, x0 + t, z0 + t, x1 - t, z1 - t, dx - dw, dx + dw, dado, stripe, 2.6f);
            // the ceiling of boards on beams across
            Box(k.Wood, f.At(0f, h - 0.05f, 0f), new Vector3(w - 0.1f, 0.1f, d - 0.1f), f.Yaw, J(Timber * 0.75f));
            for (float x = x0 + 2.5f; x < x1 - 1f; x += 3f) Box(k.Wood, f.At(x, h - 0.25f, 0f), new Vector3(0.24f, 0.3f, d - 2f * t), f.Yaw, J(Timber * 0.7f));
            // torches on the long walls
            for (float x = x0 + 5f; x < x1 - 2f; x += 10f)
                WallTorch(k, f.At(x, 2.1f, z0 + t), f.Yaw);
        }

        /// <summary>A bunk of two beds against the wall at zb (its head there), straw on the boards, a blanket, a chest at its foot.</summary>
        static void Bunk(Frame f, float x, float zb, bool upper, Color blanket)
        {
            Color wood = J(Timber * 0.9f);
            foreach (float sx in new[] { -0.47f, 0.47f }) foreach (float z in new[] { zb + 0.08f, zb + 1.98f })
                    Box(k.Wood, f.At(x + sx, upper ? 0.95f : 0.42f, z), new Vector3(0.09f, upper ? 1.9f : 0.84f, 0.09f), f.Yaw, wood);
            foreach (float y in upper ? new[] { 0.38f, 1.48f } : new[] { 0.38f })
            {
                Box(k.Wood, f.At(x, y, zb + 1.03f), new Vector3(1f, 0.08f, 2f), f.Yaw, wood);
                Box(k.Cloth, f.At(x, y + 0.1f, zb + 1.03f), new Vector3(0.86f, 0.12f, 1.9f), f.Yaw, J(Straw, 0.08f));
                Box(k.Cloth, f.At(x, y + 0.19f, zb + 1.35f), new Vector3(0.88f, 0.05f, 1.15f), f.Yaw + R(-3f, 3f), J(blanket, 0.08f));
                Box(k.Cloth, f.At(x, y + 0.22f, zb + 0.3f), new Vector3(0.6f, 0.1f, 0.3f), f.Yaw, J(new Color(0.85f, 0.8f, 0.68f), 0.06f));
            }
            Col(f.At(x, upper ? 0.95f : 0.4f, zb + 1.03f), new Vector3(1.05f, upper ? 1.9f : 0.8f, 2.05f), f.Yaw);
            // the chest
            Solid(k.Wood, f.At(x, 0.24f, zb + 2.35f), new Vector3(0.82f, 0.48f, 0.46f), f.Yaw, J(Door * 1.2f));
            foreach (float s in new[] { -0.28f, 0.28f }) Box(k.Iron, f.At(x + s, 0.25f, zb + 2.35f), new Vector3(0.05f, 0.5f, 0.48f), f.Yaw, Iron);
        }

        /// <summary>A shield on a wall (into the room along <paramref name="into"/>).</summary>
        static void WallShield(Frame f, float x, float y, float z, float intoYaw, Color field)
            => RoundShield(f.At(x, y, z), f.Q * Quaternion.Euler(0f, intoYaw, 0f), 0.9f, field);

        /// <summary>A spear leaning on a wall at z (into the room toward +z of the hall).</summary>
        static void LeanSpear(Frame f, float x, float z, float lean)
        {
            var q = f.Q * Quaternion.Euler(-lean, 0f, 0f);
            Vector3 foot = f.At(x, 0.02f, z + 0.42f);
            BoxP(k.Wood, foot + q * Vector3.up * 1.35f, new Vector3(0.045f, 2.7f, 0.045f), q, J(Timber * 1.1f));
            BoxP(k.Iron, foot + q * Vector3.up * 2.8f, new Vector3(0.09f, 0.26f, 0.025f), q, J(Bronze));
        }

        /// <summary>The barracks' northern hall: where the soldiers sleep. Its front (and door) faces the yard.</summary>
        static void Dormitory(Frame f, float dx, Color wall)
        {
            const float w = 30f, d = 9f, h = 5f, t = 0.35f;
            Marks["v_dorm_eye"] = f.At(13f, 2.7f, 3.3f); Marks["v_dorm_look"] = f.At(-4f, 0.8f, -2f); // (for the tests' pictures)
            HallShell(f, w, d, h, dx, wall * 1.04f, new Color(0.5f, 0.42f, 0.32f), new Color(0.55f, 0.24f, 0.16f), new Color(0.2f, 0.26f, 0.5f));
            float zb = -d * 0.5f + t + 0.02f;
            Color[] blankets = { Theban, new Color(0.62f, 0.56f, 0.44f), new Color(0.42f, 0.28f, 0.2f), new Color(0.3f, 0.34f, 0.5f) };
            int bunks = 0;
            // bunks along the back wall, their heads to it
            for (float x = -w * 0.5f + t + 0.75f; x < w * 0.5f - 0.8f; x += 1.55f) { Bunk(f, x, zb, true, blankets[bunks % blankets.Length]); bunks++; }
            // above them on the back wall: the shields of the men, a helmet on a peg between
            for (float x = -w * 0.5f + t + 1.5f; x < w * 0.5f - 1f; x += 3.1f)
            {
                WallShield(f, x, 3.35f, zb + 0.05f, 0f, R(0f, 1f) < 0.7f ? Theban : J(Bronze));
                Box(k.Wood, f.At(x + 1.55f, 3.2f, zb + 0.12f), new Vector3(0.06f, 0.06f, 0.22f), f.Yaw, J(Timber));
                PegHelmet(f, x + 1.55f, 3.0f, zb + 0.24f);
            }
            // the ends: spears leaning in a row, a rack, armour
            foreach (float s in new[] { -1f, 1f })
            {
                float xe = s * (w * 0.5f - t - 0.5f);
                for (int i = 0; i < 6; i++)
                {
                    float z = -1.2f + i * 0.45f;
                    var q = f.Q * Quaternion.Euler(0f, 0f, s * 9f);
                    Vector3 foot = f.At(xe, 0.02f, z);
                    BoxP(k.Wood, foot + q * Vector3.up * 1.35f, new Vector3(0.045f, 2.7f, 0.045f), q, J(Timber * 1.1f));
                    BoxP(k.Iron, foot + q * Vector3.up * 2.8f, new Vector3(0.025f, 0.26f, 0.09f), q, J(Bronze));
                }
                Box(k.Wood, f.At(xe - s * 0.15f, 1.6f, 0f), new Vector3(0.08f, 0.08f, 3.2f), f.Yaw, J(Timber * 0.8f)); // (the rail they lean on)
                ArmorStand(f.At(s * (w * 0.5f - 1.4f), 0f, 2.9f), f.Yaw + 180f);
                WallShield(f, s * (w * 0.5f - t - 0.05f), 3.2f, 0.5f, -s * 90f, Theban);
            }
            // two long tables down the middle with their benches; bowls, bread, a jug, dice
            foreach (float x in new[] { -7.5f, 6.5f })
            {
                if (Mathf.Abs(x - dx) < 3.6f) continue;
                YardTable(f.At(x, 0f, 1.05f), 4.2f, 1f);
                foreach (float s in new[] { -1f, 1f }) YardBench(f.At(x, 0f, 1.05f + s * 0.85f), 4f);
                for (int i = 0; i < 5; i++) Lathe(k.Plaster, f.At(x - 1.6f + i * 0.8f + R(-0.1f, 0.1f), 0.76f, 1.05f + R(-0.25f, 0.25f)), 0.1f, BowlShape, J(new Color(0.2f, 0.15f, 0.12f)));
                Lathe(k.Plaster, f.At(x + R(-0.4f, 0.4f), 0.76f, 1.05f), 0.36f, JugShape, J(JugClay));
                Box(k.Cloth, f.At(x - 0.9f, 0.8f, 1.2f), new Vector3(0.3f, 0.08f, 0.2f), f.Yaw + 20f, J(new Color(0.76f, 0.56f, 0.3f)));
                Box(k.Plaster, f.At(x + 1.2f, 0.79f, 0.9f), new Vector3(0.05f, 0.05f, 0.05f), f.Yaw + 30f, new Color(0.9f, 0.88f, 0.8f));
                Box(k.Plaster, f.At(x + 1.3f, 0.79f, 0.95f), new Vector3(0.05f, 0.05f, 0.05f), f.Yaw + 10f, new Color(0.9f, 0.88f, 0.8f));
            }
            // braziers between, by the front wall: barrels of water, a rack of cloaks
            foreach (float x in new[] { -1f, -12.5f, 12f })
            {
                if (Mathf.Abs(x - dx) < 2f) continue;
                IndoorBrazier(f, x, 1.05f, 9f);
            }
            for (float x = -w * 0.5f + 2.2f; x < w * 0.5f - 2f; x += 3.4f)
            {
                if (Mathf.Abs(x - dx) < 2.2f) continue;
                float r = R(0f, 1f);
                if (r < 0.35f) Barrel(f.At(x, 0f, d * 0.5f - t - 0.5f), 0.95f);
                else if (r < 0.65f)
                {
                    // pegs on the front wall with cloaks hanging
                    for (int i = 0; i < 3; i++)
                    {
                        Box(k.Wood, f.At(x - 0.5f + i * 0.5f, 1.9f, d * 0.5f - t - 0.1f), new Vector3(0.05f, 0.05f, 0.2f), f.Yaw, J(Timber));
                        Box(k.Cloth, f.At(x - 0.5f + i * 0.5f, 1.45f, d * 0.5f - t - 0.12f), new Vector3(0.42f, 0.9f, 0.08f), f.Yaw, J(i % 2 == 0 ? new Color(0.55f, 0.18f, 0.14f) : Theban, 0.08f));
                    }
                }
                else Crate(f.At(x, 0f, d * 0.5f - t - 0.45f), 0.75f, f.Yaw + R(-8f, 8f));
            }
        }

        /// <summary>The barracks' southern hall: the mess (the hearth and its cauldron, the long tables) and the armoury at its
        /// two ends (racks of weapons, armour on its stands, shields along a rail).</summary>
        static void MessHall(Frame f, float dx, Color wall)
        {
            const float w = 30f, d = 9f, h = 5f, t = 0.35f;
            Marks["v_mess_eye"] = f.At(-13f, 2.7f, 3.3f); Marks["v_mess_look"] = f.At(4f, 0.8f, -2f);
            HallShell(f, w, d, h, dx, wall * 1.04f, new Color(0.56f, 0.52f, 0.46f), new Color(0.48f, 0.3f, 0.2f), new Color(0f, 0f, 0f, 0f));
            float zb = -d * 0.5f + t;
            // the hearth against the back wall: stone, its fire, the cauldron hung over it, the hood and its chimney
            float hx = Mathf.Abs(dx) < 4f ? 6f : 0f;
            Solid(k.Stone, f.At(hx, 0.3f, zb + 0.8f), new Vector3(2.8f, 0.6f, 1.6f), f.Yaw, J(WallStone * 0.75f));
            FFire(f, hx, zb + 0.8f, f.Floor + 0.6f, 12f);
            Lathe(k.Iron, f.At(hx, 1.05f, zb + 0.8f), 0.55f, PotShape, Iron * 1.1f);
            foreach (float s in new[] { -1f, 1f }) Box(k.Iron, f.At(hx + s * 0.9f, 1.25f, zb + 0.8f), new Vector3(0.05f, 1.3f, 0.05f), f.Yaw, Iron);
            Box(k.Iron, f.At(hx, 1.9f, zb + 0.8f), new Vector3(1.85f, 0.05f, 0.05f), f.Yaw, Iron);
            Box(k.Stone, f.At(hx, 3.1f, zb + 0.6f), new Vector3(2.6f, 1f, 1.2f), f.Yaw, J(WallStone * 0.6f));
            Box(k.Stone, f.At(hx, 4.1f, zb + 0.45f), new Vector3(1f, 1f, 0.9f), f.Yaw, J(WallStone * 0.6f));
            // either side of it: shelves of pots and jugs, sacks, amphorae, firewood
            foreach (float s in new[] { -1f, 1f })
            {
                JugShelf(f, hx + s * 3.2f, zb, 2.6f, 1.7f);
                JugShelf(f, hx + s * 3.2f, zb, 2.6f, 2.4f);
                for (int i = 0; i < 3; i++) Sack(f.At(hx + s * (2.2f + i * 0.7f), 0f, zb + 0.4f), R(0.55f, 0.75f));
                for (int i = 0; i < 3; i++) Log(f.At(hx + s * 1.9f, 0.12f + i * 0.2f, zb + 1.9f + (i % 2) * 0.1f), f.Q * Quaternion.Euler(0f, 90f, 0f), 0.9f, 0.09f);
            }
            for (int i = 0; i < 4; i++) Amphora(f.At(hx - 5.2f - i * 0.6f, 0f, zb + 0.4f), 1f, J(JugClay));
            // the long tables of the mess, the benches
            int seat = 0;
            foreach (float x in new[] { -4f, 4f })
                foreach (float z in new[] { -0.2f, 2.4f })
                {
                    float tx = hx + x;
                    if (Mathf.Abs(tx - dx) < 3.2f && z > 1f) continue;
                    YardTable(f.At(tx, 0f, z), 3.4f, 0.95f);
                    foreach (float s in new[] { -1f, 1f }) YardBench(f.At(tx, 0f, z + s * 0.8f), 3.2f);
                    for (int i = 0; i < 4; i++) Lathe(k.Plaster, f.At(tx - 1.2f + i * 0.8f, 0.76f, z + R(-0.2f, 0.2f)), 0.1f, BowlShape, J(new Color(0.55f, 0.32f, 0.2f)));
                    Box(k.Cloth, f.At(tx + R(-0.8f, 0.8f), 0.8f, z), new Vector3(0.34f, 0.08f, 0.22f), f.Yaw + R(0f, 40f), J(new Color(0.76f, 0.56f, 0.3f)));
                    seat++;
                }
            // the armoury at the two ends: racks, armour on stands, shields on a rail, a chest of swords
            foreach (float s in new[] { -1f, 1f })
            {
                float xe = s * (w * 0.5f - t);
                FModel(f, "weapon_rack", xe - s * 0.45f, -1.6f, 2f, -s * 90f);
                FModel(f, "weapon_rack", xe - s * 0.45f, 1.2f, 2f, -s * 90f);
                for (int i = 0; i < 3; i++) ArmorStand(f.At(xe - s * (2.2f + i * 1.1f), 0f, zb + 0.6f), f.Yaw);
                // the shields on a rail along the back wall
                Box(k.Wood, f.At(xe - s * 3.2f, 0.9f, zb + 1.6f), new Vector3(3.6f, 0.08f, 0.08f), f.Yaw, J(Timber));
                foreach (float r in new[] { -1.6f, 1.6f }) Solid(k.Wood, f.At(xe - s * 3.2f + r, 0.45f, zb + 1.6f), new Vector3(0.1f, 0.9f, 0.1f), f.Yaw, J(Timber));
                for (int i = 0; i < 5; i++)
                    RoundShield(f.At(xe - s * 3.2f - 1.3f + i * 0.65f, 0.48f, zb + 1.75f + i * 0.04f), f.Q * Quaternion.Euler(-14f, 0f, 0f), 0.85f, i % 2 == 0 ? Theban : J(Bronze));
                // a chest of swords, open, the blades in it
                Solid(k.Wood, f.At(xe - s * 1.6f, 0.28f, 2.9f), new Vector3(1.2f, 0.56f, 0.6f), f.Yaw, J(Door * 1.2f));
                for (int i = 0; i < 4; i++) BoxP(k.Iron, f.At(xe - s * 1.6f - 0.4f + i * 0.27f, 0.62f, 2.9f), new Vector3(0.05f, 0.04f, 0.75f), f.Q * Quaternion.Euler(-12f, 0f, 0f), J(new Color(0.62f, 0.6f, 0.56f)));
                Box(k.Wood, f.At(xe - s * 1.6f, 0.75f, 2.6f), new Vector3(1.2f, 0.5f, 0.05f), f.Yaw, J(Door * 1.1f));
                WallShield(f, xe - s * 0.05f, 3.2f, 0f, -s * 90f, Theban);
            }
            // by the front wall: water, barrels, a brazier
            foreach (float x in new[] { -10f, 10f })
            {
                if (Mathf.Abs(x - dx) < 2.2f) continue;
                Barrel(f.At(x, 0f, d * 0.5f - t - 0.5f), 1f);
                Barrel(f.At(x + 0.8f, 0f, d * 0.5f - t - 0.5f), 0.9f);
            }
        }

        /// <summary>The jail inside: the guards' room by the door, the passage, cells behind bars along the back and in the east,
        /// the stores and the chains in the west. The frame faces the door (+z, the yard), its floor <paramref name="f"/>.</summary>
        static void JailInside(Frame f, float w, float d, float h, float t, Color stone)
        {
            float x0 = -w * 0.5f + t, x1 = w * 0.5f - t, z0 = -d * 0.5f + t, z1 = d * 0.5f - t;
            Color floorC = new Color(0.36f, 0.34f, 0.31f), bars = Iron * 1.1f;
            Marks["v_jail_eye"] = f.At(0f, 2.6f, 7.6f); Marks["v_jail_look"] = f.At(0f, 1f, -1f);
            Marks["v_jail2_eye"] = f.At(17f, 2.4f, -1.5f); Marks["v_jail2_look"] = f.At(-8f, 1f, -5f);
            {
                // chapter II: the Phocian in the sixth cell of the back row; his bars from the passage
                float cw = (x1 - x0) / 9f, cx = x0 + 5.5f * cw;
                Marks["jail_prisoner"] = f.At(cx, 0.05f, z0 + 1.8f); Faces["jail_prisoner"] = f.Q * Vector3.forward;
                Marks["jail_bars"] = f.At(cx, 0.05f, z0 + 5.5f);
            }
            RoomFloor(f, x0, z0, x1, z1, floorC);
            // the walls' grime low down, the ceiling's beams
            void Grime(float xa, float za, float xb, float zb)
            {
                bool ax = Mathf.Abs(xb - xa) > Mathf.Abs(zb - za);
                float len = Mathf.Max(Mathf.Abs(xb - xa), Mathf.Abs(zb - za));
                Box(k.Stone, f.At((xa + xb) * 0.5f, 0.6f, (za + zb) * 0.5f), ax ? new Vector3(len, 1.1f, 0.02f) : new Vector3(0.02f, 1.1f, len), f.Yaw, stone * 0.62f);
            }
            Grime(x0, z0 + 0.012f, x1, z0 + 0.012f); Grime(x0 + 0.012f, z0, x0 + 0.012f, z1); Grime(x1 - 0.012f, z0, x1 - 0.012f, z1);
            Grime(x0, z1 - 0.012f, -1.2f, z1 - 0.012f); Grime(1.2f, z1 - 0.012f, x1, z1 - 0.012f);
            for (float x = x0 + 2f; x < x1; x += 3.2f) Box(k.Wood, f.At(x, h - 0.3f, 0f), new Vector3(0.3f, 0.35f, d - 2f * t), f.Yaw, J(Timber * 0.55f));
            // the high windows in the front wall (seen from in: their bars against the light)
            for (int i = 0; i < 8; i++)
            {
                float wx = 17f - i * 4.8f; // (the frame turned: the outside's windows mirrored)
                if (Mathf.Abs(wx) < 1.5f) continue;
                Box(k.Dark, f.At(wx, 5f, z1 - 0.01f), new Vector3(0.7f, 0.9f, 0.02f), f.Yaw, new Color(0.62f, 0.6f, 0.52f));
                for (int b = -1; b <= 1; b++) Box(k.Iron, f.At(wx + b * 0.2f, 5f, z1 - 0.04f), new Vector3(0.05f, 0.9f, 0.05f), f.Yaw, Iron);
            }

            // a row of cells: from xa to xb along the wall at zw, their bars at zf (the passage on the other side)
            int cells = 0;
            void Cells(float xa, float xb, float zw, float zf, int n, int openOne)
            {
                float cw = (xb - xa) / n, hh = 3.1f, sgn = Mathf.Sign(zf - zw);
                for (int i = 0; i <= n; i++)
                {
                    float xw = xa + i * cw;
                    if ((i == 0 && Mathf.Abs(xa - x0) < 0.1f) || (i == n && Mathf.Abs(xb - x1) < 0.1f)) continue; // (the outer wall is there)
                    FWall(k.Stone, f, xw, zw, xw, zf, 0f, hh, 0.35f, J(stone * 0.9f));
                }
                for (int i = 0; i < n; i++)
                {
                    float cx = xa + (i + 0.5f) * cw, dxL = cx + cw * 0.5f - 0.65f; // (the door at the cell's end)
                    // bars from wall to wall, a door of bars in them
                    for (float x = xa + i * cw + 0.25f; x < xa + (i + 1) * cw - 0.15f; x += 0.2f)
                    {
                        bool inDoor = Mathf.Abs(x - dxL) < 0.45f;
                        if (inDoor && i == openOne) continue;
                        Box(k.Iron, f.At(x, hh * 0.5f, zf), new Vector3(0.045f, hh, 0.045f), f.Yaw, bars);
                    }
                    foreach (float y in new[] { 0.15f, 1.6f, hh - 0.1f })
                    {
                        if (i != openOne || y > 2f) { Box(k.Iron, f.At(cx, y, zf), new Vector3(cw - 0.3f, 0.06f, 0.07f), f.Yaw, bars); continue; }
                        // (the open cell: the rails stop at its doorway, one walks in under the top one)
                        float ra = xa + i * cw + 0.15f, rb = dxL - 0.47f;
                        Box(k.Iron, f.At((ra + rb) * 0.5f, y, zf), new Vector3(rb - ra, 0.06f, 0.07f), f.Yaw, bars);
                        float rc = dxL + 0.47f, rd = xa + (i + 1) * cw - 0.15f;
                        if (rd - rc > 0.05f) Box(k.Iron, f.At((rc + rd) * 0.5f, y, zf), new Vector3(rd - rc, 0.06f, 0.07f), f.Yaw, bars);
                    }
                    if (i == openOne)
                    {
                        // its door swung out into the passage
                        var q = f.Q * Quaternion.Euler(0f, sgn > 0f ? -70f : 70f, 0f);
                        Vector3 hinge = f.At(dxL - 0.45f, 0f, zf);
                        for (int b = 0; b < 5; b++) BoxP(k.Iron, hinge + q * new Vector3(0.1f + b * 0.18f, hh * 0.45f, 0f), new Vector3(0.045f, hh * 0.9f, 0.045f), q, bars);
                        foreach (float y in new[] { 0.2f, 1.5f, hh * 0.88f }) BoxP(k.Iron, hinge + q * new Vector3(0.45f, y, 0f), new Vector3(0.9f, 0.06f, 0.06f), q, bars);
                        Col(f.At(cx - 0.5f, hh * 0.5f, zf), new Vector3(cw - 1f, hh, 0.12f), f.Yaw);
                    }
                    else Col(f.At(cx, hh * 0.5f, zf), new Vector3(cw - 0.3f, hh, 0.12f), f.Yaw);
                    // the lock: a plate and a hasp
                    Box(k.Iron, f.At(dxL + 0.4f, 1.1f, zf + sgn * 0.05f), new Vector3(0.16f, 0.22f, 0.05f), f.Yaw, Iron);
                    // inside: straw to sleep on, a bucket, a chain from the wall, a jug, a blanket sometimes
                    float zin = zw + sgn * 0.9f;
                    Box(k.Cloth, f.At(cx - cw * 0.18f, 0.08f, zin), new Vector3(cw * 0.5f, 0.1f, 1.5f), f.Yaw + R(-6f, 6f), J(Straw * 0.85f, 0.08f));
                    if (R(0f, 1f) < 0.5f) Box(k.Cloth, f.At(cx - cw * 0.18f, 0.15f, zin + sgn * 0.2f), new Vector3(cw * 0.35f, 0.04f, 0.9f), f.Yaw + R(-10f, 10f), J(new Color(0.42f, 0.34f, 0.26f), 0.08f));
                    Lathe(k.Wood, f.At(cx + cw * 0.28f, 0f, zw + sgn * 0.45f), 0.38f, new[] { 0.55f, 0f, 0.62f, 1f }, J(Timber * 0.8f));
                    if (R(0f, 1f) < 0.6f) Lathe(k.Plaster, f.At(cx + cw * 0.1f, 0f, zw + sgn * 0.35f), 0.32f, JugShape, J(JugDark));
                    // the chain: a ring in the wall, links down to a shackle on the floor
                    Vector3 ring = f.At(cx + cw * 0.05f, 1.3f, zw + sgn * 0.06f), end = f.At(cx + cw * 0.15f, 0.04f, zw + sgn * 0.7f);
                    Box(k.Iron, ring, new Vector3(0.12f, 0.12f, 0.06f), f.Yaw, Iron);
                    for (int l = 0; l < 7; l++)
                    {
                        float u = (l + 0.5f) / 7f;
                        Vector3 p = Vector3.Lerp(ring, end, u) + Vector3.down * Mathf.Sin(u * Mathf.PI) * 0.25f;
                        Box(k.Iron, p, new Vector3(0.05f, 0.05f, 0.1f), f.Yaw + l * 90f, Iron);
                    }
                    Box(k.Iron, end, new Vector3(0.2f, 0.06f, 0.2f), f.Yaw, Iron);
                    cells++;
                }
            }
            // the back row: nine cells from wall to wall (the passage before them)
            Cells(x0, x1, z0, z0 + 4.6f, 9, 3);
            // the east (local +x... the side away from the stores): three cells against the front wall
            Cells(5.5f, x1, z1, z1 - 4.2f, 3, -1);
            // the guards' room by the door: a table and stools, the keys on the wall, a rack of spears, a brazier
            {
                YardTable(f.At(-2.6f, 0f, z1 - 2.4f), 2f, 0.9f);
                foreach (float s in new[] { -1f, 1f }) Solid(k.Wood, f.At(-2.6f + s * 0.6f, 0.22f, z1 - 3.25f), new Vector3(0.4f, 0.44f, 0.4f), f.Yaw, J(Timber));
                Lathe(k.Plaster, f.At(-2.9f, 0.76f, z1 - 2.4f), 0.34f, JugShape, J(JugClay));
                Lathe(k.Plaster, f.At(-2.3f, 0.76f, z1 - 2.3f), 0.1f, CupShape, J(JugDark));
                Box(k.Cloth, f.At(-2.1f, 0.78f, z1 - 2.55f), new Vector3(0.3f, 0.02f, 0.22f), f.Yaw + 12f, new Color(0.86f, 0.8f, 0.64f)); // (a tablet: the names)
                // the keys on a board by the door
                Box(k.Wood, f.At(-4.3f, 1.8f, z1 - 0.03f), new Vector3(0.9f, 0.3f, 0.05f), f.Yaw, J(Timber)); // (past the door's leaf)
                for (int i = 0; i < 4; i++)
                {
                    Box(k.Iron, f.At(-4.6f + i * 0.2f, 1.62f, z1 - 0.07f), new Vector3(0.03f, 0.22f, 0.02f), f.Yaw, Iron * 1.6f);
                    Box(k.Iron, f.At(-4.6f + i * 0.2f, 1.72f, z1 - 0.07f), new Vector3(0.08f, 0.08f, 0.02f), f.Yaw, Iron * 1.6f);
                }
                for (int i = 0; i < 4; i++)
                {
                    var q = f.Q * Quaternion.Euler(-8f, 0f, 0f);
                    Vector3 foot = f.At(2.2f + i * 0.4f, 0.02f, z1 - 0.45f);
                    BoxP(k.Wood, foot + q * Vector3.up * 1.3f, new Vector3(0.045f, 2.6f, 0.045f), q, J(Timber * 1.1f));
                    BoxP(k.Iron, foot + q * Vector3.up * 2.7f, new Vector3(0.09f, 0.26f, 0.025f), q, J(Bronze));
                }
                IndoorBrazier(f, 0f, z1 - 5.2f, 12f);
            }
            // the west: the stores (barrels, sacks, a chest of what was taken from the prisoners, a rack of their weapons),
            // the stocks, chains hung on the wall
            {
                float xs = x0 + 1f;
                for (int i = 0; i < 4; i++) Barrel(f.At(xs + i * 0.95f, 0f, z1 - 0.6f), R(0.85f, 1f));
                for (int i = 0; i < 3; i++) Sack(f.At(xs + 0.4f + i * 0.7f, 0f, z1 - 1.5f), R(0.5f, 0.7f));
                Solid(k.Wood, f.At(xs + 5f, 0.3f, z1 - 0.6f), new Vector3(1.4f, 0.6f, 0.7f), f.Yaw, J(Door * 1.2f));
                foreach (float s in new[] { -0.5f, 0.5f }) Box(k.Iron, f.At(xs + 5f + s, 0.31f, z1 - 0.6f), new Vector3(0.06f, 0.62f, 0.72f), f.Yaw, Iron);
                FModel(f, "weapon_rack", xs + 7.5f, z1 - 0.7f, 2f, 0f);
                // the stocks: two posts, a board with three holes
                float sx = xs + 3.5f, sz = z1 - 4.3f;
                foreach (float s in new[] { -0.9f, 0.9f }) Solid(k.Wood, f.At(sx + s, 0.55f, sz), new Vector3(0.14f, 1.1f, 0.14f), f.Yaw, J(Timber * 0.8f));
                Box(k.Wood, f.At(sx, 0.62f, sz), new Vector3(1.9f, 0.3f, 0.1f), f.Yaw, J(Timber * 0.9f));
                for (int i = -1; i <= 1; i++) Box(k.Dark, f.At(sx + i * 0.55f, 0.62f, sz + 0.06f), new Vector3(0.14f, 0.14f, 0.02f), f.Yaw, Hole);
                // chains and shackles hung along the west wall
                for (int i = 0; i < 5; i++)
                {
                    float z = -1.5f + i * 0.8f;
                    Box(k.Wood, f.At(x0 + 0.08f, 2.2f, z), new Vector3(0.18f, 0.06f, 0.06f), f.Yaw, J(Timber));
                    for (int l = 0; l < 6; l++) Box(k.Iron, f.At(x0 + 0.12f, 2.1f - l * 0.12f, z), new Vector3(0.05f, 0.1f, 0.05f), f.Yaw + l * 90f, Iron);
                    Box(k.Iron, f.At(x0 + 0.12f, 1.35f, z), new Vector3(0.06f, 0.06f, 0.18f), f.Yaw, Iron);
                }
            }
            // torches along the passage (on the cells' walls) and in the east
            for (int i = 1; i < 9; i += 2) WallTorch(k, f.At(x0 + i * (x1 - x0) / 9f, 2.2f, z0 + 4.6f + 0.17f), f.Yaw); // (on the ends of the cells' walls)
            WallTorch(k, f.At(x1, 2.2f, -1f), f.Yaw - 90f);
            WallTorch(k, f.At(x0, 2.2f, 2.6f), f.Yaw + 90f);
            Debug.Log($"[TEB] the jail inside: {cells} cells");
        }
    }
}

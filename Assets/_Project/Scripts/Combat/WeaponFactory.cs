using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Combat
{
    /// <summary>
    /// Builds the low-poly weapons (boxes). The grip is at the origin and the blade/head points along local +Z.
    /// Spears and tridents are held a third of the way up the haft. The bow's limbs run along local Y and an arrow
    /// leaves it along +Z.
    /// </summary>
    public static class WeaponFactory
    {
        public static Weapon Create(WeaponStats stats)
        {
            var root = new GameObject("Weapon_" + stats.Name);
            var metal = PS2Materials.Get("metal_" + ColorUtility.ToHtmlStringRGB(stats.Tint), PS2Textures.Metal, stats.Tint);
            var edgeM = PS2Materials.Get("metal_edge_" + ColorUtility.ToHtmlStringRGB(stats.Tint), PS2Textures.Metal, Color.Lerp(stats.Tint, Color.white, 0.45f)); // (a honed edge, brighter)
            var dark = PS2Materials.Get("metal_dark", PS2Textures.Metal, new Color(0.45f, 0.45f, 0.5f));
            var wood = PS2Materials.Get("wood", PS2Textures.Wood, Color.white);
            var leather = PS2Materials.Get("leather", PS2Textures.Leather, Color.white);
            var brass = PS2Materials.Get("brass", PS2Textures.Metal, new Color(1f, 0.78f, 0.35f));

            float L = stats.Length;
            float zMin = -0.15f, zMax = L;
            if (stats.Id == "rudis")
            {
                // Training sword: all wood, darker grip.
                metal = PS2Materials.Get("rudis_wood", PS2Textures.Wood, new Color(0.95f, 0.85f, 0.7f));
                brass = PS2Materials.Get("rudis_dark", PS2Textures.Wood, new Color(0.6f, 0.45f, 0.3f));
            }
            if (stats.Id == "tridente_poseidon") PoseidonTrident(root, L, out zMin, out zMax);
            else switch (stats.Shape)
            {
                case WeaponShape.Sword:
                    Part(root, "Grip", new Vector3(0.05f, 0.05f, 0.2f), new Vector3(0, 0, 0.0f), leather);
                    Part(root, "Pommel", new Vector3(0.08f, 0.08f, 0.06f), new Vector3(0, 0, -0.12f), brass);
                    Part(root, "Guard", new Vector3(0.22f, 0.05f, 0.05f), new Vector3(0, 0, 0.12f), brass);
                    Part(root, "Blade", new Vector3(0.08f, 0.02f, L), new Vector3(0, 0, 0.145f + L * 0.5f), metal);
                    Part(root, "Tip", new Vector3(0.05f, 0.02f, 0.08f), new Vector3(0, 0, 0.145f + L + 0.03f), metal);
                    zMax = L + 0.2f;
                    break;
                case WeaponShape.Greatsword:
                    Part(root, "Grip", new Vector3(0.055f, 0.055f, 0.42f), new Vector3(0, 0, -0.1f), leather);
                    Part(root, "Pommel", new Vector3(0.1f, 0.1f, 0.08f), new Vector3(0, 0, -0.34f), brass);
                    Part(root, "Guard", new Vector3(0.38f, 0.06f, 0.06f), new Vector3(0, 0, 0.14f), dark);
                    Part(root, "Blade", new Vector3(0.1f, 0.025f, L), new Vector3(0, 0, 0.17f + L * 0.5f), metal);
                    Part(root, "Fuller", new Vector3(0.03f, 0.03f, L * 0.7f), new Vector3(0, 0, 0.17f + L * 0.38f), dark);
                    Part(root, "Tip", new Vector3(0.06f, 0.025f, 0.1f), new Vector3(0, 0, 0.17f + L + 0.04f), metal);
                    zMin = -0.38f; zMax = L + 0.25f;
                    break;
                case WeaponShape.Dagger:
                    Part(root, "Grip", new Vector3(0.045f, 0.045f, 0.13f), new Vector3(0, 0, -0.01f), leather);
                    Part(root, "Pommel", new Vector3(0.07f, 0.07f, 0.04f), new Vector3(0, 0, -0.09f), brass);
                    Part(root, "Guard", new Vector3(0.12f, 0.04f, 0.035f), new Vector3(0, 0, 0.07f), brass);
                    Part(root, "Blade", new Vector3(0.06f, 0.018f, L), new Vector3(0, 0, 0.09f + L * 0.5f), metal);
                    Part(root, "Tip", new Vector3(0.03f, 0.018f, 0.05f), new Vector3(0, 0, 0.09f + L + 0.02f), metal);
                    zMin = -0.1f; zMax = L + 0.12f;
                    break;
                case WeaponShape.Axe:
                {
                    Part(root, "Haft", new Vector3(0.05f, 0.05f, L + 0.25f), new Vector3(0, 0, (L + 0.25f) * 0.5f - 0.15f), wood);
                    // a real axe head: the eye round the haft, a narrow neck, the blade flaring to a wide curved edge that
                    // hangs down towards the hand (bearded); the woodcutter's a thick wedge, the bandit's small and crude
                    bool wood2 = stats.Id == "hacha_lena", crude = stats.Id == "hacha_bandido";
                    var head = Group(root, "Head");
                    AxeBlade(head, 1f, L - 0.06f, crude ? 0.15f : 0.21f, 0.06f, wood2 ? 0.15f : crude ? 0.14f : 0.22f, wood2 ? 0.02f : 0.06f, wood2 ? 0.05f : 0.032f, metal, edgeM, dark);
                    Part(head, "Poll", new Vector3(wood2 ? 0.07f : 0.055f, wood2 ? 0.07f : 0.05f, 0.07f), new Vector3(0, -0.05f, L - 0.06f), dark); // the back of the eye
                    break;
                }
                case WeaponShape.GreatAxe:
                {
                    Part(root, "Haft", new Vector3(0.06f, 0.06f, L + 0.5f), new Vector3(0, 0, (L + 0.5f) * 0.5f - 0.45f), wood);
                    Part(root, "Wrap", new Vector3(0.07f, 0.07f, 0.3f), new Vector3(0, 0, -0.2f), leather);
                    Part(root, "Ring", new Vector3(0.075f, 0.075f, 0.04f), new Vector3(0, 0, L - 0.28f), dark);
                    // a great crescent: the edge as long as a forearm, both horns swept up and down; a hammer behind
                    var headA = Group(root, "HeadA");
                    AxeBlade(headA, 1f, L - 0.08f, 0.3f, 0.08f, 0.46f, 0f, 0.04f, metal, edgeM, dark);
                    var headB = Group(root, "HeadB");
                    Part(headB, "Poll", new Vector3(0.07f, 0.11f, 0.09f), new Vector3(0, -0.08f, L - 0.08f), dark);
                    Part(root, "Spike", new Vector3(0.04f, 0.04f, 0.18f), new Vector3(0, 0, L + 0.12f), dark);
                    zMin = -0.45f; zMax = L + 0.22f;
                    break;
                }
                case WeaponShape.Club: // rudis / old club
                    Part(root, "Haft", new Vector3(0.06f, 0.06f, L), new Vector3(0, 0, L * 0.5f - 0.15f), wood);
                    Part(root, "Head", new Vector3(0.17f, 0.17f, 0.26f), new Vector3(0, 0, L - 0.12f), wood);
                    Part(root, "Band", new Vector3(0.19f, 0.19f, 0.05f), new Vector3(0, 0, L - 0.22f), brass);
                    break;
                case WeaponShape.Mace:
                    Part(root, "Haft", new Vector3(0.05f, 0.05f, L), new Vector3(0, 0, L * 0.5f - 0.15f), dark);
                    Part(root, "Wrap", new Vector3(0.06f, 0.06f, 0.16f), new Vector3(0, 0, -0.04f), leather);
                    Part(root, "Head", new Vector3(0.13f, 0.13f, 0.2f), new Vector3(0, 0, L - 0.08f), metal);
                    Part(root, "FlangeX", new Vector3(0.24f, 0.04f, 0.16f), new Vector3(0, 0, L - 0.08f), metal);
                    Part(root, "FlangeY", new Vector3(0.04f, 0.24f, 0.16f), new Vector3(0, 0, L - 0.08f), metal);
                    Part(root, "Cap", new Vector3(0.06f, 0.06f, 0.06f), new Vector3(0, 0, L + 0.04f), metal);
                    zMax = L + 0.08f;
                    break;
                case WeaponShape.Maul:
                    Part(root, "Haft", new Vector3(0.065f, 0.065f, L + 0.45f), new Vector3(0, 0, (L + 0.45f) * 0.5f - 0.45f), wood);
                    Part(root, "Wrap", new Vector3(0.075f, 0.075f, 0.32f), new Vector3(0, 0, -0.22f), leather);
                    Part(root, "Head", new Vector3(0.22f, 0.22f, 0.4f), new Vector3(0, 0, L - 0.05f), metal);
                    Part(root, "BandA", new Vector3(0.25f, 0.25f, 0.05f), new Vector3(0, 0, L - 0.2f), dark);
                    Part(root, "BandB", new Vector3(0.25f, 0.25f, 0.05f), new Vector3(0, 0, L + 0.1f), dark);
                    zMin = -0.45f; zMax = L + 0.18f;
                    break;
                case WeaponShape.Spear:
                case WeaponShape.Trident:
                {
                    float back = L * 0.32f;
                    Part(root, "Haft", new Vector3(0.045f, 0.045f, L), new Vector3(0, 0, L * 0.5f - back), wood);
                    Part(root, "Butt", new Vector3(0.06f, 0.06f, 0.06f), new Vector3(0, 0, -back), dark);
                    float tip = L - back;
                    if (stats.Shape == WeaponShape.Spear)
                    {
                        Part(root, "Socket", new Vector3(0.06f, 0.06f, 0.1f), new Vector3(0, 0, tip + 0.02f), dark);
                        Part(root, "Blade", new Vector3(0.09f, 0.02f, 0.26f), new Vector3(0, 0, tip + 0.18f), metal);
                        Part(root, "Point", new Vector3(0.04f, 0.02f, 0.08f), new Vector3(0, 0, tip + 0.34f), metal);
                        zMax = tip + 0.38f;
                    }
                    else
                    {
                        Part(root, "Bar", new Vector3(0.3f, 0.035f, 0.04f), new Vector3(0, 0, tip + 0.02f), metal);
                        for (int k = -1; k <= 1; k++)
                        {
                            Part(root, "Prong" + k, new Vector3(0.03f, 0.03f, 0.3f), new Vector3(k * 0.13f, 0, tip + 0.17f), metal);
                            Part(root, "Barb" + k, new Vector3(0.05f, 0.025f, 0.05f), new Vector3(k * 0.13f, 0, tip + 0.31f), metal);
                        }
                        zMax = tip + 0.36f;
                    }
                    zMin = -back - 0.05f;
                    break;
                }
                case WeaponShape.Bow:
                {
                    // Recurve made of short boxes along an arc in the Y-Z plane (belly towards -Z, the archer).
                    const int seg = 7;
                    float half = L * 0.5f;
                    for (int i = -seg; i < seg; i++)
                    {
                        float a0 = i / (float)seg, a1 = (i + 1) / (float)seg;
                        Vector3 p0 = BowPoint(a0, half), p1 = BowPoint(a1, half);
                        var part = Part(root, "Limb" + i, new Vector3(0.035f, (p1 - p0).magnitude + 0.01f, 0.04f), Vector3.zero, i == -1 || i == 0 ? leather : wood);
                        part.transform.localPosition = (p0 + p1) * 0.5f;
                        part.transform.localRotation = Quaternion.FromToRotation(Vector3.up, p1 - p0);
                    }
                    Vector3 top = BowPoint(1f, half), bottom = BowPoint(-1f, half);
                    var str = Part(root, "String", new Vector3(0.008f, (top - bottom).magnitude, 0.008f), Vector3.zero,
                        PS2Materials.Get("string", PS2Textures.White, new Color(0.9f, 0.88f, 0.8f)));
                    str.transform.localPosition = (top + bottom) * 0.5f;
                    var nock = new GameObject("Nock").transform; // where a drawn arrow sits
                    nock.SetParent(root.transform, false);
                    nock.localPosition = new Vector3(0, 0, -0.21f);
                    zMin = -0.15f; zMax = 0.25f;
                    break;
                }
            }

            // what makes the campaign's enemy arms their own
            var gold = PS2Materials.Get("brass", PS2Textures.Metal, new Color(1f, 0.78f, 0.35f));
            switch (stats.Id)
            {
                case "akinakes": case "akinakes_arsames": // the heart-shaped golden guard and a flat pommel bar
                    Part(root, "Heart", new Vector3(0.16f, 0.06f, 0.1f), new Vector3(0, 0, 0.1f), gold);
                    Part(root, "Bar", new Vector3(0.16f, 0.05f, 0.04f), new Vector3(0, 0, -0.13f), gold);
                    break;
                case "lanza_persa": // the bronze apple at the butt (the Immortals' spears)
                    Part(root, "Apple", new Vector3(0.11f, 0.11f, 0.11f), new Vector3(0, 0, -L * 0.32f - 0.04f), gold);
                    break;
                case "daga_persa":
                    Part(root, "Hilt", new Vector3(0.09f, 0.05f, 0.05f), new Vector3(0, 0, -0.09f), gold);
                    break;
                case "garrote": // nails driven through the head
                    for (int k = 0; k < 4; k++) Part(root, "Nail" + k, new Vector3(k % 2 == 0 ? 0.26f : 0.03f, k % 2 == 0 ? 0.03f : 0.26f, 0.03f), new Vector3(0, 0, L - 0.2f + k * 0.05f), dark);
                    break;
                case "venablo": case "venablo_lisias": // a crosspiece under the head, as on boar spears
                    Part(root, "Lug", new Vector3(0.22f, 0.03f, 0.03f), new Vector3(0, 0, L - L * 0.32f - 0.03f), dark);
                    break;
                // ---- the campaign's Greek arsenal
                case "xiphos_esparta": case "xiphos": case "xiphos_tebano": // the leaf-shaped blade, widest near the point
                    Part(root, "Leaf", new Vector3(0.115f, 0.021f, L * 0.36f), new Vector3(0, 0, 0.145f + L * 0.62f), metal);
                    if (stats.Id == "xiphos_tebano") Part(root, "Guard2", new Vector3(0.28f, 0.06f, 0.06f), new Vector3(0, 0, 0.12f), gold);
                    if (stats.Id == "xiphos_esparta") Part(root, "Bar", new Vector3(0.18f, 0.05f, 0.05f), new Vector3(0, 0, 0.12f), gold);
                    break;
                case "majaira": case "kopis":
                {
                    // one edge: the blade bends forward and swells toward the point (the kopis more, cleaver-like), the grip
                    // ends in a hook round the little finger
                    foreach (var n in new[] { "Blade", "Tip" }) { var c = root.transform.Find(n); if (c != null) Object.DestroyImmediate(c.gameObject); }
                    bool k = stats.Id == "kopis";
                    float z0 = 0.145f;
                    float[] lenF = { 0.36f, 0.34f, 0.3f }, wid = { 0.055f, k ? 0.095f : 0.075f, k ? 0.12f : 0.085f }, yaw = { 4f, k ? -6f : -3f, k ? -16f : -8f };
                    float x = 0f, z = z0;
                    for (int i = 0; i < 3; i++)
                    {
                        float l = L * lenF[i], a = yaw[i] * Mathf.Deg2Rad;
                        Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                        Vector3 mid = new Vector3(x, 0f, z) + dir * (l * 0.5f);
                        Turned(root, "Blade" + i, new Vector3(wid[i], 0.02f, l + 0.012f), mid + new Vector3(wid[i] * 0.3f, 0f, 0f), metal, Quaternion.Euler(0f, yaw[i], 0f));
                        x += dir.x * l; z += dir.z * l;
                    }
                    Turned(root, "Tip", new Vector3(0.07f, 0.02f, 0.1f), new Vector3(x + 0.01f, 0f, z + 0.02f), metal, Quaternion.Euler(0f, yaw[2] - 25f, 0f));
                    Turned(root, "Hook", new Vector3(0.04f, 0.035f, 0.11f), new Vector3(-0.035f, 0, -0.14f), brass, Quaternion.Euler(0f, -35f, 0f));
                    break;
                }
                case "rhomfaia": // the long blade bent at the end
                    Turned(root, "Bend", new Vector3(0.1f, 0.025f, 0.3f), new Vector3(0.05f, 0, 0.17f + L + 0.1f), metal, Quaternion.Euler(0, 22f, 0));
                    break;
                case "dory": // the sauroter, the bronze butt-spike
                    Part(root, "Sauroter", new Vector3(0.05f, 0.05f, 0.24f), new Vector3(0, 0, -L * 0.32f - 0.14f), gold);
                    Part(root, "Leaf", new Vector3(0.11f, 0.022f, 0.16f), new Vector3(0, 0, L - L * 0.32f + 0.17f), metal);
                    break;
                case "xyston": // a head at each end
                    Part(root, "Head2", new Vector3(0.07f, 0.02f, 0.22f), new Vector3(0, 0, -L * 0.32f - 0.14f), metal);
                    break;
                case "jabalina": // a thin long iron point and a leather throwing loop at the balance
                    Part(root, "Point", new Vector3(0.03f, 0.03f, 0.28f), new Vector3(0, 0, L - L * 0.32f + 0.08f), metal);
                    Part(root, "Loop", new Vector3(0.05f, 0.05f, 0.09f), new Vector3(0, 0, 0.06f), leather);
                    break;
                case "lanza_mercenario":
                    Part(root, "Wide", new Vector3(0.13f, 0.022f, 0.2f), new Vector3(0, 0, L - L * 0.32f + 0.2f), metal);
                    break;
                case "maza_pinchos": // spikes all round the head
                    for (int k = 0; k < 3; k++)
                    {
                        float z = L - 0.16f + k * 0.08f;
                        Part(root, "SpX" + k, new Vector3(0.32f, 0.03f, 0.03f), new Vector3(0, 0, z), dark);
                        Part(root, "SpY" + k, new Vector3(0.03f, 0.32f, 0.03f), new Vector3(0, 0, z), dark);
                    }
                    break;
                case "martillo": case "martillo_guerra": // a square hammer-head across the haft
                    {
                        float hw = stats.Id == "martillo" ? 0.26f : 0.4f, ht = stats.Id == "martillo" ? 0.1f : 0.17f;
                        Part(root, "Face", new Vector3(hw, ht, ht), new Vector3(0, 0, L - 0.06f), metal);
                    }
                    break;
                case "pico": // no blade: a long point, and a short one behind
                    foreach (var n in new[] { "Head", "Edge" }) { var c = root.transform.Find(n); if (c != null) Object.DestroyImmediate(c.gameObject); }
                    Part(root, "Pick", new Vector3(0.035f, 0.36f, 0.045f), new Vector3(0, 0.16f, L - 0.06f), metal);
                    Part(root, "Back", new Vector3(0.05f, 0.1f, 0.06f), new Vector3(0, -0.07f, L - 0.06f), dark);
                    break;
                case "sagaris":
                {
                    // the Scythians' and Persians' axe: a long slim haft, a small narrow blade one side, a pick the other
                    foreach (var n in new[] { "Head", "Edge" }) { var c = root.transform.Find(n); if (c != null) Object.DestroyImmediate(c.gameObject); }
                    Part(root, "Socket", new Vector3(0.065f, 0.08f, 0.1f), new Vector3(0, 0, L - 0.07f), gold);
                    Part(root, "Blade", new Vector3(0.03f, 0.15f, 0.1f), new Vector3(0, 0.11f, L - 0.07f), metal);
                    Part(root, "BladeEdge", new Vector3(0.025f, 0.03f, 0.15f), new Vector3(0, 0.19f, L - 0.07f), metal);
                    Turned(root, "Pick", new Vector3(0.03f, 0.22f, 0.035f), new Vector3(0, -0.13f, L - 0.1f), metal, Quaternion.Euler(-14f, 0f, 0f));
                    Part(root, "Cap", new Vector3(0.04f, 0.04f, 0.06f), new Vector3(0, 0, L + 0.01f), gold);
                    break;
                }
                case "labrys": case "labrys_cnosos": // the double axe: the second blade as big as the first, butterfly-wise
                {
                    var hb = root.transform.Find("HeadB"); if (hb != null) Object.DestroyImmediate(hb.gameObject);
                    var hc = Group(root, "HeadC");
                    AxeBlade(hc, -1f, L - 0.08f, 0.3f, 0.08f, 0.46f, 0f, 0.04f, metal, edgeM, dark);
                    if (stats.Id == "labrys_cnosos") Part(root, "Boss", new Vector3(0.1f, 0.1f, 0.12f), new Vector3(0, 0, L - 0.08f), gold);
                    break;
                }
                case "maza_persa": // a gilded bull's head on the mace
                    Part(root, "Bull", new Vector3(0.16f, 0.12f, 0.14f), new Vector3(0, 0.03f, L + 0.04f), gold);
                    Part(root, "Horns", new Vector3(0.28f, 0.03f, 0.03f), new Vector3(0, 0.1f, L + 0.07f), gold);
                    break;
                case "maza_dos_manos": // a flanged iron head
                    Part(root, "FlX", new Vector3(0.36f, 0.05f, 0.3f), new Vector3(0, 0, L - 0.05f), dark);
                    Part(root, "FlY", new Vector3(0.05f, 0.36f, 0.3f), new Vector3(0, 0, L - 0.05f), dark);
                    break;
                case "hacha_lykos": // a spike behind the blade, a wolf's tail tied under the head
                    { var hb = root.transform.Find("HeadB"); if (hb != null) Object.DestroyImmediate(hb.gameObject); }
                    Turned(root, "Hook", new Vector3(0.035f, 0.22f, 0.04f), new Vector3(0, -0.13f, L - 0.12f), dark, Quaternion.Euler(18f, 0f, 0f));
                    Part(root, "Tail", new Vector3(0.06f, 0.06f, 0.22f), new Vector3(0, 0.03f, L - 0.38f), leather);
                    break;
                case "hacha_bandido": case "daga_bandido": case "arco_bandido": case "espada_corta": // rags round the grip
                    Part(root, "Rag", new Vector3(0.07f, 0.07f, 0.1f), new Vector3(0, 0, stats.Shape == WeaponShape.Bow ? 0f : -0.02f), leather);
                    break;
            }

            var box = root.AddComponent<BoxCollider>();
            if (stats.Shape == WeaponShape.Bow)
            {
                box.center = Vector3.zero;
                box.size = new Vector3(0.12f, L, 0.3f);
            }
            else
            {
                box.center = new Vector3(0, 0.05f, (zMin + zMax) * 0.5f);
                box.size = new Vector3(0.3f, 0.2f, zMax - zMin + 0.1f);
            }
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = stats.Grip == Grip.TwoHand ? 4f : 2f;
            rb.linearDamping = 0.2f;
            rb.angularDamping = 1.5f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var w = root.AddComponent<Weapon>();
            w.Init(stats, rb, box);
            if (stats.Unique) w.Relic = true; // (one in the world: it never sinks away)
            LowPolyMesh.BakeAmbient(root, new Color(0.62f, 0.6f, 0.64f), new Color(0.32f, 0.26f, 0.2f));
            return w;
        }

        /// <summary>The trident of Poseidon: a haft painted the green of the deep sea with bands of gold and a leather
        /// grip, a golden collar with ribbons, a crossbar that curls up at its ends like a wave, the side prongs bending
        /// out and up, the middle one longer, each ending in a leaf-shaped barbed point; a golden spike at the butt.</summary>
        static void PoseidonTrident(GameObject root, float L, out float zMin, out float zMax)
        {
            var gold = PS2Materials.Get("poseidon_gold", PS2Textures.Metal, new Color(1f, 0.82f, 0.38f));
            var bronze = PS2Materials.Get("poseidon_bronze", PS2Textures.Metal, new Color(0.85f, 0.62f, 0.3f));
            var sea = PS2Materials.Get("poseidon_haft", PS2Textures.Wood, new Color(0.32f, 0.5f, 0.52f));
            var leather = PS2Materials.Get("leather", PS2Textures.Leather, Color.white);
            var ribbon = PS2Materials.Get("poseidon_ribbon", PS2Textures.Cloth, new Color(0.1f, 0.55f, 0.6f));
            GameObject P(string n, Vector3 size, Vector3 at, Material m, Vector3 euler) { var g = Part(root, n, size, Vector3.zero, m); g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(euler); return g; }
            float back = L * 0.32f, tip = L - back;
            // the haft, its bands and grip
            Part(root, "Haft", new Vector3(0.045f, 0.045f, L), new Vector3(0, 0, L * 0.5f - back), sea);
            P("HaftB", new Vector3(0.045f, 0.045f, L), new Vector3(0, 0, L * 0.5f - back), sea, new Vector3(0, 0, 45f));
            Part(root, "Grip", new Vector3(0.056f, 0.056f, 0.42f), new Vector3(0, 0, 0.02f), leather);
            foreach (float z in new[] { -0.22f, 0.26f, tip * 0.55f, tip - 0.32f }) { Part(root, "Band", new Vector3(0.062f, 0.062f, 0.035f), new Vector3(0, 0, z), gold); P("BandB", new Vector3(0.062f, 0.062f, 0.035f), new Vector3(0, 0, z), gold, new Vector3(0, 0, 45f)); }
            // the butt: a golden spike
            Part(root, "ButtCap", new Vector3(0.07f, 0.07f, 0.06f), new Vector3(0, 0, -back), gold);
            P("ButtSpike", new Vector3(0.035f, 0.035f, 0.12f), new Vector3(0, 0, -back - 0.08f), gold, new Vector3(0, 0, 45f));
            // the collar and its ribbons
            Part(root, "Collar", new Vector3(0.085f, 0.085f, 0.1f), new Vector3(0, 0, tip - 0.06f), gold);
            P("CollarB", new Vector3(0.085f, 0.085f, 0.1f), new Vector3(0, 0, tip - 0.06f), gold, new Vector3(0, 0, 45f));
            foreach (float s in new[] { -1f, 1f }) P("Ribbon", new Vector3(0.035f, 0.008f, 0.26f), new Vector3(s * 0.05f, -0.03f, tip - 0.2f), ribbon, new Vector3(-12f, s * 10f, 0f));
            // the crossbar: flat in the middle, its ends curling up
            Part(root, "Bar", new Vector3(0.16f, 0.04f, 0.05f), new Vector3(0, 0, tip + 0.01f), gold);
            foreach (float s in new[] { -1f, 1f }) P("BarEnd", new Vector3(0.07f, 0.04f, 0.045f), new Vector3(s * 0.1f, 0, tip + 0.03f), gold, new Vector3(0, -s * 35f, 0));
            // the middle prong (longer) and the two side ones (out, then up), each with a barbed leaf point
            Part(root, "ProngMid", new Vector3(0.032f, 0.032f, 0.44f), new Vector3(0, 0, tip + 0.24f), bronze);
            void Point(float x, float z)
            {
                P("Leaf", new Vector3(0.075f, 0.022f, 0.075f), new Vector3(x, 0, z), gold, new Vector3(0, 45f, 0));
                Part(root, "Tip", new Vector3(0.026f, 0.02f, 0.1f), new Vector3(x, 0, z + 0.07f), gold);
                foreach (float s in new[] { -1f, 1f }) P("Barb", new Vector3(0.018f, 0.018f, 0.06f), new Vector3(x + s * 0.035f, 0, z - 0.055f), gold, new Vector3(0, -s * 30f, 0));
            }
            Point(0f, tip + 0.48f);
            foreach (float s in new[] { -1f, 1f })
            {
                P("ProngOut", new Vector3(0.03f, 0.03f, 0.08f), new Vector3(s * 0.13f, 0, tip + 0.08f), bronze, new Vector3(0, s * 25f, 0));
                Part(root, "ProngSide", new Vector3(0.03f, 0.03f, 0.26f), new Vector3(s * 0.15f, 0, tip + 0.24f), bronze);
                Point(s * 0.15f, tip + 0.39f);
            }
            zMin = -back - 0.15f; zMax = tip + 0.6f;
        }

        static Vector3 BowPoint(float a, float half)
        {
            // a in [-1, 1]: along the bow from bottom to top tip. The grip is at the origin, the limbs bend back to -Z.
            float y = a * half;
            float z = -0.16f * a * a - 0.05f * Mathf.Pow(Mathf.Abs(a), 6f); // grip (origin) leads, tips trail
            return new Vector3(0f, y, z);
        }

        /// <summary>A flying arrow (no physics: the Arrow component moves it).</summary>
        public static GameObject ArrowMesh(Transform parent = null)
        {
            var root = new GameObject("Arrow");
            if (parent != null) root.transform.SetParent(parent, false);
            var wood = PS2Materials.Get("arrow_shaft", PS2Textures.Wood, new Color(0.9f, 0.8f, 0.6f));
            var metal = PS2Materials.Get("metal_dark", PS2Textures.Metal, new Color(0.45f, 0.45f, 0.5f));
            var feather = PS2Materials.Get("feather", PS2Textures.Cloth, new Color(0.85f, 0.2f, 0.12f));
            Part(root, "Shaft", new Vector3(0.018f, 0.018f, 0.75f), new Vector3(0, 0, -0.375f), wood);
            Part(root, "Head", new Vector3(0.04f, 0.012f, 0.08f), new Vector3(0, 0, 0.03f), metal);
            Part(root, "FletchA", new Vector3(0.07f, 0.005f, 0.12f), new Vector3(0, 0, -0.68f), feather);
            Part(root, "FletchB", new Vector3(0.005f, 0.07f, 0.12f), new Vector3(0, 0, -0.68f), feather);
            LowPolyMesh.BakeAmbient(root, new Color(0.62f, 0.6f, 0.64f), new Color(0.32f, 0.26f, 0.2f));
            return root;
        }

        static GameObject Group(GameObject root, string name)
        {
            var g = new GameObject(name);
            g.transform.SetParent(root.transform, false);
            return g;
        }

        /// <summary>An axe blade on one side (<paramref name="side"/> +1: +Y) of the haft, its eye at <paramref name="z"/>:
        /// slices from the neck out to the edge, each longer along the haft than the last (the flare), their middles
        /// sinking towards the hand by <paramref name="beard"/> at the edge, thinner towards it; a bright honed edge.</summary>
        static void AxeBlade(GameObject head, float side, float z, float reach, float neck, float flare, float beard, float thick, Material body, Material edge, Material eye)
        {
            Part(head, "Eye", new Vector3(0.075f, 0.075f, Mathf.Max(0.1f, neck + 0.04f)), new Vector3(0, 0, z), eye);
            const int N = 10;
            float y0 = 0.035f, step = (reach - y0) / N;
            for (int i = 0; i < N; i++)
            {
                float u = (i + 0.5f) / N;
                float w = neck + (flare - neck) * Mathf.Pow(u, 1.7f);
                float zc = z - beard * u * u;
                float t = thick * (1f - 0.55f * u);
                Part(head, "Blade" + i, new Vector3(t, step + 0.004f, w), new Vector3(0, side * (y0 + step * (i + 0.5f)), zc), body);
            }
            // the edge: a thin bright strip a touch longer than the last slice, its two horns curling in
            float we = flare * 1.04f, ze = z - beard;
            Part(head, "Honed", new Vector3(thick * 0.35f, 0.022f, we), new Vector3(0, side * (reach + 0.006f), ze), edge);
            Part(head, "HornUp", new Vector3(thick * 0.4f, 0.05f, 0.03f), new Vector3(0, side * (reach - 0.02f), ze + we * 0.5f - 0.005f), edge);
            Part(head, "HornDn", new Vector3(thick * 0.4f, 0.05f, 0.03f), new Vector3(0, side * (reach - 0.02f), ze - we * 0.5f + 0.005f), edge);
        }

        /// <summary>A part turned about its own centre.</summary>
        static GameObject Turned(GameObject root, string name, Vector3 size, Vector3 center, Material mat, Quaternion rot)
        {
            var go = Part(root, name, size, Vector3.zero, mat);
            go.transform.localPosition = center;
            go.transform.localRotation = rot;
            return go;
        }

        static GameObject Part(GameObject root, string name, Vector3 size, Vector3 center, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = LowPolyMesh.Box(size, center);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; // PS3 look only
            mr.receiveShadows = false;
            return go;
        }
    }
}

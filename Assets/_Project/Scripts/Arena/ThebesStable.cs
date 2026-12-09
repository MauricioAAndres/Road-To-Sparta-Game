using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The stable behind Ismenias' tavern (west of it, between it and the square with the fountain): a long shed of stone
    /// open to the east, six stalls (a horse in five, hay and the tack in the sixth), a manger and a rack of hay in each; before
    /// it a yard fenced in, straw trodden into the earth, a stone trough, haystacks and two horses loose; the dung heap at the south end.
    /// </summary>
    public static partial class ThebesCity
    {
        public const float StableX = 875.5f, StableY = 612f;
        static readonly Color Straw = new Color(0.78f, 0.66f, 0.38f), Hay = new Color(0.66f, 0.6f, 0.3f);
        /// <summary>The haystacks' model comes a bright yellow: dulled toward dry grass.</summary>
        static readonly Color HayTint = new Color(0.6f, 0.55f, 0.42f);

        static void Stable()
        {
            // its axes: x along the plan's Y (south), z out of its open front (east); 24 m long, 7 deep
            const float Yaw = 90f, HL = 12f, Bk = -3.5f, Fr = 3.5f;
            var sp = Span(StableX, StableY, 3.7f, HL + 0.3f, 0f);
            float floor = sp.y + 0.06f, lo = sp.x - 0.6f;
            var f = new Frame(StableX, StableY, Yaw, floor);
            Color stone = J(WallStone * 0.85f, 0.03f);
            // the footing, a floor of straw
            Solid(k.Stone, f.At(0f, (lo - floor) * 0.5f, 0f), new Vector3(HL * 2f + 0.5f, floor - lo, Fr - Bk + 0.4f), Yaw, stone);
            Box(k.Wood, f.At(0f, 0.02f, 0f), new Vector3(HL * 2f - 0.4f, 0.05f, Fr - Bk - 0.4f), Yaw, J(Color.Lerp(Straw, new Color(0.86f, 0.8f, 0.6f), 0.5f) * 0.9f));
            // the walls: the back one (west) up to the roof, the two ends, open in front
            FWall(k.Stone, f, -HL, Bk, HL, Bk, 0f, 3.85f, 0.5f, stone);
            foreach (float s in new[] { -1f, 1f })
            {
                FWall(k.Stone, f, s * HL, Bk, s * HL, Fr, 0f, 3.05f, 0.5f, stone);
                FWall(k.Stone, f, s * HL, Bk, s * HL, 0f, 3.05f, 0.5f, 0.5f, stone);
                WallTorch(k, f.At(s * (HL - 0.05f), 2.2f, Fr + 0.02f), Yaw);
            }
            // the posts in front, the beam on them, the roof of one slope (down to the front), its rafters
            for (int i = -2; i <= 2; i++) Solid(k.Wood, f.At(i * 4f, 1.5f, Fr - 0.2f), new Vector3(0.24f, 3f, 0.24f), Yaw, J(Timber * 0.85f));
            Box(k.Wood, f.At(0f, 3.08f, Fr - 0.2f), new Vector3(HL * 2f + 0.4f, 0.22f, 0.24f), Yaw, J(Timber * 0.8f));
            var rq = Quaternion.Euler(0f, Yaw, 0f) * Quaternion.Euler(5.6f, 0f, 0f);
            BoxP(k.Roof, f.At(0f, 3.62f, 0.05f), new Vector3(HL * 2f + 1.4f, 0.12f, 8.3f), rq, J(Tile * 0.9f));
            for (int i = -3; i <= 3; i++) BoxP(k.Wood, f.At(i * 4f, 3.45f, 0f), new Vector3(0.16f, 0.16f, 8f), rq, J(Timber * 0.75f));
            // the stalls: boards between them, a post at the end of each; the manger and the rack of hay on the back wall
            for (int i = -2; i <= 2; i++)
            {
                float x = i * 4f;
                Solid(k.Wood, f.At(x, 0.75f, -1.2f), new Vector3(0.12f, 1.5f, 4.1f), Yaw, J(Timber * 0.95f, 0.05f));
                Solid(k.Wood, f.At(x, 0.95f, 0.9f), new Vector3(0.2f, 1.9f, 0.2f), Yaw, J(Timber * 0.8f));
                Box(k.Wood, f.At(x, 1.53f, -1.2f), new Vector3(0.18f, 0.08f, 4.2f), Yaw, J(Timber * 0.8f));
            }
            Color[] coats = { new Color(0.62f, 0.5f, 0.44f), new Color(0.42f, 0.38f, 0.36f), new Color(0.7f, 0.58f, 0.46f), new Color(0.5f, 0.4f, 0.34f), new Color(0.8f, 0.76f, 0.7f) };
            Color[] cloths = { new Color(0.55f, 0.18f, 0.14f), new Color(0.2f, 0.26f, 0.45f), new Color(0.5f, 0.42f, 0.3f) };
            int horses = 0;
            for (int i = 0; i < 6; i++)
            {
                float xc = -10f + i * 4f;
                Solid(k.Wood, f.At(xc, 0.42f, Bk + 0.55f), new Vector3(2.4f, 0.84f, 0.6f), Yaw, J(Timber * 1.05f));
                Box(k.Wood, f.At(xc, 0.86f, Bk + 0.55f), new Vector3(2.2f, 0.1f, 0.44f), Yaw, J(Hay, 0.06f));
                for (int j = 0; j < 7; j++) BoxP(k.Wood, f.At(xc - 1.05f + j * 0.35f, 1.75f, Bk + 0.5f), new Vector3(0.05f, 0.8f, 0.05f), Quaternion.Euler(0f, Yaw, 0f) * Quaternion.Euler(-18f, 0f, 0f), J(Timber));
                Box(k.Wood, f.At(xc, 2.15f, Bk + 0.62f), new Vector3(2.3f, 0.07f, 0.07f), Yaw, J(Timber));
                Box(k.Wood, f.At(xc, 1.65f, Bk + 0.36f), new Vector3(2.1f, 0.7f, 0.3f), Yaw, J(Hay * 0.95f, 0.05f));
                Mound(f.At(xc + R(-0.6f, 0.6f), 0f, -0.6f), 1.1f, 0.14f, Straw);
                if (i == 3)
                {
                    // the empty stall: bales of hay, a barrel of barley, the tack on the wall, a fork
                    for (int l = 0; l < 2; l++) for (int j = 0; j < 3 - l; j++)
                            Solid(k.Wood, f.At(xc - 1f + j * 1.05f + l * 0.5f, 0.24f + l * 0.48f, -1.6f), new Vector3(1f, 0.46f, 0.55f), Yaw + R(-4f, 4f), J(Hay, 0.06f));
                    Barrel(f.At(xc + 1.2f, 0f, 0.2f), 0.85f);
                    Box(k.Wood, f.At(xc + 1.2f, 0.84f, 0.2f), new Vector3(0.48f, 0.03f, 0.48f), Yaw, J(Straw));
                    for (int j = 0; j < 3; j++) Box(k.Dark, f.At(xc - 1f + j * 0.9f, 2.6f, Bk + 0.27f), new Vector3(0.5f, 0.6f, 0.05f), Yaw, J(new Color(0.32f, 0.22f, 0.15f))); // bridles hung
                    BoxP(k.Wood, f.At(xc - 1.75f, 1f, 0.1f), new Vector3(0.05f, 2f, 0.05f), Quaternion.Euler(0f, Yaw, 0f) * Quaternion.Euler(0f, 0f, -12f), J(Timber));
                    continue;
                }
                // a horse, its head to the manger; a blanket over the boards beside it
                var at = f.At(xc, 0f, -1.35f);
                if (StableHorse(at, f.Dir(0f, -1f), J(coats[horses % coats.Length], 0.05f))) horses++;
                if (i % 2 == 0) Box(k.Cloth, f.At(xc - 2f, 1.3f, -0.4f), new Vector3(0.18f, 0.55f, 1.3f), Yaw, J(cloths[i / 2 % cloths.Length]));
            }
            // fresh straw, pale, strewn deep in the stalls and along the walk before them; a heap of it in the corners
            Color pale = new Color(0.86f, 0.8f, 0.6f);
            for (int i = 0; i < 6; i++)
                for (int j = 0; j < 3; j++)
                    Mound(f.At(-10f + i * 4f + R(-1.3f, 1.3f), 0.02f, R(-2.6f, 0.4f)), R(0.6f, 1f), R(0.08f, 0.16f), J(pale, 0.05f));
            for (int i = 0; i < 12; i++) Mound(f.At(R(-11f, 11f), 0.02f, R(1.2f, 3f)), R(0.5f, 0.9f), R(0.05f, 0.1f), J(pale * 0.96f, 0.05f));
            foreach (float x in new[] { -11.1f, 11.1f }) Mound(f.At(x, 0.02f, 2.7f), 0.8f, 0.45f, J(pale, 0.04f));
            // the bucket of water by the door of each end stall
            foreach (float x in new[] { -10.8f, 10.8f }) Barrel(f.At(x, 0f, 0.4f), 0.45f);

            // the yard before it: a fence round (a gate south to the lane, one east to the tavern), straw trodden into the earth
            const float YX0 = 879.6f, YX1 = 893f, YY0 = 599.6f, YY1 = 624.4f;
            YardFence(YX0, YY0, YX1, YY1, (3, YY0, YY1), (0, 884f, 888f), (1, 610f, 614f));
            for (int i = 0; i < 9; i++) { float x = R(YX0 + 1.5f, YX1 - 1.5f), y = R(YY0 + 1.5f, YY1 - 1.5f); Mound(W(x, G(x, y) - 0.02f, y), R(0.6f, 1.3f), 0.06f, i % 3 == 0 ? new Color(0.34f, 0.27f, 0.2f) : Straw * 0.9f); } // straw and dung trodden in
            // a trough of stone, haystacks, two horses loose, a hitching rail outside by the tavern
            {
                float gy = G(891.2f, 605.5f);
                Solid(k.Stone, W(891.2f, gy + 0.35f, 605.5f), new Vector3(0.9f, 0.7f, 2.6f), 0f, J(WallStone));
                Box(k.Dark, W(891.2f, gy + 0.66f, 605.5f), new Vector3(0.68f, 0.03f, 2.36f), 0f, new Color(0.22f, 0.32f, 0.34f));
            }
            // (in the corners on the tavern's side: the gate to the lane and the stable's front left clear)
            Model("haystack", 890.9f, 622.2f, 2.1f, R(0f, 360f), J(HayTint, 0.05f));
            Model("haystack", 891.1f, 619.2f, 1.6f, R(0f, 360f), J(HayTint, 0.05f));
            Model("haystack", 890.9f, 601.9f, 1.8f, R(0f, 360f), J(HayTint, 0.05f));
            if (StableHorse(W(888.6f, G(888.6f, 606f), 606f), new Vector3(1f, 0f, 0.15f), J(coats[1], 0.05f))) horses++;
            if (StableHorse(W(886f, G(886f, 617f), 617f), new Vector3(-0.4f, 0f, -1f), J(coats[2], 0.05f))) horses++;
            Mound(W(888.6f, G(888.6f, 621.4f), 621.4f), 1.2f, 0.1f, Hay);
            foreach (float x in new[] { 883.3f, 888.7f }) GProp("torch_ground", x, 625.8f, 0f);
            // the dung heap south of it, a fork in it; a cart with hay north
            Mound(W(876f, G(876f, 627.6f) - 0.05f, 627.6f), 1.5f, 0.7f, new Color(0.3f, 0.24f, 0.17f));
            BoxP(k.Wood, W(876.4f, G(876f, 627.6f) + 0.9f, 627.6f), new Vector3(0.05f, 1.8f, 0.05f), Quaternion.Euler(20f, 30f, 0f), J(Timber));
            Model("supply_cart", 876.5f, 596.4f, 2.1f, 95f);
            Debug.Log($"[TEB] the stable: {horses} horses, floor {floor - sp.x:0.00} m over the lowest ground");
        }

        /// <summary>A horse standing at <paramref name="foot"/>, looking along <paramref name="look"/>; it does not let one through.</summary>
        static bool StableHorse(Vector3 foot, Vector3 look, Color coat)
        {
            float yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg + 180f; // (the model faces its own back)
            var hg = ModelProps.Spawn(models, "horse", foot, R(1.95f, 2.15f), yaw, coat);
            if (hg == null) return false;
            AnimalLife.Add(hg, "horse", AnimalLife.Kind.Tethered);
            var sz = ModelProps.SizeOf("horse", 2f);
            PS2Spawn.BoxCollider(cols, foot + Vector3.up * 0.8f, new Vector3(sz.x * 0.6f, 1.6f, sz.z * 0.7f), Quaternion.Euler(0f, yaw, 0f));
            return true;
        }
    }
}

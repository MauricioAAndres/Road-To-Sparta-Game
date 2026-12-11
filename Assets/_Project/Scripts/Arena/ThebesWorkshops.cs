using System.Collections.Generic;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The armourer's and the carpenter's yards round their houses. The armourer: the forge under its roof (the hearth and
    /// its hood and chimney, the bellows, the anvil, the trough, the grindstone, the tools on the wall), the arms for sale
    /// (armour on its stands, shields, racks of spears, an awning of blades), posts to try a blade on, the charcoal, the ore
    /// and the firewood behind. The carpenter: the work shed (the long bench, the tools, a sawhorse), the logs in piles, a
    /// trunk on its trestles with the saw in it, the chopping block and the cords of firewood, planks drying, wheels and a
    /// cart being made. The yard before each house is kept clear (the carts stop there). Their men work at "smith0/1",
    /// "carp0/1".
    /// </summary>
    public static partial class ThebesCity
    {
        static readonly Color Bark = new Color(0.36f, 0.27f, 0.19f), CutWood = new Color(0.78f, 0.62f, 0.4f), Coal = new Color(0.12f, 0.11f, 0.1f);

        static void Workshops()
        {
            Armorer();
            Carpenter();
        }

        /// <summary>One of the editor's things on bare ground.</summary>
        static void GProp(string kind, float X, float Y, float yaw, float tall = 0f) => AProp(kind, X, Y, yaw, tall, G(X, Y) - 0.03f);

        // ------------------------------------------------------------------ the armourer
        static void Armorer()
        {
            var a = ThebesGen.LotOf("armorer");
            float X = a.C.x, Y = a.C.y;
            House(k, X, Y - 6f, 180f, 14f, 9f, 4.4f, Kind.Common);
            Mark("armorer", X, Y + 7f, 0.1f, Vector3.back);
            Apron(X - 7f, Y - 10.5f, X + 7f, Y - 1.5f, 2f); // a floor of slabs 2 m round the house

            // the forge: a roof on posts west of the house, its back wall of stone, open to the yard
            {
                var sp = Span(587f, 704f, 6.2f, 4.2f, 90f);
                var f = new Frame(587f, 704f, 90f, sp.y + 0.05f);
                Pave(583f, 698f, 591f, 710f, new Color(0.36f, 0.31f, 0.27f), 0.06f);
                Solid(k.Stone, f.At(0f, (sp.x - sp.y) * 0.5f + 1.6f, -4f), new Vector3(12.6f, sp.y - sp.x + 3.4f, 0.6f), 90f, J(WallStone * 0.85f));
                FWall(k.Stone, f, -6f, -4f, -6f, -1f, 0f, 1.3f, 0.5f, J(WallStone * 0.85f));
                foreach (float x in new[] { -6f, 0f, 6f }) foreach (float z in new[] { 0.4f, 4f })
                        if (!(z < 1f && x != 0f)) Solid(k.Wood, f.At(x, 1.6f, z), new Vector3(0.24f, 3.2f, 0.24f), 90f, J(Timber * 0.85f));
                foreach (float z in new[] { 0.4f, 4f }) Box(k.Wood, f.At(0f, 3.25f, z), new Vector3(12.4f, 0.22f, 0.22f), 90f, J(Timber * 0.8f));
                Gable(k.Roof, f.At(0f, 3.35f, 0f), 12.4f, 8.4f, 1.8f, 90f, J(Tile * 0.9f));
                // the hearth, the coals, the hood and the chimney through the roof
                Solid(k.Stone, f.At(-2.5f, 0.5f, -2.9f), new Vector3(2.4f, 1f, 1.6f), 90f, J(WallStone * 0.7f));
                Box(k.Fire, f.At(-2.5f, 1.03f, -2.8f), new Vector3(1.5f, 0.06f, 0.9f), 90f, new Color(1f, 0.45f, 0.12f));
                for (int i = 0; i < 6; i++) Box(k.Dark, f.At(-3.1f + i * 0.25f, 1.06f, -2.4f - (i % 2) * 0.25f), new Vector3(0.16f, 0.08f, 0.16f), 90f + i * 23f, Coal);
                Flame(f.At(-2.5f, 1.05f, -2.85f), 0.42f, 10f, 1.7f);
                Box(k.Stone, f.At(-2.5f, 2.35f, -3.15f), new Vector3(2.2f, 0.9f, 1.2f), 90f, J(WallStone * 0.6f));
                Solid(k.Stone, f.At(-2.5f, 3.6f, -3.3f), new Vector3(0.9f, 2.6f, 0.9f), 90f, J(WallStone * 0.6f));
                Smokes.Add((f.At(-2.5f, 5.1f, -3.3f), 1.6f)); // (the forge's smoke)
                // the bellows beside it, its pole
                Solid(k.Wood, f.At(-4.5f, 0.35f, -2.8f), new Vector3(0.7f, 0.7f, 1.1f), 90f, J(Timber * 0.9f));
                BoxP(k.Cloth, f.At(-4.5f, 0.82f, -2.8f), new Vector3(0.64f, 0.3f, 1f), Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(-8f, 0f, 0f), J(new Color(0.34f, 0.24f, 0.17f)));
                BoxP(k.Wood, f.At(-4.5f, 1f, -2f), new Vector3(0.07f, 0.07f, 1.6f), Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(15f, 0f, 0f), J(Timber));
                Col(f.At(-4.5f, 0.95f, -1.9f), new Vector3(0.2f, 0.4f, 1.3f), 90f);
                // the anvil before the hearth, the trough to quench in, the grindstone
                Anvil(f.At(-2.5f, 0f, -0.9f), 90f);
                Solid(k.Stone, f.At(0f, 0.3f, -2.9f), new Vector3(1.6f, 0.6f, 0.7f), 90f, J(WallStone * 0.8f));
                Box(k.Dark, f.At(0f, 0.58f, -2.9f), new Vector3(1.4f, 0.03f, 0.5f), 90f, new Color(0.16f, 0.22f, 0.24f));
                Grindstone(f.At(3.8f, 0f, 1.6f), 0f);
                // the tools on the back wall: tongs, hammers, files; a bench with the work in hand
                for (int i = 0; i < 6; i++)
                {
                    var p = f.At(0.9f + i * 0.45f, 1.9f, -3.66f);
                    Box(k.Iron, p, new Vector3(0.05f, 0.7f, 0.04f), 90f, J(Iron * 1.6f));
                    if (i % 2 == 0) Box(k.Iron, p + Vector3.down * 0.36f, new Vector3(0.16f, 0.1f, 0.08f), 90f, J(Iron * 1.4f));
                }
                Solid(k.Wood, f.At(2.4f, 0.42f, -3f), new Vector3(2.4f, 0.84f, 0.9f), 90f, J(Timber * 1.1f));
                for (int i = 0; i < 3; i++) Box(k.Iron, f.At(1.6f + i * 0.55f, 0.88f, -3f), new Vector3(0.08f, 0.03f, 0.75f), 90f + R(-8f, 8f), J(new Color(0.6f, 0.6f, 0.62f)));
                Lathe(k.Iron, f.At(3.3f, 0.86f, -3f), 0.3f, new[] { 0.5f, 0f, 0.58f, 0.45f, 0.48f, 0.85f, 0f, 1f }, J(Bronze));
                // charcoal in the corner, iron bars by the wall
                Mound(f.At(5.1f, 0f, -2.7f), 0.85f, 0.75f, Coal);
                for (int i = 0; i < 4; i++) Box(k.Iron, f.At(5.4f, 0.06f + i * 0.08f, -0.6f + (i % 2) * 0.08f), new Vector3(0.08f, 0.07f, 1.6f), 0f, J(Iron * 1.5f));
                WallTorch(k, f.At(-5f, 2.3f, -3.69f), 90f); WallTorch(k, f.At(5f, 2.3f, -3.69f), 90f);
                SmithAt("smith0", f.At(-2.5f, 0f, -0.9f), f.Dir(0f, -1f)); // (hammering at the anvil by day)
                Marks["smith1"] = f.At(-4.5f, 0.05f, -0.7f); Faces["smith1"] = f.Dir(0f, -1f);
            }
            // the arms for sale before the forge: armour on its stands, a rail of shields, a barrel of spears, the racks
            for (int i = 0; i < 3; i++) ArmorStand(W(585.5f + i * 2.6f, G(585.5f + i * 2.6f, 714f), 714f), 180f);
            ShieldRail(590f, 719.5f, 0f);
            { float gy = G(594.5f, 720.5f); Barrel(W(594.5f, gy, 720.5f), 0.9f); for (int i = 0; i < 7; i++)
                {
                    float sa = i * 360f / 7f + R(-15f, 15f), lean = R(5f, 11f);
                    var q = Quaternion.Euler(0f, sa, 0f) * Quaternion.Euler(lean, 0f, 0f);
                    var b = W(594.5f, gy + 0.3f, 720.5f) + Quaternion.Euler(0f, sa, 0f) * Vector3.forward * 0.12f;
                    BoxP(k.Wood, b + q * Vector3.up * 1.4f, new Vector3(0.05f, 2.8f, 0.05f), q, J(Timber));
                    BoxP(k.Iron, b + q * Vector3.up * 2.95f, new Vector3(0.1f, 0.34f, 0.025f), q, J(Iron * 1.8f));
                    BoxP(k.Iron, b + q * Vector3.up * 2.73f, new Vector3(0.06f, 0.1f, 0.06f), q, J(Bronze));
                }
            }
            Model("weapon_rack", 595f, 715.5f, 2f, 90f, null, G(595f, 715.5f));
            Model("weapon_rack", 585.5f, 720f, 2f, 180f, null, G(585.5f, 720f));
            GProp("torch_ground", 597f, 712.5f, 0f);
            // the east: the awning of blades, armour, posts to try a blade on
            Toldo(624f, 699f, 270f, Trade.Smith);
            ArmorStand(W(619.5f, G(619.5f, 709.5f), 709.5f), 180f); ArmorStand(W(622f, G(622f, 709.5f), 709.5f), 180f);
            Pell(628.5f, 706f, 270f); Pell(628.5f, 710.5f, 270f);
            Model("weapon_rack", 625.5f, 711.5f, 2f, 180f, null, G(625.5f, 711.5f));
            GProp("torch_ground", 617.5f, 704f, 0f);
            // behind: the charcoal, the ore, firewood against the house's back, a cart, crates of iron
            Mound(W(590f, G(590f, 691.5f) - 0.05f, 691.5f), 2.2f, 1.3f, Coal);
            Mound(W(596.5f, G(596.5f, 690.5f) - 0.05f, 690.5f), 1.6f, 0.9f, new Color(0.46f, 0.32f, 0.26f));
            Basket(W(598.6f, G(598.6f, 692f), 692f), 0.45f, J(new Color(0.46f, 0.32f, 0.26f)));
            Cord(605f, 694.8f, 0f, 8f, 1.3f);
            Model("supply_cart", 616.5f, 691.5f, 2.2f, 10f);
            // the east of the yard: a bench of helmets, a tub to quench in, crates and sacks of what comes in
            {
                float gy = G(616f, 717f);
                Solid(k.Wood, W(616f, gy + 0.4f, 717f), new Vector3(0.8f, 0.8f, 2.6f), 0f, J(Timber));
                for (int i = 0; i < 4; i++) Lathe(k.Iron, W(616f, gy + 0.8f, 716f + i * 0.65f), 0.3f, new[] { 0.5f, 0f, 0.56f, 0.4f, 0.45f, 0.85f, 0f, 1f }, J(Bronze), 9);
                Barrel(W(616.2f, gy, 720f), 0.7f); Box(k.Dark, W(616.2f, gy + 0.68f, 720f), new Vector3(0.5f, 0.02f, 0.5f), 45f, new Color(0.16f, 0.22f, 0.24f));
            }
            Model("crates_sacks", 619.5f, 722.5f, 1.4f, 200f);
            Model("greek_amphora", 613.5f, 721.8f, 0.9f, 0f);
            // the west: spears in a rack, a second grindstone, a heap of old bronze to melt
            Model("weapon_rack", 579f, 709f, 2f, 90f, null, G(579f, 709f));
            Grindstone(W(580f, G(580f, 716f), 716f), 90f);
            Mound(W(580.5f, G(580.5f, 720.5f) - 0.05f, 720.5f), 1.1f, 0.6f, Bronze * 0.8f);
            for (int i = 0; i < 3; i++) Shield(W(582.6f + i * 0.08f, G(582.6f, 722.1f) + 0.05f + i * 0.07f, 722.1f + i * 0.06f), Quaternion.Euler(0f, R(0f, 360f), 0f) * Quaternion.Euler(-90f, 0f, 0f), 0.42f, J(Bronze * 0.85f));
            // the north-east corner: a furnace of clay to smelt the ore, its slag, bars of new iron; wood along the fence
            {
                float gy = G(628.5f, 691.5f);
                Lathe(k.Plaster, W(628.5f, gy, 691.5f), 2.1f, new[] { 0.4f, 0f, 0.42f, 0.4f, 0.32f, 0.8f, 0.18f, 1f }, J(new Color(0.6f, 0.38f, 0.26f)), 12);
                PS2Spawn.BoxCollider(cols, W(628.5f, gy + 0.9f, 691.5f), new Vector3(1.8f, 1.8f, 1.8f), Quaternion.identity);
                Box(k.Dark, W(628.5f, gy + 0.3f, 692.38f), new Vector3(0.45f, 0.4f, 0.06f), 0f, new Color(0.08f, 0.06f, 0.05f)); // the mouth, south
                Box(k.Fire, W(628.5f, gy + 0.22f, 692.42f), new Vector3(0.32f, 0.16f, 0.04f), 0f, new Color(1f, 0.45f, 0.12f));
                Flame(W(628.5f, gy + 2.15f, 691.5f), 0.22f, 6f, 1.2f);
                Mound(W(631.2f, gy - 0.05f, 693.6f), 0.9f, 0.4f, new Color(0.2f, 0.19f, 0.2f)); // the slag
                for (int l = 0; l < 3; l++) for (int i = 0; i < 4 - l; i++)
                        Box(k.Iron, W(625.4f + i * 0.2f + l * 0.1f, gy + 0.05f + l * 0.09f, 694.2f), new Vector3(0.16f, 0.09f, 0.9f), 0f, J(Iron * 1.5f));
                Basket(W(626f, G(626f, 689.2f), 689.2f), 0.45f, J(new Color(0.46f, 0.32f, 0.26f)));
                Basket(W(627f, G(627f, 688.6f), 688.6f), 0.4f, J(new Color(0.46f, 0.32f, 0.26f)));
            }
            Cord(621.5f, 687.9f, 0f, 3.5f, 1.2f);
            // the east, outside the awning: a second anvil to work in the open, its tub, bars on trestles
            {
                float gy = G(630f, 698.5f);
                Anvil(W(630f, gy, 698.5f), 0f);
                SmithAt("smith2", W(630f, gy, 698.5f), Vector3.back);
                Barrel(W(631.6f, gy, 700.2f), 0.75f); Box(k.Dark, W(631.6f, gy + 0.73f, 700.2f), new Vector3(0.52f, 0.02f, 0.52f), 45f, new Color(0.16f, 0.22f, 0.24f));
                Sawhorse(W(629f, gy, 702.3f), 0f); Sawhorse(W(631.4f, gy, 702.3f), 0f);
                for (int i = 0; i < 5; i++) Box(k.Iron, W(630.2f, gy + 0.9f, 701.9f + i * 0.2f), new Vector3(3f, 0.06f, 0.08f), 0f, J(Iron * 1.5f));
            }
            // between the house and the awning: a table of helmets and swords for sale
            {
                float gy = G(616.5f, 699.5f);
                Solid(k.Wood, W(616.5f, gy + 0.42f, 699.5f), new Vector3(1f, 0.84f, 2.6f), 0f, J(Timber * 1.1f));
                for (int i = 0; i < 3; i++) Lathe(k.Iron, W(616.3f, gy + 0.84f, 698.5f + i * 0.75f), 0.3f, new[] { 0.5f, 0f, 0.56f, 0.4f, 0.45f, 0.85f, 0f, 1f }, J(i == 1 ? Iron * 1.6f : Bronze), 9);
                for (int i = 0; i < 3; i++) Box(k.Iron, W(616.75f, gy + 0.86f, 698.4f + i * 1f), new Vector3(0.08f, 0.03f, 0.75f), R(-8f, 8f), J(new Color(0.6f, 0.6f, 0.62f)));
            }
            // the north-west: slag and a charcoal heap's wood, crates, spear shafts leant on the house's west wall
            Cord(580f, 692f, 90f, 5f, 1.2f);
            Mound(W(584f, G(584f, 689.2f) - 0.05f, 689.2f), 1.1f, 0.5f, new Color(0.2f, 0.19f, 0.2f));
            Model("crates_sacks", 583.5f, 694.6f, 1.3f, 120f);
            for (int i = 0; i < 6; i++)
            {
                float y = 699.2f + i * 0.55f;
                BoxP(k.Wood, W(597.45f, G(597.2f, y) + 1.45f, y), new Vector3(0.06f, 3f, 0.06f), Quaternion.Euler(0f, 0f, -12f), J(Timber));
                BoxP(k.Iron, W(597.75f, G(597.2f, y) + 2.95f, y), new Vector3(0.025f, 0.32f, 0.1f), Quaternion.Euler(0f, 0f, -12f), J(Iron * 1.8f));
            }
            // the south-east: another rail of shields, more crates
            ShieldRail(627.5f, 720.5f, 0f);
            Model("crates_sacks", 631f, 722f, 1.3f, 250f);
            // a fence of wood round the yard: the wide gate south (the carts come in there) and a gate east; paths to the streets
            YardFence(577f, 686f, 633f, 724.2f, (0, 598f, 614f), (1, 710.5f, 715.5f));
            Color path = new Color(0.58f, 0.52f, 0.44f);
            // (the south one goes on up to the house's door, the east one comes along the front of the house to meet it)
            Pave(603.5f, 707.4f, 608.5f, 728f, path, 0.05f); Pave(608.5f, 724.8f, 623f, 728f, path, 0.05f);
            Pave(608.5f, 711.9f, 627f, 714.3f, path, 0.05f);
            Pave(627f, 711.9f, 660f, 714.3f, path, 0.05f); Pave(656f, 709f, 660f, 711.9f, path, 0.05f);
            foreach (float x in new[] { 597.3f, 614.7f }) GProp("torch_ground", x, 725f, 0f);
            Crate(W(612f, G(612f, 693.8f), 693.8f), 0.9f, 5f); Crate(W(612f, G(612f, 693.8f) + 0.9f, 693.8f), 0.7f, -10f); Crate(W(613.2f, G(613.2f, 692.6f), 692.6f), 0.8f, 20f);
        }

        // ------------------------------------------------------------------ the carpenter
        static void Carpenter()
        {
            var c = ThebesGen.LotOf("carpenter");
            float X = c.C.x, Y = c.C.y;
            House(k, X, Y - 6f, 180f, 12f, 8f, 4f, Kind.Common);
            Mark("carpenter", X, Y + 8f, 0.1f, Vector3.back);
            Apron(X - 6f, Y - 10f, X + 6f, Y - 2f, 2f);

            // the work shed west of the house, open to the yard (south): the long bench, the tools, a sawhorse with a plank
            {
                var sp = Span(592f, 902f, 4.2f, 4.2f, 180f);
                var f = new Frame(592f, 902f, 180f, sp.y + 0.05f);
                Pave(588f, 898f, 596f, 906f, new Color(0.62f, 0.5f, 0.36f), 0.05f); // the shavings on the floor
                foreach (float x in new[] { -4f, 0f, 4f }) foreach (float z in new[] { -3.8f, 3.8f })
                        Solid(k.Wood, f.At(x, z < 0f ? 1.5f : 1.3f, z), new Vector3(0.2f, z < 0f ? 3f : 2.6f, 0.2f), 180f, J(Timber * 0.85f));
                BoxP(k.Roof, f.At(0f, 2.95f, 0f), new Vector3(9f, 0.12f, 8.6f), Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(2.7f, 0f, 0f), J(Tile * 0.85f));
                // a wall of boards at the back
                Solid(k.Wood, f.At(0f, 1.4f, -3.9f), new Vector3(8.2f, 2.8f, 0.12f), 180f, J(Timber * 0.75f));
                Solid(k.Wood, f.At(0f, 0.43f, -3.2f), new Vector3(6.4f, 0.86f, 0.9f), 180f, J(Timber * 1.15f));
                // the tools on the bench and on the wall: saws, adzes, mallets, chisels
                for (int i = 0; i < 4; i++) Box(k.Iron, f.At(-2.4f + i * 1.4f, 1.9f, -3.8f), new Vector3(0.7f, 0.18f, 0.02f), 180f, J(new Color(0.62f, 0.62f, 0.64f)));
                for (int i = 0; i < 5; i++) Box(k.Wood, f.At(-2.6f + i * 1.25f, 0.92f, -3.1f), new Vector3(0.1f, 0.1f, 0.4f), 180f + R(-20f, 20f), J(Timber * 0.7f));
                Box(k.Wood, f.At(1.2f, 0.9f, -3.3f), new Vector3(2.4f, 0.06f, 0.4f), 180f, J(CutWood));
                Sawhorse(f.At(-1.5f, 0f, -0.4f), 180f); Sawhorse(f.At(1.5f, 0f, -0.4f), 180f);
                Box(k.Wood, f.At(0f, 0.86f, -0.4f), new Vector3(4.2f, 0.06f, 0.36f), 180f, J(CutWood));
                // a wheel being made, hung on the wall; staves for a barrel
                Wheel(f.At(3.2f, 1.6f, -3.6f), 180f + 90f, 0.6f, 0.1f);
                for (int i = 0; i < 6; i++) Box(k.Wood, f.At(-3.6f + i * 0.12f, 0.6f, -3.75f), new Vector3(0.1f, 1.2f, 0.03f), 180f, J(Timber * 1.2f));
                Mound(f.At(-3.2f, 0f, 1.5f), 0.9f, 0.35f, CutWood);
                GProp("torch_ground", ThebesGen.PX(f.At(4.5f, 0f, 4.3f).x), ThebesGen.PY(f.At(4.5f, 0f, 4.3f).z), 0f);
                Marks["carp0"] = f.At(0.5f, 0.05f, -2.35f); Faces["carp0"] = f.Dir(0f, -1f);
                Marks["carp1"] = f.At(0f, 0.05f, 0.5f); Faces["carp1"] = f.Dir(0f, -1f);
            }
            // the logs: piles in the north-east, loose ones, a trunk on trestles with the saw in it
            LogPile(616f, 890f, 90f, 6.5f, 4, 0.3f);
            LogPile(627.5f, 894f, 0f, 5f, 3, 0.34f);
            LogPile(618f, 896.5f, 90f, 4.5f, 2, 0.26f);
            LogP(W(627.6f, G(627.6f, 905f) + 0.32f, 905f), 5f, 5.2f, 0.32f);
            LogP(W(613f, G(613f, 893.8f) + 0.28f, 893.8f), 80f, 4f, 0.28f);
            {
                float gy = G(589f, 913f);
                Sawhorse(W(587.5f, gy, 913f), 90f); Sawhorse(W(590.5f, gy, 913f), 90f);
                LogP(W(589f, gy + 1.15f, 913f), 90f, 5f, 0.36f);
                Box(k.Iron, W(589.6f, gy + 1.3f, 913f), new Vector3(0.03f, 0.9f, 1.6f), 0f, J(new Color(0.62f, 0.62f, 0.64f))); // the two-man saw, half through
                foreach (float s in new[] { -0.8f, 0.8f }) Box(k.Wood, W(589.6f, gy + 1.3f, 913f + s), new Vector3(0.05f, 0.5f, 0.05f), 0f, J(Timber));
                Mound(W(589.5f, gy, 913f), 1f, 0.12f, CutWood);
            }
            // the chopping block with its axe, the split wood, the cords of firewood
            {
                float gy = G(586.5f, 920.5f);
                Lathe(k.Wood, W(586.5f, gy, 920.5f), 0.6f, new[] { 0.62f, 0f, 0.6f, 1f, 0f, 1f }, J(Bark), 9);
                Box(k.Wood, W(586.5f, gy + 0.61f, 920.5f), new Vector3(0.62f, 0.02f, 0.62f), 0f, J(CutWood));
                PS2Spawn.BoxCollider(cols, W(586.5f, gy + 0.3f, 920.5f), new Vector3(0.7f, 0.6f, 0.7f), Quaternion.identity);
                BoxP(k.Wood, W(586.6f, gy + 0.95f, 920.6f), new Vector3(0.05f, 0.75f, 0.05f), Quaternion.Euler(0f, 30f, 18f), J(Timber));
                Box(k.Iron, W(586.5f, gy + 0.65f, 920.5f), new Vector3(0.22f, 0.12f, 0.04f), 30f, J(Iron * 1.6f));
                for (int i = 0; i < 9; i++) Box(k.Wood, W(587.8f + R(-0.6f, 0.9f), gy + 0.06f + (i / 4) * 0.1f, 921.3f + R(-0.5f, 0.6f)), new Vector3(0.12f, 0.1f, 0.5f), R(0f, 180f), J(CutWood * 0.9f, 0.08f));
            }
            Cord(590f, 927.5f, 0f, 9f, 1.5f);
            Cord(585f, 908f, 90f, 4f, 1.1f);
            // poles leant on a frame
            {
                float gy = G(595.5f, 921f);
                foreach (float s in new[] { -1f, 1f }) Solid(k.Wood, W(595.5f, gy + 0.9f, 921f + s * 1.6f), new Vector3(0.14f, 1.8f, 0.14f), 0f, J(Timber * 0.85f));
                Box(k.Wood, W(595.5f, gy + 1.75f, 921f), new Vector3(0.12f, 0.12f, 3.4f), 0f, J(Timber * 0.85f));
                for (int i = 0; i < 9; i++) BoxP(k.Wood, W(595.66f + R(0f, 0.08f), gy + 1.4f, 919.8f + i * 0.3f), new Vector3(0.08f, 3f, 0.08f), Quaternion.Euler(0f, 0f, 14f + R(-2f, 2f)), J(Timber * 1.1f, 0.06f));
            }
            // planks drying east of the house, beams leant on its wall
            Planks(615.5f, 903.5f, 0f, 5f, 6); Planks(619f, 903.5f, 0f, 4.2f, 4);
            for (int i = 0; i < 3; i++) BoxP(k.Wood, W(611.55f + i * 0.02f, G(611.6f, 900f + i * 1.3f) + 1.7f, 900f + i * 1.3f), new Vector3(0.22f, 3.6f, 0.22f), Quaternion.Euler(0f, 0f, 12f), J(Timber * 1.05f));
            // the south-east: a cart being made, wheels on a rack, a barrel half made, a ladder
            Model("supply_cart", 625.5f, 918.5f, 2.2f, 100f);
            {
                float gy = G(620.5f, 925f);
                Solid(k.Wood, W(620.5f, gy + 0.5f, 925f), new Vector3(3.6f, 0.12f, 0.14f), 0f, J(Timber * 0.85f));
                foreach (float s in new[] { -1.7f, 1.7f }) Solid(k.Wood, W(620.5f + s, gy + 0.5f, 925f), new Vector3(0.14f, 1f, 0.14f), 0f, J(Timber * 0.85f));
                for (int i = 0; i < 3; i++) Wheel(W(619.3f + i * 1.15f, gy + 0.62f, 925.35f), 0f, 0.6f, 0.1f);
                Wheel(W(623.8f, gy + 0.07f, 922.5f), 0f, 0.6f, 0.1f, true);
            }
            {
                float gy = G(627f, 925.5f);
                for (int i = 0; i < 14; i++) { float a = i * Mathf.PI * 2f / 14f; Box(k.Wood, W(627f + Mathf.Cos(a) * 0.36f, gy + 0.5f, 925.5f + Mathf.Sin(a) * 0.36f), new Vector3(0.15f, 1f, 0.04f), -a * Mathf.Rad2Deg + 90f, J(Timber * 1.2f, 0.05f)); }
                Lathe(k.Iron, W(627f, gy + 0.15f, 925.5f), 1f, new[] { 0.38f, 0f, 0.39f, 0.04f, 0f, 0.04f }, J(Iron * 1.4f), 12);
                PS2Spawn.BoxCollider(cols, W(627f, gy + 0.5f, 925.5f), new Vector3(0.8f, 1f, 0.8f), Quaternion.identity);
                Barrel(W(628.5f, gy, 927.2f), 1f); Barrel(W(628.2f, gy, 923.9f), 0.95f);
            }
            {
                float gy = G(611.4f, 905.5f);
                foreach (float s in new[] { -0.22f, 0.22f }) BoxP(k.Wood, W(611.75f, gy + 1.5f, 905.4f + s), new Vector3(0.06f, 3.1f, 0.06f), Quaternion.Euler(0f, 0f, 10f), J(Timber));
                for (int i = 0; i < 8; i++) Box(k.Wood, W(611.96f - i * 0.063f, gy + 0.3f + i * 0.36f, 905.4f), new Vector3(0.05f, 0.05f, 0.44f), 0f, J(Timber));
            }
            // the south-west: more logs come in, a heap of shavings, crates, stakes cut for a fence
            LogPile(598f, 927f, 90f, 5f, 3, 0.3f);
            LogPile(584.2f, 914f, 0f, 4.5f, 2, 0.28f);
            Mound(W(584.5f, G(584.5f, 925f), 925f), 1.3f, 0.45f, CutWood);
            Model("crates_sacks", 584.5f, 929.3f, 1.3f, 30f);
            for (int i = 0; i < 7; i++) BoxP(k.Wood, W(599.5f, G(599.5f, 919.5f) + 0.1f + (i % 2) * 0.16f, 919.5f + i * 0.28f), new Vector3(0.12f, 0.12f, 2.4f), Quaternion.Euler(0f, 90f + R(-5f, 5f), 0f), J(Timber * 1.1f, 0.06f));
            // the north of the yard: a saw pit with a log over it, squared beams stacked to season, planks, the bark stripped
            {
                float gy = G(590f, 892.5f);
                Box(k.Dark, W(590f, gy + 0.03f, 892.5f), new Vector3(4.4f, 0.02f, 1.1f), 0f, J(new Color(0.2f, 0.16f, 0.12f)));
                foreach (float s in new[] { -0.68f, 0.68f }) Solid(k.Wood, W(590f, gy + 0.1f, 892.5f + s), new Vector3(4.8f, 0.2f, 0.24f), 0f, J(Timber * 0.8f));
                foreach (float x in new[] { -1.6f, 1.6f }) Box(k.Wood, W(590f + x, gy + 0.3f, 892.5f), new Vector3(0.22f, 0.2f, 1.8f), 0f, J(Timber * 0.8f));
                LogP(W(590f, gy + 0.68f, 892.5f), 90f, 5.5f, 0.3f);
                Box(k.Iron, W(589.2f, gy + 0.75f, 892.5f), new Vector3(0.4f, 1.9f, 0.03f), 0f, J(new Color(0.62f, 0.62f, 0.64f))); // the pit saw, upright in its cut
                Box(k.Wood, W(589.2f, gy + 1.72f, 892.5f), new Vector3(0.7f, 0.06f, 0.06f), 0f, J(Timber));
                Mound(W(588f, gy, 894f), 0.8f, 0.1f, CutWood);
            }
            {
                float gy = G(600f, 890.5f);
                for (int l = 0; l < 3; l++)
                {
                    for (int i = 0; i < 5 - (l == 2 ? 1 : 0); i++) Box(k.Wood, W(600f + R(-0.15f, 0.15f), gy + 0.19f + l * 0.32f, 889.86f + i * 0.32f + (l == 2 ? 0.16f : 0f)), new Vector3(5.5f, 0.26f, 0.26f), 0f, J(CutWood * 0.85f, 0.06f));
                    foreach (float s in new[] { -2.2f, 0f, 2.2f }) Box(k.Wood, W(600f + s, gy + 0.03f + l * 0.32f, 890.5f), new Vector3(0.1f, 0.06f, 1.8f), 0f, J(Timber * 0.7f));
                }
                PS2Spawn.BoxCollider(cols, W(600f, gy + 0.5f, 890.5f), new Vector3(5.6f, 1f, 1.7f), Quaternion.identity);
            }
            Planks(586.5f, 893f, 0f, 4f, 5); Planks(606.5f, 894.6f, 90f, 4.5f, 3);
            Mound(W(595.5f, G(595.5f, 889.3f), 889.3f), 1f, 0.35f, Bark);
            LogPile(584.6f, 901.5f, 0f, 4.5f, 2, 0.26f);
            // south of the house: more logs, planks, a beam on sawhorses, crates; a cord by the east fence
            LogPile(608f, 928.6f, 90f, 5.5f, 3, 0.3f);
            Planks(613f, 921.5f, 0f, 4.5f, 5);
            {
                float gy = G(605f, 921f);
                Sawhorse(W(603.6f, gy, 921f), 90f); Sawhorse(W(606.4f, gy, 921f), 90f);
                Box(k.Wood, W(605f, gy + 0.95f, 921f), new Vector3(4.2f, 0.24f, 0.24f), 0f, J(CutWood * 0.9f));
                Box(k.Iron, W(605.9f, gy + 1.09f, 921f), new Vector3(0.16f, 0.05f, 0.08f), 20f, J(Iron * 1.6f)); // an adze left on it
                Mound(W(605f, gy, 921.4f), 1.2f, 0.12f, CutWood);
            }
            {
                float gy = G(616f, 909.2f);
                Sawhorse(W(614.8f, gy, 909.2f), 90f); Sawhorse(W(617.2f, gy, 909.2f), 90f);
                Box(k.Wood, W(616f, gy + 0.86f, 909.2f), new Vector3(3.6f, 0.06f, 0.4f), 0f, J(CutWood));
                Mound(W(616f, gy, 909.6f), 0.9f, 0.1f, CutWood);
            }
            Model("crates_sacks", 616.5f, 928.4f, 1.3f, 70f);
            Barrel(W(602.5f, G(602.5f, 929.5f), 929.5f), 1f);
            Cord(628.6f, 909.5f, 90f, 4.5f, 1.2f);
            // a fence of wood round the yard: the gate north to the high street (the carts come in there), a gate east;
            // paths from each to the street and the alley, the north one going on to the house's door
            YardFence(582f, 887f, 630f, 931f, (2, 620.5f, 626.5f), (1, 897.6f, 901f));
            Color path = new Color(0.58f, 0.52f, 0.44f);
            Pave(621.5f, 883.5f, 625.5f, 915.5f, path, 0.05f); Pave(606f, 912.5f, 621.5f, 915.5f, path, 0.05f);
            Pave(625.5f, 897.8f, 632.5f, 900.8f, path, 0.05f);
            foreach (float x in new[] { 619.8f, 627.2f }) GProp("torch_ground", x, 886f, 0f);
            foreach (float y in new[] { 896.6f, 902f }) GProp("torch_ground", 629f, y, 0f);
            GProp("torch_ground", 617.5f, 911.5f, 0f);
            GProp("bench_wood", 607.5f, 907.6f, 180f);
        }

        /// <summary>Green outside the workshops' fences, up to 6 m from them: lawn, olives, pines and cypresses, bushes, tufts and
        /// flowers, on the ground nothing else has: not the streets, the paths to the gates, the map's houses, its things or its
        /// painted floors, the ring of the rope west, the well's square south. Built after the houses and the map's things.</summary>
        static void WorkshopGreens()
        {
            // the carpenter: the ring of the rope west and its benches, the well's square south, the paths to the two gates
            YardGreens("carpenter", 582f, 887f, 630f, 931f, Rect.MinMaxRect(560f, 888f, 581.8f, 930.5f), Rect.MinMaxRect(604f, 931f, 621f, 950f), Rect.MinMaxRect(620f, 870f, 627f, 887.5f), Rect.MinMaxRect(629f, 896.8f, 650f, 901.8f));
            // the armourer: the paths south to the high street and east to the alley
            YardGreens("armorer", 577f, 686f, 633f, 724.2f, Rect.MinMaxRect(597f, 724f, 624f, 729f), Rect.MinMaxRect(632f, 709f, 661f, 715f));
        }

        static void YardGreens(string lotId, float FX0, float FY0, float FX1, float FY1, params Rect[] keepOff)
        {
            const float Band = 6f;
            // (only what is near: the strokes and the things within reach of the band)
            bool Near(float X, float Y, float pad) => X > FX0 - Band - pad && X < FX1 + Band + pad && Y > FY0 - Band - pad && Y < FY1 + Band + pad;
            var strokes = new List<ThebesMapFile.Stroke>();
            if (ThebesMapFile.Strokes != null) foreach (var st in ThebesMapFile.Strokes) if (st != null && st.pts != null && st.pts.Exists(q => Near(q.x, q.y, st.r + 2f))) strokes.Add(st);
            var painted = RasterFloors(strokes);
            var ps = new List<ThebesMapFile.Prop>();
            if (ThebesMapFile.Props != null) foreach (var p in ThebesMapFile.Props) if (Near(p.x, p.y, 12f)) ps.Add(p);
            var hs = ThebesMapFile.FixedHouses;
            var taken = new List<Vector3>();
            int trees = 0, small = 0;
            float Out(float X, float Y) { float dx = Mathf.Max(FX0 - X, X - FX1, 0f), dy = Mathf.Max(FY0 - Y, Y - FY1, 0f); return Mathf.Sqrt(dx * dx + dy * dy); }
            bool Housed(float X, float Y, float pad)
            {
                if (hs == null) return false;
                foreach (var h in hs)
                {
                    var d = new Vector2(X - h.x, -(Y - h.y));
                    if (d.sqrMagnitude > (h.w + h.d + pad * 2f + 2f) * (h.w + h.d + pad * 2f + 2f)) continue;
                    if (Mathf.Abs(Vector2.Dot(d, Ax(h.yaw))) < h.w * 0.5f + 0.4f + pad && Mathf.Abs(Vector2.Dot(d, Fw(h.yaw))) < h.d * 0.5f + 0.4f + pad) return true;
                }
                return false;
            }
            bool Ground(float X, float Y, float pad)
            {
                float o = Out(X, Y);
                if (o < 0.5f + pad || o > Band) return false;
                foreach (var kr in keepOff) if (X > kr.xMin - pad && X < kr.xMax + pad && Y > kr.yMin - pad && Y < kr.yMax + pad) return false;
                if (ThebesGen.RoadDist(X, Y, out _) < 0.6f + pad) return false;
                if (ThebesGen.CityDepth(X, Y) < 5f) return false;
                foreach (var l in ThebesGen.Lots)
                    if (l.Id != lotId && Mathf.Abs(X - l.C.x) < l.Half.x + pad && Mathf.Abs(Y - l.C.y) < l.Half.y + pad) return false;
                if (painted.ContainsKey(((long)Mathf.FloorToInt(X / FloorCell) << 32) | (uint)Mathf.FloorToInt(Y / FloorCell))) return false;
                if (Housed(X, Y, pad)) return false;
                return true;
            }
            bool Room(float X, float Y, float r)
            {
                if (!Ground(X, Y, r)) return false;
                foreach (var p in ps) if ((new Vector2(p.x - X, p.y - Y)).magnitude < r + ThebesMapFile.PropRadius(p) + 0.4f) return false;
                foreach (var t in taken) if ((new Vector2(t.x - X, t.y - Y)).magnitude < r + t.z) return false;
                return true;
            }
            // the lawn: every metre square whose middle is free ground
            LawnWhere(lotId + "_green", Mathf.FloorToInt(FX0 - Band), Mathf.CeilToInt(FX1 + Band), Mathf.FloorToInt(FY0 - Band), Mathf.CeilToInt(FY1 + Band), (x, y) => Ground(x, y, -0.4f) && !(ps.Exists(p => p.kind != "grass_tuft" && p.kind != "flowers" && (new Vector2(p.x - x, p.y - y)).magnitude < ThebesMapFile.PropRadius(p) * 0.5f)));
            // the trees: on a jittered grid, the bigger where there is room, cypresses in the narrow strips
            for (float y = FY0 - Band + 0.5f; y < FY1 + Band; y += 3.2f)
                for (float x = FX0 - Band + 1f; x < FX1 + Band; x += 3.2f)
                {
                    float jx = x + R(-1.2f, 1.2f), jy = y + R(-1.2f, 1.2f);
                    if (R(0f, 1f) < 0.15f) continue;
                    string kind; float tall, r;
                    float roll = R(0f, 1f);
                    if (Room(jx, jy, 2.2f) && roll < 0.55f) { kind = roll < 0.4f ? "olive_tree" : "pine_tree"; tall = kind == "olive_tree" ? R(4.2f, 5.6f) : R(7f, 9f); r = 2.2f; }
                    else if (Room(jx, jy, 0.9f) && roll < 0.8f) { kind = "cypress_tree"; tall = R(6.5f, 9f); r = 0.9f; }
                    else if (Room(jx, jy, 0.7f)) { kind = "greek_bush"; tall = R(1.1f, 1.7f); r = 0.7f; }
                    else continue;
                    if (ModelProps.Spawn(models, kind, ThebesGen.At(jx, jy, -0.15f), tall, R(0f, 360f), null, true, 0.006f) != null) trees++;
                    taken.Add(new Vector3(jx, jy, r));
                }
            // tufts of grass and flowers about the lawn, a few bushes more
            for (int i = 0; i < 260; i++)
            {
                float x = R(FX0 - Band, FX1 + Band), y = R(FY0 - Band, FY1 + Band);
                float roll = R(0f, 1f);
                if (roll < 0.15f)
                {
                    if (!Room(x, y, 0.6f)) continue;
                    ModelProps.Spawn(models, "greek_bush", ThebesGen.At(x, y, -0.15f), R(0.9f, 1.4f), R(0f, 360f), null, true, 0.006f);
                    taken.Add(new Vector3(x, y, 0.6f)); small++;
                }
                else if (roll < 0.35f)
                {
                    if (!Room(x, y, 0.3f)) continue;
                    ThebesProps.Build(models, "flowers", W(x, G(x, y) - 0.03f, y), ThebesProps.Tall("flowers") * R(0.8f, 1.2f), R(0f, 360f));
                    taken.Add(new Vector3(x, y, 0.3f)); small++;
                }
                else
                {
                    if (!Room(x, y, 0.25f)) continue;
                    ModelProps.Spawn(models, "grass_tuft", ThebesGen.At(x, y, -0.15f), R(0.4f, 0.7f), R(0f, 360f), null, false, 0.012f);
                    taken.Add(new Vector3(x, y, 0.25f)); small++;
                }
            }
            Debug.Log($"[TEB] the {lotId}'s green: {trees} trees and bushes, {small} tufts, flowers and bushes");
        }

        // ------------------------------------------------------------------ the pieces
        /// <summary>A floor of slabs round a house (its plan box), <paramref name="wide"/> metres out of its walls, following the
        /// ground; a low kerb of darker stone at its edge.</summary>
        static void Apron(float X0, float Y0, float X1, float Y1, float wide)
        {
            Color c = new Color(0.63f, 0.58f, 0.51f);
            float a = X0 - wide, b = X1 + wide, n = Y0 - wide, s = Y1 + wide;
            Pave(a, n, b, Y0, c, 0.07f, 1f); Pave(a, Y1, b, s, c, 0.07f, 1f);
            Pave(a, Y0, X0, Y1, c, 0.07f, 1f); Pave(X1, Y0, b, Y1, c, 0.07f, 1f);
            void Kerb(float ax, float ay, float bx, float by)
            {
                bool alongX = Mathf.Abs(bx - ax) > Mathf.Abs(by - ay);
                float len = Mathf.Max(Mathf.Abs(bx - ax), Mathf.Abs(by - ay));
                int m = Mathf.Max(1, Mathf.CeilToInt(len));
                for (int i = 0; i < m; i++)
                {
                    float t0 = (float)i / m, t1 = (float)(i + 1) / m, tm = (t0 + t1) * 0.5f;
                    float g0 = G(Mathf.Lerp(ax, bx, t0), Mathf.Lerp(ay, by, t0)), g1 = G(Mathf.Lerp(ax, bx, t1), Mathf.Lerp(ay, by, t1));
                    float top = Mathf.Max(g0, g1) + 0.1f, bot = Mathf.Min(g0, g1) - 0.12f;
                    float x = Mathf.Lerp(ax, bx, tm), y = Mathf.Lerp(ay, by, tm), l = len / m + 0.02f;
                    Box(k.Stone, W(x, (top + bot) * 0.5f, y), alongX ? new Vector3(l, top - bot, 0.24f) : new Vector3(0.24f, top - bot, l), 0f, J(WallStone * 0.78f, 0.05f));
                }
            }
            Kerb(a, n, b, n); Kerb(a, s, b, s); Kerb(a, n, a, s); Kerb(b, n, b, s);
        }

        /// <summary>A wooden fence round a plan box, in 2 m lengths, leaving the gaps given: (side, from, to), the side 0 south
        /// (Y1), 1 east (X1), 2 north (Y0), 3 west (X0); a post either side of each gap.</summary>
        static void YardFence(float X0, float Y0, float X1, float Y1, params (int side, float a, float b)[] gaps)
        {
            bool Open(int side, float t) { foreach (var g in gaps) if (g.side == side && t > g.a && t < g.b) return true; return false; }
            void Run(int side, float a, float b, float fixedC, bool alongX)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / 2f)); float l = (b - a) / n;
                for (int i = 0; i < n; i++)
                {
                    float t = a + (i + 0.5f) * l;
                    if (Open(side, t)) continue;
                    if (alongX) GProp("fence_wood", t, fixedC, 0f); else GProp("fence_wood", fixedC, t, 90f);
                }
            }
            Run(0, X0, X1, Y1, true); Run(2, X0, X1, Y0, true); Run(1, Y0, Y1, X1, false); Run(3, Y0, Y1, X0, false);
            foreach (var g in gaps)
                foreach (float t in new[] { g.a, g.b })
                {
                    float X = g.side == 0 || g.side == 2 ? t : g.side == 1 ? X1 : X0, Y = g.side == 0 ? Y1 : g.side == 2 ? Y0 : t;
                    Solid(k.Wood, W(X, G(X, Y) + 0.7f, Y), new Vector3(0.22f, 1.4f, 0.22f), 0f, J(Timber * 0.85f));
                }
        }

        /// <summary>A log lying: its axis level at <paramref name="yaw"/>, the bark in eight faces, the cut ends pale.</summary>
        static void LogP(Vector3 c, float yaw, float len, float r)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            Color b = J(Bark, 0.08f);
            BoxP(k.Wood, c, new Vector3(r * 1.66f, r * 1.66f, len), q, b);
            BoxP(k.Wood, c, new Vector3(r * 1.66f, r * 1.66f, len - 0.01f), q * Quaternion.Euler(0f, 0f, 45f), b * 0.92f);
            foreach (float s in new[] { -1f, 1f })
            {
                var e = c + q * new Vector3(0f, 0f, s * (len * 0.5f + 0.006f));
                BoxP(k.Wood, e, new Vector3(r * 1.5f, r * 1.5f, 0.02f), q, J(CutWood, 0.05f));
                BoxP(k.Wood, e, new Vector3(r * 1.5f, r * 1.5f, 0.02f), q * Quaternion.Euler(0f, 0f, 45f), J(CutWood, 0.05f));
            }
        }

        /// <summary>A pile of logs (rows narrowing up), stakes at its sides; one bumps into it.</summary>
        static void LogPile(float X, float Y, float yaw, float len, int rows, float r)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            float f = Span(X, Y, rows * r, len * 0.5f, yaw).y;
            Vector3 c = W(X, f, Y);
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < rows - i; j++)
                {
                    float x = (j - (rows - i - 1) * 0.5f) * 2f * r;
                    LogP(c + q * new Vector3(x, r + i * r * 1.73f, R(-0.15f, 0.15f)), yaw, len + R(-0.3f, 0.3f), r * R(0.92f, 1.06f));
                }
            float h = 2f * r + (rows - 1) * r * 1.73f;
            foreach (float s in new[] { -1f, 1f }) foreach (float z in new[] { -0.3f, 0.3f })
                    Box(k.Wood, c + q * new Vector3(s * (rows * r + 0.08f), h * 0.5f, z * len), new Vector3(0.1f, h + 0.2f, 0.1f), yaw, J(Timber * 0.8f));
            Col(c + Vector3.up * h * 0.5f, new Vector3(rows * 2f * r, h, len), yaw);
        }

        /// <summary>A cord of firewood: short logs stacked in a block (their ends out), <paramref name="yaw"/> its length.</summary>
        static void Cord(float X, float Y, float yaw, float len, float h)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            float f = Span(X, Y, len * 0.5f, 0.5f, yaw).y;
            Vector3 c = W(X, f, Y);
            const float r = 0.11f;
            int nx = Mathf.FloorToInt(len / (2f * r)), ny = Mathf.FloorToInt(h / (1.8f * r));
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    var p = c + q * new Vector3(-len * 0.5f + r + i * 2f * r + (j % 2) * r * 0.5f, r + j * 1.8f * r, R(-0.04f, 0.04f));
                    var qq = q * Quaternion.Euler(0f, 0f, 45f * (i % 2));
                    BoxP(k.Wood, p, new Vector3(r * 1.7f, r * 1.7f, 0.9f), qq, J(Bark, 0.1f));
                    BoxP(k.Wood, p + q * new Vector3(0f, 0f, 0.452f), new Vector3(r * 1.6f, r * 1.6f, 0.01f), qq, J(CutWood, 0.06f));
                }
            Col(c + Vector3.up * ny * 0.9f * r, new Vector3(len, ny * 1.8f * r + 0.1f, 0.9f), yaw);
        }

        /// <summary>A stack of planks on bearers, laths between the layers to let the air through.</summary>
        static void Planks(float X, float Y, float yaw, float len, int layers)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            float f = Span(X, Y, 1f, len * 0.5f, yaw).y;
            Vector3 c = W(X, f, Y);
            foreach (float z in new[] { -0.4f, 0f, 0.4f }) Box(k.Wood, c + q * new Vector3(0f, 0.08f, z * len), new Vector3(1.6f, 0.16f, 0.16f), yaw, J(Timber * 0.7f));
            for (int i = 0; i < layers; i++)
            {
                float y = 0.16f + i * 0.12f;
                for (int j = 0; j < 4; j++) Box(k.Wood, c + q * new Vector3(-0.6f + j * 0.4f, y + 0.04f, 0f), new Vector3(0.36f, 0.08f, len), yaw, J(CutWood * 0.95f, 0.06f));
                foreach (float z in new[] { -0.4f, 0f, 0.4f }) Box(k.Wood, c + q * new Vector3(0f, y + 0.1f, z * len), new Vector3(1.6f, 0.04f, 0.05f), yaw, J(Timber * 0.8f));
            }
            Col(c + Vector3.up * (0.16f + layers * 0.12f) * 0.5f, new Vector3(1.6f, 0.16f + layers * 0.12f, len), yaw);
        }

        /// <summary>A wheel standing on its edge (the axle along <paramref name="axisYaw"/>): its rim, spokes, hub; or lying flat.</summary>
        static void Wheel(Vector3 hub, float axisYaw, float r, float w, bool flat = false)
        {
            var q = flat ? Quaternion.Euler(0f, axisYaw, 90f) : Quaternion.Euler(0f, axisYaw, 0f);
            if (flat) hub += Vector3.up * 0.05f;
            const int seg = 12;
            for (int i = 0; i < seg; i++)
            {
                float a = (i + 0.5f) * 360f / seg;
                var rq = q * Quaternion.Euler(a, 0f, 0f);
                BoxP(k.Wood, hub + rq * new Vector3(0f, r, 0f), new Vector3(w, 0.09f, 2f * r * Mathf.Sin(Mathf.PI / seg) + 0.04f), rq, J(Timber * 1.05f, 0.04f));
                if (i % 2 == 0) BoxP(k.Wood, hub + rq * new Vector3(0f, r * 0.5f, 0f), new Vector3(0.05f, r, 0.05f), rq, J(Timber * 0.85f));
            }
            BoxP(k.Wood, hub, new Vector3(w * 2.2f, 0.18f, 0.18f), q, J(Timber * 0.7f));
        }

        static void Sawhorse(Vector3 foot, float yaw)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            Box(k.Wood, foot + Vector3.up * 0.82f, new Vector3(0.14f, 0.12f, 1.2f), yaw, J(Timber));
            foreach (float z in new[] { -0.5f, 0.5f }) foreach (float s in new[] { -1f, 1f })
                    BoxP(k.Wood, foot + q * new Vector3(s * 0.12f, 0.42f, z), new Vector3(0.07f, 0.88f, 0.07f), q * Quaternion.Euler(0f, 0f, s * 16f), J(Timber * 0.9f));
            Col(foot + Vector3.up * 0.44f, new Vector3(0.5f, 0.88f, 1.2f), yaw);
        }

        /// <summary>A low heap (charcoal, ore, shavings), a cone rounded.</summary>
        static void Mound(Vector3 foot, float r, float h, Color c)
        {
            Lathe(k.Dark, foot, h, new[] { r / h, 0f, r / h * 0.82f, 0.35f, r / h * 0.5f, 0.75f, 0f, 1f }, J(c, 0.04f), 10);
            if (h > 0.3f) PS2Spawn.BoxCollider(cols, foot + Vector3.up * h * 0.4f, new Vector3(r * 1.3f, h * 0.8f, r * 1.3f), Quaternion.identity);
        }

        /// <summary>The anvil on its stump: its face at 0.8 m, where the smith's hammer falls (the "act_hammer" clip).</summary>
        static void Anvil(Vector3 foot, float yaw)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            Lathe(k.Wood, foot, 0.5f, new[] { 0.55f, 0f, 0.5f, 1f, 0f, 1f }, J(Bark), 9);
            Box(k.Iron, foot + Vector3.up * 0.62f, new Vector3(0.3f, 0.24f, 0.55f), yaw, J(Iron * 1.7f));
            Box(k.Iron, foot + Vector3.up * 0.77f, new Vector3(0.36f, 0.07f, 0.7f), yaw, J(Iron * 1.9f));
            BoxP(k.Iron, foot + Vector3.up * 0.75f + q * new Vector3(0f, 0f, 0.48f), new Vector3(0.18f, 0.12f, 0.3f), q * Quaternion.Euler(-12f, 0f, 0f), J(Iron * 1.7f));
            Box(k.Iron, foot + Vector3.up * 0.825f + q * new Vector3(-0.08f, 0f, 0.05f), new Vector3(0.3f, 0.025f, 0.04f), yaw + 90f, new Color(1f, 0.45f, 0.12f)); // the hot bar
            Col(foot + Vector3.up * 0.42f, new Vector3(0.6f, 0.84f, 0.75f), yaw);
        }

        /// <summary>Where a smith stands to hammer at the anvil whose foot is given, facing face: the anvil a little to
        /// his right, under the hammer's fall.</summary>
        static void SmithAt(string mark, Vector3 anvil, Vector3 face)
        {
            face.y = 0f; face.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, face);
            Marks[mark] = anvil - face * 0.9f - right * 0.3f + Vector3.up * 0.05f; Faces[mark] = face;
            Debug.Log($"[TEB] {mark} hammers at plan ({ThebesGen.PX(Marks[mark].x):0.0}, {ThebesGen.PY(Marks[mark].z):0.0})");
        }

        static void Grindstone(Vector3 foot, float yaw)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            foreach (float s in new[] { -0.32f, 0.32f }) Box(k.Wood, foot + q * new Vector3(s, 0.5f, 0f), new Vector3(0.09f, 1f, 0.09f), yaw, J(Timber));
            Box(k.Wood, foot + Vector3.up * 0.05f, new Vector3(0.9f, 0.1f, 0.5f), yaw, J(Timber * 0.8f));
            var c = foot + Vector3.up * 0.75f;
            Disc(k.Dark, c, q * Quaternion.Euler(0f, 90f, 0f), 0.42f, 0.16f, J(new Color(0.62f, 0.58f, 0.5f)), 18);
            Box(k.Iron, c, new Vector3(0.9f, 0.05f, 0.05f), yaw, J(Iron * 1.5f));
            Box(k.Wood, c + q * new Vector3(0.48f, -0.12f, 0f), new Vector3(0.05f, 0.3f, 0.05f), yaw, J(Timber));
            Col(foot + Vector3.up * 0.6f, new Vector3(0.8f, 1.2f, 0.9f), yaw);
        }

        /// <summary>A round shield: bronze or painted, its boss; <paramref name="q"/> turns its face.</summary>
        static void Shield(Vector3 c, Quaternion q, float r, Color col)
        {
            Disc(k.Iron, c, q, r, 0.05f, col, 18);
            Disc(k.Iron, c + q * Vector3.forward * 0.04f, q, r * 0.2f, 0.05f, J(Bronze * 1.15f), 10);
            Disc(k.Iron, c + q * Vector3.forward * 0.005f, q, r * 1.03f, 0.03f, J(Bronze * 0.9f), 18); // the bronze rim
        }

        /// <summary>A round slab (shield, millstone): its faces across <paramref name="q"/>'s forward, <paramref name="t"/> thick.</summary>
        static void Disc(MeshBuilder b, Vector3 c, Quaternion q, float r, float t, Color col, int seg = 16)
        {
            Vector3 n = q * Vector3.forward, u = q * Vector3.right, v = q * Vector3.up;
            foreach (float side in new[] { 1f, -1f })
            {
                var cc = c + n * (side * t * 0.5f);
                int m = b.Add(cc, n * side, new Vector2(0.5f, 0.5f), col);
                for (int i = 0; i < seg; i++)
                {
                    float a = i * Mathf.PI * 2f / seg;
                    b.Add(cc + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * r, n * side, new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f), col);
                }
                for (int i = 0; i < seg; i++) { int a0 = m + 1 + i, a1 = m + 1 + (i + 1) % seg; if (side > 0f) b.Tri(m, a0, a1); else b.Tri(m, a1, a0); }
            }
            Color rim = col * 0.85f; rim.a = 1f;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                Vector3 d0 = u * Mathf.Cos(a0) + v * Mathf.Sin(a0), d1 = u * Mathf.Cos(a1) + v * Mathf.Sin(a1), dn = (d0 + d1).normalized;
                int s0 = b.Add(c + d0 * r + n * t * 0.5f, dn, new Vector2(0f, 0f), rim);
                b.Add(c + d1 * r + n * t * 0.5f, dn, new Vector2(1f, 0f), rim);
                b.Add(c + d1 * r - n * t * 0.5f, dn, new Vector2(1f, 1f), rim);
                b.Add(c + d0 * r - n * t * 0.5f, dn, new Vector2(0f, 1f), rim);
                b.Quad(s0, s0 + 1, s0 + 2, s0 + 3); b.Quad(s0, s0 + 3, s0 + 2, s0 + 1);
            }
        }

        /// <summary>A suit of armour on its stand: the cuirass, the crested helmet, a shield leant at its foot.</summary>
        static void ArmorStand(Vector3 foot, float yaw)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            Box(k.Wood, foot + Vector3.up * 0.04f, new Vector3(0.7f, 0.08f, 0.12f), yaw, J(Timber * 0.8f));
            Box(k.Wood, foot + Vector3.up * 0.04f, new Vector3(0.12f, 0.08f, 0.7f), yaw, J(Timber * 0.8f));
            Box(k.Wood, foot + Vector3.up * 0.8f, new Vector3(0.08f, 1.6f, 0.08f), yaw, J(Timber));
            Box(k.Wood, foot + Vector3.up * 1.45f, new Vector3(0.55f, 0.06f, 0.06f), yaw, J(Timber));
            Lathe(k.Iron, foot + Vector3.up * 0.9f, 0.6f, new[] { 0.3f, 0f, 0.35f, 0.4f, 0.37f, 0.75f, 0.28f, 1f, 0f, 1f }, J(Bronze), 10);
            Lathe(k.Iron, foot + Vector3.up * 1.52f, 0.32f, new[] { 0.5f, 0f, 0.56f, 0.4f, 0.45f, 0.85f, 0f, 1f }, J(Bronze * 1.05f), 9);
            Box(k.Cloth, foot + Vector3.up * 1.92f, new Vector3(0.05f, 0.18f, 0.38f), yaw, J(new Color(0.62f, 0.14f, 0.12f)));
            Shield(foot + q * new Vector3(0f, 0.42f, 0.3f), q * Quaternion.Euler(-14f, 0f, 0f), 0.42f, J(R(0f, 1f) < 0.5f ? Bronze : new Color(0.55f, 0.16f, 0.12f)));
            Col(foot + Vector3.up * 0.95f, new Vector3(0.6f, 1.9f, 0.6f), yaw);
        }

        /// <summary>A rail with shields leant against it, the city's emblems painted on some.</summary>
        static void ShieldRail(float X, float Y, float yaw)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            float f = G(X, Y);
            Vector3 c = W(X, f, Y);
            foreach (float s in new[] { -1.6f, 1.6f }) Solid(k.Wood, c + q * new Vector3(s, 0.45f, 0f), new Vector3(0.1f, 0.9f, 0.1f), yaw, J(Timber));
            Box(k.Wood, c + q * new Vector3(0f, 0.85f, 0f), new Vector3(3.4f, 0.08f, 0.08f), yaw, J(Timber));
            Color[] paint = { Bronze, new Color(0.62f, 0.14f, 0.12f), new Color(0.2f, 0.28f, 0.5f), new Color(0.86f, 0.8f, 0.66f), Bronze };
            for (int i = 0; i < 5; i++) Shield(c + q * new Vector3(-1.2f + i * 0.6f, 0.46f, 0.12f + i * 0.09f), q * Quaternion.Euler(-14f + i * 2f, 0f, 0f), 0.44f, J(paint[i]));
        }

        /// <summary>A post to try a blade on: the stake, its arms, an old shield hung on it, hacked.</summary>
        static void Pell(float X, float Y, float yaw)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            float f = G(X, Y);
            Vector3 c = W(X, f, Y);
            Solid(k.Wood, c + Vector3.up * 0.95f, new Vector3(0.22f, 1.9f, 0.22f), yaw, J(Timber * 0.9f));
            Box(k.Wood, c + Vector3.up * 1.35f, new Vector3(1.1f, 0.12f, 0.12f), yaw, J(Timber * 0.85f));
            Lathe(k.Cloth, c + Vector3.up * 1.55f, 0.35f, new[] { 0.5f, 0f, 0.55f, 0.5f, 0f, 1f }, J(Burlap));
            Shield(c + q * new Vector3(0f, 1f, 0.16f), q, 0.4f, J(new Color(0.5f, 0.4f, 0.3f)));
            for (int i = 0; i < 4; i++) Box(k.Dark, c + q * new Vector3(0f, 0.5f + i * 0.3f, 0.115f), new Vector3(0.16f, 0.015f, 0.01f), yaw + R(-30f, 30f), new Color(0.3f, 0.22f, 0.15f));
        }
    }
}

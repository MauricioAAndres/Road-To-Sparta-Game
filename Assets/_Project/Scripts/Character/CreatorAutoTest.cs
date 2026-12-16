using System.Collections;
using System.IO;
using UnityEngine;

namespace Gladiator.Character
{
    /// <summary>
    /// "-autotest" for the creator: checks the rig is the 30-joint SOMA skeleton, drives every tab, takes
    /// screenshots of extreme and random bodies, then finishes with a fixed gladiator and hands over to the ludus
    /// (where TrainingAutoTest continues the usual 4-day loop with that character).
    /// </summary>
    public class CreatorAutoTest : MonoBehaviour
    {
        CreatorBootstrap boot;

        public void Init(CreatorBootstrap b) { boot = b; }

        static void Log(string s) { Debug.Log("[CREATOR] " + s); }

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }

        static IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(Path.GetDirectoryName(Application.dataPath), "autotest_" + name + ".png");
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            Log("SCREENSHOT " + path);
        }

        void Describe(string tag)
        {
            var r = boot.Rig;
            var a = boot.Look;
            Log($"{tag}: tris={r.Triangles} H={r.Height:0.00}m fem={a.Femininity:0.00} mus={a.Muscle:0.00} fat={a.Fat:0.00} " +
                $"hair={a.HairStyle} beard={a.Beard} outfit={a.Outfit} armor={a.Armor} helmet={a.Helmet} submeshes={r.Renderer.sharedMesh.subMeshCount}");
        }

        void SetAll(float v)
        {
            var a = boot.Look;
            a.Height = a.Muscle = a.Fat = a.Shoulders = a.LegLength = a.ArmLength = v;
            a.HeadSize = a.Jaw = a.Nose = a.Neck = v;
            boot.Rebuild();
        }

        IEnumerator Start()
        {
            yield return Wait(1.0f);
            var rig = boot.Rig;
            bool soma = rig.Bones.Length == SomaSkeleton.Count;
            for (int i = 0; soma && i < SomaSkeleton.Count; i++) soma &= rig.Bones[i].name == SomaSkeleton.Names[i];
            Log($"RIG joints={rig.Bones.Length} somaNamesMatch={soma} root={rig.Bones[0].name} smrBones={rig.Renderer.bones.Length}");
            Describe("DEFAULT");
            Log($"CLIPS usingMotionBricks={boot.UsingClips} clips={MotionLibrary.Load().Count}");
            yield return Shot("c01_default");
            // the new game's default hero (CharacterAppearance.Default), from the front, 3/4, the back and the side
            {
                var lk = boot.Look; var keep0 = lk.Clone();
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(CharacterAppearance.Default()), lk);
                boot.Rebuild(); boot.Yaw = 0f; yield return Wait(0.6f); yield return Shot("c00_ref");
                boot.Yaw = 30f; yield return Wait(0.4f); yield return Shot("c00_ref30");
                boot.Yaw = 180f; yield return Wait(1.6f); yield return Shot("c00_ref180");
                boot.Yaw = 80f; yield return Wait(0.4f); yield return Shot("c00_ref80");
                foreach (int y in new[] { 90, -90 }) { boot.Yaw = y; yield return Wait(1.6f); yield return Shot("c00_lado" + y); }
                // and bare-chested: the shoulders, the arms hanging
                lk.Shirt = 0; boot.Rebuild();
                foreach (int y in new[] { 0, 35, 80, 180 }) { boot.Yaw = y; yield return Wait(0.6f); yield return Shot("c00_torso" + y); }
                lk.Shirt = CharacterAppearance.Default().Shirt; boot.Rebuild();
                boot.Menu.SetTab(2); boot.Yaw = 0f; yield return Wait(0.6f); yield return Shot("c00_cara");
                if (AuthoredBody.Head != null) Log($"MARKS mouth={AuthoredBody.Mark("Mouth"):F3} eye={AuthoredBody.Mark("LeftEye"):F3} brow={AuthoredBody.Mark("LeftBrow"):F3} center={AuthoredBody.Head.Center:F3} H={AuthoredBody.Head.H:F3}");
                boot.Yaw = 35f; yield return Wait(0.4f); yield return Shot("c00_cara35");
                boot.Menu.SetTab(0);
                // "-hairtest": every hair and beard of the hero, close by, in a fair colour (what stays black shows), then out
                if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-hairtest") >= 0)
                {
                    boot.Menu.SetTab(2); lk.HairColor = 3;
                    for (int h = 0; h < CharacterAppearance.HairStyles.Length; h++)
                    {
                        lk.HairStyle = h; lk.Beard = h % 4; boot.Rebuild();
                        foreach (int y in new[] { 0, 60, 180 }) { boot.Yaw = y; yield return Wait(0.9f); yield return Shot($"pelo{h}_{y}"); }
                    }
                    lk.HairStyle = 1; lk.HairColor = 1; lk.Beard = 3; boot.Rebuild();
                    foreach (int y in new[] { 0, 60, 90 }) { boot.Yaw = y; yield return Wait(0.9f); yield return Shot($"barba3_{y}"); }
                    Log("HAIRTEST DONE"); Application.Quit(0); yield break;
                }
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(keep0), lk); boot.Rebuild(); boot.Yaw = 0f;
            }

            // Drive the real menu: next tab, move rows, step values.
            var menu = boot.Menu;
            menu.SetTab(0);
            menu.SelectRow(2); menu.Step(1); menu.Step(1); // muscle +10%
            yield return null;
            Describe("MENU_MUSCLE+");

            SetAll(0f);
            yield return Wait(0.3f);
            Describe("ALL_MIN");
            yield return Shot("c02_min");
            SetAll(1f);
            yield return Wait(0.3f);
            Describe("ALL_MAX");
            yield return Shot("c03_max");

            for (int k = 0; k < 3; k++)
            {
                CreatorBootstrap.CopyInto(CharacterAppearance.Random(new System.Random(1234 + k * 77)), boot.Look);
                boot.Rebuild();
                boot.Yaw = 20f + k * 50f;
                yield return Wait(0.4f);
                Describe("RANDOM" + k);
                yield return Shot("c0" + (4 + k) + "_random");
            }

            // Head tab close-up with long hair and beard, then a helmet.
            var look = boot.Look;
            look.Femininity = 0f; look.HairStyle = 5; look.Beard = 3; look.HairColor = 3; look.Helmet = false; look.Nose = 0.8f; look.Jaw = 0.8f;
            boot.Rebuild();
            menu.SetTab(1);
            boot.Yaw = 25f;
            yield return Wait(1.2f);
            Describe("HEAD_HAIR");
            yield return Shot("c07_head");
            // Head and body the same skin, every tone (the body's painted texture and the head's are tinted alike).
            {
                int tone0 = look.SkinTone, shirtT = look.Shirt;
                look.Shirt = 4;
                for (int k = 0; k < CharacterAppearance.SkinTones.Length; k += 2)
                {
                    look.SkinTone = k; boot.Rebuild();
                    yield return Wait(0.3f);
                    yield return Shot("c07_piel" + k);
                }
                look.SkinTone = tone0; look.Shirt = shirtT; boot.Rebuild();
            }
            // The face on its own (the CARA tab, its camera): bald and shaven from the front and the side, then each of the
            // head editor's sliders at its ends, then hair and beard over a changed face.
            {
                var keep = look.Clone();
                menu.SetTab(2);
                look.HairStyle = 0; look.Beard = 0; look.Helmet = false;
                void Mid(CharacterAppearance l) { l.FaceWidth = l.FaceShape = l.Cheeks = l.Cheekbones = l.Jaw = l.Chin = l.Nose = l.NoseWidth = l.Lips = l.Ears = 0.5f; }
                var shots = new (string name, float yaw, System.Action<CharacterAppearance> set)[]
                {
                    ("frente", 0f, l => { }), ("lado", 80f, l => { }),
                    ("ancho0", 0f, l => l.FaceWidth = 0f), ("ancho1", 0f, l => l.FaceWidth = 1f),
                    ("forma0", 0f, l => l.FaceShape = 0f), ("forma1", 0f, l => l.FaceShape = 1f),
                    ("mejillas0", 20f, l => l.Cheeks = 0f), ("mejillas1", 20f, l => l.Cheeks = 1f),
                    ("pomulos1", 20f, l => l.Cheekbones = 1f), ("mandibula0", 20f, l => l.Jaw = 0f), ("mandibula1", 20f, l => l.Jaw = 1f),
                    ("menton0", 70f, l => l.Chin = 0f), ("menton1", 70f, l => l.Chin = 1f),
                    ("nariz0", 30f, l => l.Nose = 0f), ("nariz1", 30f, l => l.Nose = 1f), ("narizancha", 0f, l => l.NoseWidth = 1f),
                    ("labios1", 20f, l => l.Lips = 1f), ("orejas1", 20f, l => l.Ears = 1f),
                    ("pelo", 30f, l => { l.FaceWidth = 1f; l.Cheeks = 1f; l.HairStyle = 1; l.Beard = 2; }),
                    ("melena", 150f, l => { l.FaceShape = 0f; l.HairStyle = 5; l.Beard = 3; }),
                };
                foreach (var s in shots)
                {
                    Mid(look); look.HairStyle = 0; look.Beard = 0;
                    s.set(look);
                    boot.Rebuild(); boot.Yaw = s.yaw;
                    yield return Wait(0.6f);
                    yield return Shot("c07_cara_" + s.name);
                }
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(keep), look); boot.Rebuild();
                menu.SetTab(1);
            }
            // The tunic's neckline from the front and from above, short and long tunic.
            int shirt0 = look.Shirt, beard0 = look.Beard; look.Beard = 0;
            foreach (int sh in new[] { 1, 2, 3, 4, 5 })
            {
                look.Shirt = sh; boot.Rebuild(); boot.Yaw = 0f;
                yield return Wait(0.5f);
                yield return Shot("c07_tunica" + sh);
            }
            // The tunic's back and shoulders from the side and behind, whole body.
            menu.SetTab(0);
            foreach (int sh in new[] { 1, 2, 3, 5 })
            {
                look.Shirt = sh; boot.Rebuild(); boot.Yaw = 0f;
                yield return Wait(1.0f);
                yield return Shot("c07_cuerpo" + sh);
            }
            // The arms and hands at rest, short tunic over the loincloth (nothing hiding the hands), front and side.
            {
                int pants0 = look.Pants;
                look.Shirt = 1; look.Pants = 0; boot.Rebuild();
                foreach (float yaw in new[] { 0f, 90f })
                {
                    boot.Yaw = yaw;
                    yield return Wait(1.0f);
                    yield return Shot("c07_manos" + (int)yaw);
                }
                look.Pants = pants0;
            }
            // Phase 1 of the tunic's silhouette: a slim test body (low weight, medium muscle, natural shoulders),
            // the tunic as it was and as it is now, front/side/back and walking, running, a light attack.
            {
                float fat0 = look.Fat, mus0 = look.Muscle, shw0 = look.Shoulders, shh0b = look.ShoulderHeight; int pants0 = look.Pants;
                look.Fat = 0.1f; look.Muscle = 0.5f; look.Shoulders = 0.45f; look.ShoulderHeight = 0.3f; look.Shirt = 1; look.Pants = 0;
                // "antes" / "nuevo": the thighs under the skirt in skin / in the skirt's cloth
                // the still views of both first: some clips (a roll) leave the preview off its spot afterwards
                foreach (bool ss in new[] { false, true })
                {
                    HumanoidBuilder.ThighUnderSkirt = ss;
                    string tag = ss ? "nuevo" : "antes";
                    boot.Rebuild();
                    foreach (float yaw in new[] { 0f, 90f, 180f })
                    {
                        boot.Yaw = yaw;
                        yield return Wait(1.0f);
                        yield return Shot("f1_" + tag + "_" + (int)yaw);
                    }
                }
                foreach (bool ss in new[] { false, true })
                {
                    HumanoidBuilder.ThighUnderSkirt = ss;
                    string tag = ss ? "nuevo" : "antes";
                    boot.Rebuild();
                    foreach (int i in new[] { 1, 2, 6, 7, 13, 16, 20, 11, 5 })
                    {
                        boot.SetPreviewAnim(i); boot.Yaw = 70f;
                        yield return Wait(1.2f);
                        yield return Shot("f1_" + tag + "_anim" + i);
                    }
                    boot.SetPreviewAnim(0);
                }
                // every attack clip held at the end of its wind-up, mid-strike and the end of the strike (choosing combo blows)
                if (System.Environment.GetCommandLineArgs().Length > 0)
                {
                    boot.SetPreviewAnim(6);
                    boot.Yaw = 40f;
                    foreach (var name in new[] { "sword_light", "attack_light", "sword_heavy", "attack_heavy", "h2_light", "h2_heavy", "dual_left", "dual_heavy", "spear_light", "spear_heavy", "spear2_light", "spear2_heavy", "trident2_light", "trident2_heavy", "trident_heavy" })
                    {
                        var c = MotionLibrary.Get(name);
                        if (c == null) { Log("CLIP missing " + name); continue; }
                        float m0 = c.Marker(0, 0.33f), m1 = c.Marker(1, 0.55f);
                        Log($"CLIP {name} dur={c.Duration:F2} m0={m0:F2} m1={m1:F2}");
                        boot.Poser.PreviewAction = name;
                        int k = 0;
                        foreach (float ft in new[] { m0, (m0 + m1) * 0.5f, m1 })
                        {
                            boot.Poser.PreviewFreeze = ft;
                            yield return Wait(k == 0 ? 0.7f : 0.3f);
                            yield return Shot("clip_" + name + "_" + k++);
                        }
                    }
                    boot.Poser.PreviewFreeze = null;
                    boot.SetPreviewAnim(0);
                }
                // the player's own look ("Espartaco": head well forward, shoulders rolled forward), the neck in profile
                {
                    var keep = JsonUtility.ToJson(look);
                    JsonUtility.FromJsonOverwrite("{\"Posture\":0.556,\"ShoulderBack\":0.2,\"ShoulderHeight\":0.3,\"Muscle\":0.5,\"Fat\":0.25,\"Shoulders\":0.5,\"Beard\":2,\"HairColor\":1,\"SkinTone\":2,\"Shirt\":1,\"Pants\":1,\"Shoes\":1,\"ClothColor\":1,\"Height\":0.5,\"Femininity\":0,\"HairStyle\":1,\"Neck\":0.5,\"NeckLength\":0.5}", look);
                    boot.Rebuild();
                    foreach (float yaw in new[] { 90f, 270f, 180f, 0f })
                    {
                        boot.Yaw = yaw;
                        yield return Wait(1.0f);
                        yield return Shot("f5_jugador_" + (int)yaw);
                    }
                    // the same man leaner and stronger (GRASA 0, MUSCULO 0.85, HOMBROS 0.8), from the front
                    {
                        float f0 = look.Fat, m0 = look.Muscle, s0 = look.Shoulders;
                        look.Fat = 0f; look.Muscle = 0.85f; look.Shoulders = 0.8f; boot.Rebuild(); boot.Yaw = 0f;
                        yield return Wait(1.0f);
                        yield return Shot("f8_guerrero_magro");
                        look.Fat = f0; look.Muscle = m0; look.Shoulders = s0; boot.Rebuild();
                    }
                    // the sleeveless tunic close up (the shoulders showed skin through it), and the legs at MUSCULO 0 / 1
                    {
                        int sh0 = look.Shirt; float m0 = look.Muscle;
                        look.Shirt = 4; boot.Rebuild();
                        foreach (float yaw in new[] { 0f, 35f, 145f, 180f })
                        {
                            boot.Yaw = yaw; yield return Wait(0.8f);
                            yield return Shot("f9_musculosa_" + (int)yaw);
                        }
                        boot.Yaw = 0f;
                        foreach (float m in new[] { 0f, 1f })
                        {
                            look.Muscle = m; boot.Rebuild(); yield return Wait(0.8f);
                            Log($"LEGS muscle {m}: thigh {boot.Rig.Metrics.ThighR:0.000} calf {boot.Rig.Metrics.CalfR:0.000}");
                            yield return Shot("f9_piernas_" + (int)m);
                        }
                        look.Shirt = sh0; look.Muscle = m0; boot.Rebuild();
                    }
                    HumanoidBuilder.DebugTunicParts = true; boot.Rebuild();
                    foreach (float yaw in new[] { 90f, 270f })
                    {
                        boot.Yaw = yaw;
                        yield return Wait(1.0f);
                        yield return Shot("f5_partes_" + (int)yaw);
                    }
                    HumanoidBuilder.DebugTunicParts = false;
                    // standing at ease (StandTall) or in the clip's ready stance, in profile and from the front
                    boot.Rebuild();   // (the coloured pieces above are off now)
                    foreach (bool st in new[] { false, true })
                    {
                        HumanoidPoser.StandTall = st;
                        foreach (float yaw in new[] { 90f, 0f })
                        {
                            boot.Yaw = yaw;
                            yield return Wait(1.0f);
                            Log($"POSE standTall={st} knee {boot.Poser.KneeBend:0} deg lean {boot.Poser.Lean:0} deg");
                            yield return Shot("f7_pose_" + (st ? "nuevo_" : "antes_") + (int)yaw);
                        }
                    }
                    HumanoidBuilder.CrewNeck = true;
                    // the neck sliders at their ends: thin / thick, short / long
                    menu.SetTab(1);
                    boot.Yaw = 90f;
                    foreach (var (tag, thick, len) in new[] { ("fino", 0f, 0.5f), ("grueso", 1f, 0.5f), ("corto", 0.5f, 0f), ("largo", 0.5f, 1f) })
                    {
                        look.Neck = thick; look.NeckLength = len; boot.Rebuild();
                        yield return Wait(0.8f);
                        Log($"NECK {tag}: radius {boot.Rig.Metrics.NeckR:0.000} neck1 {boot.Rig.Metrics.Neck1Y:0.000} height {look.HeightMeters:0.00}");
                        yield return Shot("f6_cuello_" + tag);
                    }
                    menu.SetTab(0);
                    JsonUtility.FromJsonOverwrite(keep, look);
                    boot.Rebuild();
                }
                HumanoidBuilder.TunicV2 = true;
                HumanoidBuilder.DebugTunicParts = true; boot.Rebuild();
                foreach (float yaw in new[] { 0f, 90f, 180f, 30f })
                {
                    boot.Yaw = yaw;
                    yield return Wait(1.0f);
                    yield return Shot("f2_partes_" + (int)yaw);
                }
                HumanoidBuilder.DebugTunicParts = false;
                // the bare body the tunic is built on, from behind and from the side
                look.Shirt = 0; boot.Rebuild();
                float sb0 = look.ShoulderBack;
                foreach (bool ss in new[] { false, true })
                {
                    float sb = sb0;
                    HumanoidBuilder.ShoulderSkin = ss; boot.Rebuild();
                    foreach (float yaw in new[] { 180f, 90f })
                    {
                        boot.Yaw = yaw;
                        yield return Wait(1.0f);
                        yield return Shot("f2_cuerpo_" + (int)yaw + (ss ? "_nuevo" : "_antes"));
                    }
                    // where the arm's root is in the chest's space, posed vs built
                    var rg = boot.Rig; var ch = rg.Bones[SomaSkeleton.Chest];
                    Vector3 posed = ch.InverseTransformPoint(rg.Bones[SomaSkeleton.LeftArm].position);
                    Vector3 bind = rg.Metrics.Joints[SomaSkeleton.LeftArm] - rg.Metrics.Joints[SomaSkeleton.Chest];
                    Log($"ARMROOT sb={sb:0.00} posed={posed.x:0.000},{posed.y:0.000},{posed.z:0.000} bind={bind.x:0.000},{bind.y:0.000},{bind.z:0.000}");
                }
                look.ShoulderBack = sb0; HumanoidBuilder.ShoulderSkin = true;
                look.Shirt = 1;
                look.Fat = fat0; look.Muscle = mus0; look.Shoulders = shw0; look.ShoulderHeight = shh0b; look.Pants = pants0;
                boot.Rebuild();
            }
            look.Shirt = 2; boot.Rebuild();
            foreach (float yaw in new[] { 90f, 180f, 270f })
            {
                boot.Yaw = yaw;
                yield return Wait(1.0f);
                yield return Shot("c07_exomis" + (int)yaw);
            }
            foreach (int sh in new[] { 1, 4 })
            {
                look.Shirt = sh; boot.Rebuild();
                foreach (float yaw in new[] { 90f, 180f })
                {
                    boot.Yaw = yaw;
                    yield return Wait(1.0f);
                    yield return Shot("c07_espalda" + (int)yaw + (sh == 1 ? "" : "_sin_mangas"));
                }
            }
            look.Shirt = 1; boot.Rebuild();
            // ALTURA HOMBROS from the front: very low, the default, very high.
            float shh0 = look.ShoulderHeight;
            foreach (float v in new[] { 0f, 0.3f, 1f })
            {
                look.ShoulderHeight = v; boot.Rebuild(); boot.Yaw = 0f;
                yield return Wait(1.0f);
                yield return Shot("c07_hombros" + Mathf.RoundToInt(v * 100f));
            }
            look.ShoulderHeight = shh0; boot.Rebuild();
            menu.SetTab(1);
            look.Shirt = shirt0; look.Beard = beard0; boot.Rebuild(); boot.Yaw = 25f;
            boot.PreviewArmor = ArmorSet.FromIds(new[] { "yelmo" });
            look.HelmetCrest = 1; look.Metal = 0;
            boot.Rebuild();
            yield return Wait(0.3f);
            yield return Shot("c08_helmet");
            foreach (var h in new[] { "galea_cuero", "galea_bronce" })
            {
                boot.PreviewArmor = ArmorSet.FromIds(new[] { h });
                boot.Rebuild();
                yield return Wait(0.3f);
                yield return Shot("c08_" + h);
            }

            // Clothes: the three shirts, three pants and both sandals in a few combinations.
            menu.SetTab(3);
            boot.PreviewArmor = null;
            look.HairStyle = 1; look.Beard = 2;
            int[,] combos = { { 1, 0, 0 }, { 2, 1, 1 }, { 3, 2, 0 }, { 0, 2, 1 }, { 1, 3, 1 }, { 3, 4, 0 }, { 2, 3, 0 }, { 5, 4, 1 } };
            for (int k = 0; k < combos.GetLength(0); k++)
            {
                look.Shirt = combos[k, 0]; look.Pants = combos[k, 1]; look.Shoes = combos[k, 2];
                look.ClothColor = 1 + k % 7; look.PantsColor = 4 + k % 3;
                boot.Rebuild();
                boot.Yaw = 25f + k * 30f;
                yield return Wait(0.4f);
                Log($"CLOTHES shirt={CharacterAppearance.Shirts[look.Shirt]} pants={CharacterAppearance.PantsNames[look.Pants]} shoes={CharacterAppearance.ShoesNames[look.Shoes]} tris={boot.Rig.Triangles}");
                yield return Shot($"c15_ropa_{k}");
            }

            // Armour: full light set and full heavy set.
            var light = new System.Collections.Generic.List<string>();
            var heavy = new System.Collections.Generic.List<string>();
            foreach (var p in ArmorLibrary.All) { if (p.Heavy) heavy.Add(p.Id); else if (p.Id != "galea_cuero") light.Add(p.Id); }
            heavy.Add("yelmo");
            look.Shirt = 1; look.Pants = 0; look.Shoes = 1;
            foreach (var (tag, ids) in new[] { ("ligera", light), ("pesada", heavy) })
            {
                boot.PreviewArmor = ArmorSet.FromIds(ids);
                boot.Rebuild();
                foreach (var yaw in new[] { 30f, 200f })
                {
                    boot.Yaw = yaw;
                    yield return Wait(0.4f);
                    yield return Shot($"c16_armadura_{tag}_{(yaw < 100f ? "frente" : "espalda")}");
                }
                Log($"ARMOR {tag}: pieces={boot.PreviewArmor.Count} weight={boot.PreviewArmor.Weight:0.#}kg tris={boot.Rig.Triangles} " +
                    $"head={boot.PreviewArmor.Protection(ArmorZone.Head):0.00} torso={boot.PreviewArmor.Protection(ArmorZone.Torso):0.00} " +
                    $"arms={boot.PreviewArmor.Protection(ArmorZone.Arms):0.00} legs={boot.PreviewArmor.Protection(ArmorZone.Legs):0.00}");
            }
            // One-sided limb armour + the undershirt under a chest piece (no shirt).
            look.Shirt = 0;
            boot.PreviewArmor = ArmorSet.FromIds(new[] { "lorica", "hombreras_hierro", "manica_hierro", "guanteletes", "musleras_cuero", "grebas" },
                                                 new[] { 0, 0, 1, 2, 1, 0, 2, 0 });
            boot.Rebuild();
            boot.Yaw = 20f;
            yield return Wait(0.4f);
            yield return Shot("c18_armadura_un_lado");
            Log($"SIDES weight={boot.PreviewArmor.Weight:0.#}kg arms={boot.PreviewArmor.Protection(ArmorZone.Arms):0.00} tris={boot.Rig.Triangles} submeshes={boot.Rig.Renderer.sharedMesh.subMeshCount}");
            boot.PreviewArmor = null;
            look.Shirt = 1;

            // Animation preview: every MotionBricks clip on the plinth.
            menu.SetTab(0);
            boot.Rebuild();
            menu.SetTab(0);
            for (int i = 0; i < CreatorBootstrap.PreviewNames.Length; i++)
            {
                boot.SetPreviewAnim(i);
                boot.Yaw = i == 3 ? 0f : 70f;
                yield return Wait(0.5f);
                // Head pitch of the face (0 = level, + = up) over one second, after the head layer.
                float pMin = 90f, pMax = -90f;
                for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime)
                {
                    Vector3 face = boot.Rig.Bones[SomaSkeleton.Head].rotation * Vector3.forward;
                    float p = Mathf.Asin(Mathf.Clamp(face.y, -1f, 1f)) * Mathf.Rad2Deg;
                    pMin = Mathf.Min(pMin, p); pMax = Mathf.Max(pMax, p);
                    yield return null;
                }
                Log($"ANIM {CreatorBootstrap.PreviewNames[i]} headPitch {pMin:0}..{pMax:0} deg");
                if (i == 0) continue;
                yield return Shot("c11_anim_" + CreatorBootstrap.PreviewNames[i].ToLowerInvariant());
            }
            // Combat clips on the plinth, captured at their key moment.
            float[] at = { 0f, 0f, 0f, 0f, 0f, 0.5f, 0.42f, 0.42f, 0.55f, 0.3f, 1.1f };
            for (int i = 5; i <= 10; i++)
            {
                boot.SetPreviewAnim(i);
                boot.Yaw = 55f;
                var clipName = new[] { "guard", "sword_light", "sword_heavy", "block", "stagger", "death" }[i - 5];
                var mc = MotionLibrary.Get(clipName);
                float wait = mc == null ? 0.5f : (i == 5 ? 0.6f : mc.Duration * at[i] + 0.02f);
                yield return Wait(wait);
                Log($"COMBAT {CreatorBootstrap.PreviewNames[i]} playing={boot.ActionPlaying ?? "-"}");
                yield return Shot("c12_" + clipName);
                yield return Wait(Mathf.Max(0f, (mc != null ? mc.Duration + 0.8f : 0f) - wait));
            }
            // Movement clips on the plinth, each at its key moments (roll mid-spin, hang, pull...).
            string[] moveClips = { "dodge", "dodge_back", "jump", "fall", "land", "crouch", "crouch", "vault", "climb", "kick", "stunned" };
            for (int i = 11; i < CreatorBootstrap.PreviewNames.Length; i++)
            {
                string cn = moveClips[i - 11];
                var mc = MotionLibrary.Get(cn);
                boot.SetPreviewAnim(0); yield return null;
                boot.SetPreviewAnim(i);
                boot.Yaw = i == 16 || i == 17 ? 70f : 60f;
                float dur = mc != null ? mc.Duration : 1f;
                float[] marks = mc != null && mc.markers != null && mc.markers.Length > 0 && !mc.loop ? mc.markers : new[] { 0.5f };
                float waited = 0f;
                for (int k = 0; k < marks.Length; k++)
                {
                    float until = marks[k] * dur + 0.03f;
                    if (cn == "dodge" && k == 1) until = (marks[0] + marks[1]) * 0.5f * dur; // mid-spin
                    if (until < waited) continue;
                    yield return Wait(until - waited); waited = until;
                    if (k == 0) Log($"MOVE {CreatorBootstrap.PreviewNames[i]} playing={boot.ActionPlaying ?? "-"} clip={(mc != null)}");
                    yield return Shot($"c14_{i - 11}_{CreatorBootstrap.PreviewNames[i].ToLowerInvariant().Replace(' ', '_')}_{k}");
                }
            }

            // Sword swings frame by frame: wind-up, contact, follow-through.
            for (int i = 6; i <= 7; i++)
            {
                var mc = MotionLibrary.Get(i == 6 ? "sword_light" : "sword_heavy");
                if (mc == null) continue;
                boot.SetPreviewAnim(0); yield return null;
                boot.SetPreviewAnim(i);
                boot.Yaw = 35f;
                float m0 = mc.Marker(0, 0.3f), m1 = mc.Marker(1, 0.6f), waited = 0f;
                float[] times = { m0, (m0 + m1) * 0.5f, m1 };
                for (int k = 0; k < 3; k++)
                {
                    float until = times[k] * mc.Duration + 0.03f;
                    yield return Wait(until - waited); waited = until;
                    yield return Shot($"c13_{mc.name}_{k}");
                }
            }
            boot.SetPreviewAnim(0);

            // Typing a name of your own.
            menu.SetTab(3);
            menu.SelectRow(0);
            menu.BeginNameEdit();
            menu.ClearName();
            menu.TypeText("Máximo Décimo");
            yield return Wait(0.3f);
            yield return Shot("c17_nombre");
            menu.EndNameEdit();
            Log($"NAME typed='{boot.Look.Name}' editing={menu.EditingName}");

            // The gladiator that goes on to the ludus.
            menu.SetTab(3);
            var final = new CharacterAppearance
            {
                Name = "Flamma", Femininity = 0.05f, Height = 0.75f, Muscle = 0.9f, Fat = 0.15f, Shoulders = 0.75f,
                LegLength = 0.5f, ArmLength = 0.5f, HeadSize = 0.45f, Jaw = 0.75f, Nose = 0.55f, Neck = 0.8f,
                HairStyle = 1, Beard = 2, HairColor = 1, SkinTone = 3, Outfit = 0, ClothColor = 1, Armor = 3, Metal = 0, Helmet = false,
            };
            CreatorBootstrap.CopyInto(final, boot.Look);
            boot.Rebuild();
            boot.Yaw = 15f;
            menu.SetTab(0);
            yield return Wait(1.2f);
            Describe("FINAL");
            yield return Shot("c09_final");
            menu.ShowConfirm(true);
            yield return Wait(0.4f);
            yield return Shot("c10_confirm");
            menu.ShowConfirm(false);
            Log("FINISH -> ludus");
            boot.Finish();
        }
    }
}

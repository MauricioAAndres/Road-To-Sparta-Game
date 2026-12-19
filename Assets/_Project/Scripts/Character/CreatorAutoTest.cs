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

        // ------------------------------------------------------------------ the mouse and Esc (simulated input)
        static Vector2 ScreenOf(RectTransform r, float fx = 0.5f)
        {
            var cv = r.GetComponentInParent<Canvas>();
            var c = new Vector3[4]; r.GetWorldCorners(c);
            Vector3 at = Vector3.Lerp(Vector3.Lerp(c[0], c[3], fx), Vector3.Lerp(c[1], c[2], fx), 0.5f);
            Vector2 p = RectTransformUtility.WorldToScreenPoint(cv.worldCamera, at);
            var rt = cv.worldCamera != null ? cv.worldCamera.targetTexture : null;
            if (rt != null) p = new Vector2(p.x * Screen.width / rt.width, p.y * Screen.height / rt.height);
            return p;
        }

        static IEnumerator Click(RectTransform r, float fx = 0.5f)
        {
            var m = UnityEngine.InputSystem.Mouse.current;
            if (m == null) { Log("MOUSE none"); yield break; }
            Vector2 p = ScreenOf(r, fx);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(m, new UnityEngine.InputSystem.LowLevel.MouseState { position = p });
            yield return null; yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(m, new UnityEngine.InputSystem.LowLevel.MouseState { position = p }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left));
            yield return null; yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(m, new UnityEngine.InputSystem.LowLevel.MouseState { position = p });
            yield return null; yield return null;
        }

        static IEnumerator Escape()
        {
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k == null) yield break;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(k, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Escape));
            yield return null; yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(k, new UnityEngine.InputSystem.LowLevel.KeyboardState());
            yield return null; yield return null;
        }

        IEnumerator MouseTest(Gladiator.UI.CharacterCreatorMenu menu)
        {
            UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
            menu.CanDiscard = true;
            yield return Click(menu.TabRect(1));
            Log($"MOUSE tab click -> tab {menu.Tab} (expected 1)");
            yield return Click(menu.RowRect(2), 0.15f);
            Log($"MOUSE row click -> row {menu.Row} (expected 2)");
            menu.SelectRow(0);
            yield return Click(menu.BarRect(0), 0.9f);
            float v = menu.RowValue(0);
            Log($"MOUSE bar click at 90% -> {v:0.00} (expected about 0.90)");
            yield return Click(menu.TabRect(0));
            yield return Click(menu.ExitButton);
            Log($"MOUSE SALIR -> box open {menu.Confirming} (expected True)");
            yield return Wait(0.3f);
            yield return Shot("c09b_salir");
            yield return Click(menu.ChoiceRect(2));
            Log($"MOUSE SEGUIR EDITANDO -> box open {menu.Confirming} (expected False)");
            yield return Escape();
            Log($"ESC -> box open {menu.Confirming} (expected True)");
            yield return Escape();
            Log($"ESC again -> box open {menu.Confirming} (expected False)");
            menu.CanDiscard = false;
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
            // OPCIONES over the creator: its panel must be hidden, and back when closed
            var pm = Gladiator.UI.PauseMenu.Instance;
            if (pm != null)
            {
                pm.OpenOptions();
                yield return Wait(0.3f);
                var cv = GameObject.Find("CreatorHUD")?.GetComponent<Canvas>();
                Debug.Log($"[CREATORTEST] OPTIONS open={pm.IsOpen} creatorHud={(cv != null && cv.enabled)}");
                yield return Shot("c01_opciones");
                pm.Close();
                yield return Wait(0.3f);
                Debug.Log($"[CREATORTEST] OPTIONS closed creatorHud={(cv != null && cv.enabled)}");
            }

            // Drive the real menu: next tab, move rows, step values.
            var menu = boot.Menu;
            menu.SetTab(0);
            menu.SelectRow(3); menu.Step(1); menu.Step(1); // muscle +10% (row 0 is SEXO)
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
            // The subligaculum alone (bare chest): its flaps from the side and behind, standing, walking, kicking.
            {
                int pantsS = look.Pants;
                look.Shirt = 0; look.Pants = 0; boot.Rebuild();
                foreach (float yaw in new[] { 90f, 270f, 180f, 0f })
                {
                    boot.Yaw = yaw;
                    yield return Wait(1.0f);
                    yield return Shot("c07_sublig" + (int)yaw);
                }
                for (int i = 0; i < CreatorBootstrap.PreviewNames.Length; i++)
                {
                    string n = CreatorBootstrap.PreviewNames[i].ToLowerInvariant();
                    if (n != "andar" && n != "patada" && n != "agacharse" && n != "correr") continue;
                    boot.SetPreviewAnim(i); boot.Yaw = 90f;
                    yield return Wait(0.6f);
                    yield return Shot("c07_sublig_" + n);
                }
                boot.SetPreviewAnim(0);
                look.Pants = pantsS;
            }
            // A woman, from the menu's SEXO row: short tunic, sleeveless, bare chest's band, and back.
            {
                var keep = look.Clone();
                menu.SetTab(0); menu.SelectRow(0); menu.Step(1);
                Describe("WOMAN");
                Log($"WOMAN name={look.Name} fem={look.Femininity:0.00} hair={look.HairStyle} beard={look.Beard}");
                foreach (var (sh, yaw) in new[] { (1, 20f), (1, 90f), (1, 180f), (4, 30f), (3, 0f), (0, 20f) })
                {
                    look.Shirt = sh; boot.Rebuild(); boot.Yaw = yaw;
                    yield return Wait(1.0f);
                    yield return Shot("c19_mujer_" + sh + "_" + (int)yaw);
                }
                look.Shirt = 1; boot.Rebuild(); boot.Yaw = 0f;
                yield return Wait(0.6f);
                yield return Shot("c19_mujer_menu");
                {
                    bool w0 = PlayerVoice.Woman;
                    foreach (bool w in new[] { true, false })
                    {
                        PlayerVoice.Woman = w;
                        foreach (var s in new[] { "¡EL ESPARTANO QUE NOS LIBRO DE LYKOS! BIENVENIDO.", "TEBANO: ¡UN ESPARTANO! ¡NO SALDRAS VIVO DE AQUI!",
                                                  "CUANDO ESTES LISTO, VUELVE AQUI", "NUESTRO HERMANO LISIAS SALIO TRAS UN LOBO HERIDO", "¡BIENVENIDOS, ESPARTANOS!",
                                                  "GRACIAS, HIJO DE ESPARTA.", "SI ESTAS HERIDO, DUERME EN UNA TIENDA." })
                            Log($"VOICE {(w ? "F" : "M")}: {PlayerVoice.Adapt(s)}");
                    }
                    PlayerVoice.Woman = w0;
                }
                menu.Step(1);   // and back to a man
                Log($"MAN AGAIN name={look.Name} fem={look.Femininity:0.00}");
                look.Femininity = keep.Femininity; look.Name = keep.Name; look.HairStyle = keep.HairStyle; look.Beard = keep.Beard;
            }
            // Boots (BOTAS) in two colours, standing and walking.
            {
                int shoes0 = look.Shoes, bc0 = look.BootColor;
                look.Shoes = 2;
                foreach (var (bc, yaw) in new[] { (4, 20f), (4, 90f), (1, 30f), (2, 160f) })
                {
                    look.BootColor = bc; boot.Rebuild(); boot.Yaw = yaw;
                    yield return Wait(1.0f);
                    yield return Shot("c20_botas_" + bc + "_" + (int)yaw);
                }
                for (int i = 0; i < CreatorBootstrap.PreviewNames.Length; i++)
                    if (CreatorBootstrap.PreviewNames[i].ToLowerInvariant() == "andar")
                    {
                        boot.SetPreviewAnim(i); boot.Yaw = 90f;
                        yield return Wait(0.6f);
                        yield return Shot("c20_botas_andar");
                    }
                boot.SetPreviewAnim(0);
                look.Shoes = shoes0; look.BootColor = bc0;
            }
            look.Shirt = 1; boot.Rebuild();
            // A woman's hair (braids, bun, long braid) and the long chiton, standing and walking
            {
                var keep = look.Clone();
                look.SetWoman(true); look.Femininity = 1f; look.Shirt = 6; look.HairColor = 0;
                foreach (int hs in new[] { 6, 7, 8 })
                    foreach (float yaw in new[] { 0f, 90f, 200f })
                    {
                        look.HairStyle = hs; boot.Rebuild(); boot.Yaw = yaw;
                        yield return Wait(1.0f);
                        yield return Shot("c21_pelo_" + hs + "_" + (int)yaw);
                    }
                // ALTURA BUSTO: low and high, from the side and the front (short tunic)
                look.Shirt = 1; look.HairStyle = 3;
                foreach (float bh in new[] { 0f, 1f })
                    foreach (float yaw in new[] { 90f, 20f })
                    {
                        look.BustHeight = bh; boot.Rebuild(); boot.Yaw = yaw;
                        yield return Wait(1.0f);
                        yield return Shot("c22_busto_" + (int)(bh * 100) + "_" + (int)yaw);
                    }
                look.BustHeight = 0.5f;
                // ANCHO BUSTO: narrow and wide, from the front
                foreach (float bw in new[] { 0f, 1f })
                {
                    look.BustWidth = bw; boot.Rebuild(); boot.Yaw = 20f;
                    yield return Wait(1.0f);
                    yield return Shot("c22_ancho_" + (int)(bw * 100));
                }
                look.BustWidth = 0.5f; look.Shirt = 6; boot.Rebuild();
                Log($"CHITON tris={boot.Rig.Triangles}");
                {
                    // a woman: only a woman's hair, no beard (the creator's rows and any look built)
                    var seen = new System.Collections.Generic.List<int>();
                    look.HairStyle = 5;
                    for (int s = 0; s < 6; s++) { seen.Add(look.HairStyle); look.HairStyle = look.StepHair(1); }
                    look.Beard = 3; look.HairStyle = 0; boot.Rebuild();
                    Log($"WOMAN RULES hair cycle={string.Join(",", seen)} after build: beard={look.Beard} hair={look.HairStyle}");
                    int bad = 0;
                    for (int k = 0; k < 200; k++)
                    {
                        var r = CharacterAppearance.Random(new System.Random(900 + k));
                        if (r.IsWoman && (r.Beard != 0 || System.Array.IndexOf(CharacterAppearance.WomanHair, r.HairStyle) < 0)) bad++;
                    }
                    Log($"WOMAN RULES random NPC women breaking the rules: {bad}");
                }
                for (int i = 0; i < CreatorBootstrap.PreviewNames.Length; i++)
                {
                    string n = CreatorBootstrap.PreviewNames[i].ToLowerInvariant();
                    if (n != "andar" && n != "correr") continue;
                    boot.SetPreviewAnim(i); boot.Yaw = 90f;
                    yield return Wait(0.8f);
                    yield return Shot("c21_quiton_" + n);
                    boot.Yaw = 20f;
                    yield return Wait(0.5f);
                    yield return Shot("c21_quiton_" + n + "_f");
                }
                boot.SetPreviewAnim(0);
                CreatorBootstrap.CopyInto(keep, look); boot.Rebuild();
            }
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
            menu.SetTab(2);
            boot.PreviewArmor = null;
            look.HairStyle = 1; look.Beard = 2;
            int[,] combos = { { 1, 0, 0 }, { 2, 1, 1 }, { 3, 2, 0 }, { 0, 2, 1 }, { 4, 3, 1 }, { 4, 4, 0 } };
            for (int k = 0; k < combos.GetLength(0); k++)
            {
                look.Shirt = combos[k, 0]; look.Pants = combos[k, 1]; look.Shoes = combos[k, 2];
                look.ClothColor = 1 + k; look.PantsColor = 4 + k % 3;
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
            menu.SetTab(2);
            menu.SelectRow(0);
            menu.BeginNameEdit();
            menu.ClearName();
            menu.TypeText("Máximo Décimo");
            yield return Wait(0.3f);
            yield return Shot("c17_nombre");
            menu.EndNameEdit();
            Log($"NAME typed='{boot.Look.Name}' editing={menu.EditingName}");

            // The gladiator that goes on to the ludus.
            yield return MouseTest(menu);
            menu.SetTab(2);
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

using System.Collections;
using Gladiator.Character;
using Gladiator.Combat;
using Gladiator.Core;
using Gladiator.Progression;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>"-invtest": the I panel in Thebes: the backpack's 15 kg, putting on and taking off, dropping, the
    /// clothes, the quest objects, and that the game goes on while it is open. Pictures of each category.</summary>
    public class InventoryAutoTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-invtest") < 0) return;
            if (FindAnyObjectByType<InventoryAutoTest>() != null) return;
            var go = new GameObject("InventoryAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<InventoryAutoTest>();
        }

        static void Log(string s) => Debug.Log("[INVTEST] " + s);
        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "autotest_inv_" + name + ".png");
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
        }

        static Vector2 ScreenOf(RectTransform r)
        {
            var cv = r.GetComponentInParent<Canvas>();
            var c = new Vector3[4]; r.GetWorldCorners(c);
            Vector3 at = (c[0] + c[2]) * 0.5f;
            var cam = cv.renderMode == RenderMode.ScreenSpaceOverlay ? null : cv.worldCamera;
            Vector2 p = RectTransformUtility.WorldToScreenPoint(cam, at);
            var rt = cam != null ? cam.targetTexture : null;
            if (rt != null) p = new Vector2(p.x * Screen.width / rt.width, p.y * Screen.height / rt.height);
            return p;
        }

        static IEnumerator MoveTo(RectTransform r)
        {
            var m = UnityEngine.InputSystem.Mouse.current; if (m == null) yield break;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(m, new UnityEngine.InputSystem.LowLevel.MouseState { position = ScreenOf(r) });
            yield return null; yield return null;
        }

        static IEnumerator Click(RectTransform r)
        {
            var m = UnityEngine.InputSystem.Mouse.current; if (m == null) yield break;
            Vector2 p = ScreenOf(r);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(m, new UnityEngine.InputSystem.LowLevel.MouseState { position = p });
            yield return null; yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(m, new UnityEngine.InputSystem.LowLevel.MouseState { position = p }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left));
            yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(m, new UnityEngine.InputSystem.LowLevel.MouseState { position = p });
            yield return null; yield return null;
        }

        IEnumerator Start()
        {
            yield return Wait(1.5f);
            ChapterSave.ClearTest();
            Pack.Reset();
            Thebes.StartOffline("cart");
            float t0 = Time.realtimeSinceStartup;
            while (ThebesDirector.Instance == null && Time.realtimeSinceStartup - t0 < 90f) yield return null;
            yield return Wait(3f);
            var boot = FindAnyObjectByType<ArenaBootstrap>();
            var pl = boot != null ? boot.Player : null;
            var hud = FindAnyObjectByType<GameHUD>();
            if (pl == null || hud == null || hud.Inventory == null) { Log("FAIL no player or panel"); Application.Quit(1); yield break; }
            ThebesDirector.Hold = true; // the clock and the watch still (the panel is what is tested)
            var inv = hud.Inventory;

            // the backpack: what fits in 15 kg
            foreach (var k in new[] { "w:lanza", "a:galea_bronce", "a:grebas", "s:clipeus", "c:tunica_espartana" })
                Log($"into the pack {k}: {(Pack.Receive(k) ? "yes" : "no: " + Pack.CannotTake(k))} ({Pack.Load:0.0} kg)");
            Log($"the lorica (9 kg) too: {Pack.CannotTake("a:lorica") ?? "fits"} (expected: it does not fit)");
            Log($"a third weapon: {Pack.CannotTake("w:gladius") ?? "fits"} (expected: 2 at most)");

            // open (the game goes on)
            hud.InfoOpen = true;
            yield return Wait(0.6f);
            float tt = Time.time; yield return Wait(0.5f);
            Log($"open: shown={hud.InfoShown} timeScale={Time.timeScale} game time ran {Time.time - tt:0.00} s in 0.5 (expected about 0.5); E taken from the game={InputBindings.Reserved.Contains("kb:e")}, WASD free={!InputBindings.Reserved.Contains("kb:w")}");
            Log("EQUIPADO:\n" + inv.Listing);
            yield return Shot("1_equipado");

            inv.SetCat(InventoryView.CatArmor); inv.Pick("a:galea_bronce");
            yield return Wait(0.3f);
            Log("ARMADURA:\n" + inv.Listing + "card:\n" + inv.CardText);
            yield return Shot("2_armadura");
            inv.Use();
            yield return Wait(0.5f);
            Log($"helmet on: {pl.Armor?[ArmorSlot.Helmet]?.Id ?? "none"} (expected galea_bronce); pack {Pack.Load:0.0} kg");
            inv.Pick("a:grebas"); inv.Use();
            yield return Wait(0.5f);
            Log($"greaves on: {pl.Armor?[ArmorSlot.Ankles]?.Id ?? "none"}; armour {pl.Armor?.Weight:0.0} kg");

            inv.SetCat(InventoryView.CatWeapons); inv.Pick("w:lanza");
            yield return Wait(0.3f);
            Log("ARMAS:\n" + inv.Listing + "card:\n" + inv.CardText);
            yield return Shot("3_armas");
            inv.Use();
            yield return Wait(0.6f);
            Log($"the spear: main {pl.CurrentWeapon?.Stats.Name} second {Pack.Second(pl)?.Stats.Name} (expected the kopis in the hand, the spear as the second)");
            inv.Pick("s:clipeus"); inv.Use();
            yield return Wait(0.6f);
            Log($"the shield: {pl.EquippedShield?.Stats.Name ?? "none"}; pack {Pack.Load:0.0} kg [{string.Join(",", Pack.Items)}]");

            inv.SetCat(InventoryView.CatClothes); inv.Pick("c:tunica_espartana");
            yield return Wait(0.3f);
            yield return Shot("4_ropa");
            inv.Use();
            yield return Wait(0.8f);
            Log($"clothes: wearing {Pack.Wearing} (expected tunica_espartana), the mercenary's in the pack={Pack.Items.Contains("c:ropa_mercenario")}; armour still on: {pl.Armor?[ArmorSlot.Helmet]?.Id}");
            inv.Pick("c:ropa_mercenario"); inv.Use();
            yield return Wait(0.8f);
            Log($"clothes back: wearing {Pack.Wearing}");

            inv.SetCat(InventoryView.CatWorn);
            yield return Wait(0.3f);
            Log("EQUIPADO after:\n" + inv.Listing);
            yield return Shot("5_equipado_lleno");
            inv.PickSlot("CASCO"); inv.Use();
            yield return Wait(0.5f);
            Log($"helmet off: on him {pl.Armor?[ArmorSlot.Helmet]?.Id ?? "none"} in the pack {Pack.Items.Contains("a:galea_bronce")}");
            inv.PickSlot("ARMA SECUNDARIA"); inv.Drop();
            yield return Wait(0.5f);
            int onGround = 0; foreach (var w in FindObjectsByType<Weapon>(FindObjectsSortMode.None)) if (w.Holder == null && w.Stats.Name == "Lanza" && (w.transform.position - pl.transform.position).magnitude < 3f) onGround++;
            Log($"the spear dropped: second now {Pack.Second(pl)?.Stats.Name ?? "none"}, spears on the ground by him {onGround} (expected 1)");
            inv.PickSlot("ROPA"); inv.Use();
            Log($"clothes off: wearing {Pack.Wearing} (expected still on)");

            inv.SetCat(InventoryView.CatPack);
            yield return Wait(0.3f);
            Log("MOCHILA:\n" + inv.Listing);
            yield return Shot("6_mochila");
            inv.SetCat(InventoryView.CatQuest);
            yield return Wait(0.3f);
            Log("MISION:\n" + inv.Listing + "card:\n" + inv.CardText);
            yield return Shot("7_mision");

            // the mouse: a click on a category, the hover on a row, the button under the card, a double click
            {
                Log($"mouse: cursor free={Cursor.lockState == CursorLockMode.None && Cursor.visible}, left button taken from the game={InputBindings.Reserved.Contains("mouse:leftButton")}");
                yield return Click(inv.CatRect(InventoryView.CatWeapons));
                Log($"mouse: clicked ARMAS: category {InventoryView.Cats[inv.Cat]}");
                yield return MoveTo(inv.RowRect(2));
                Log($"mouse: over row 2: selected row {inv.Selected}\n" + inv.Listing);
                yield return Shot("8_mouse_armas");
                string before = inv.Listing;
                yield return Click(inv.UseButton);
                yield return Wait(0.4f);
                Log($"mouse: clicked the button: listing changed={inv.Listing != before}\n" + inv.Listing);
                yield return Click(inv.CatRect(InventoryView.CatWorn));
                yield return Click(inv.RowRect(1)); yield return Click(inv.RowRect(1));
                yield return Wait(0.4f);
                Log($"mouse: double click on EQUIPADO row 1:\n" + inv.Listing);
                yield return Shot("9_mouse_equipado");
                Log($"mouse: the player struck while clicking: {pl.IsAttacking}; buttons on an empty place: use {inv.UseButton.gameObject.activeSelf}, card [{inv.CardText}]");
            }

            hud.InfoOpen = false;
            yield return Wait(0.4f);
            Log($"closed: shown={hud.InfoShown} E back to the game={!InputBindings.Reserved.Contains("kb:e")}");
            Log($"save: [{string.Join(",", Pack.Save())}]");
            Log("DONE");
            Application.Quit(0);
        }
    }
}

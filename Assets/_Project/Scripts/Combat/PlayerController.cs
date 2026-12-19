using Gladiator.Core;
using Gladiator.PS2Style;
using UnityEngine;

namespace Gladiator.Combat
{
    /// <summary>
    /// Player input -> Fighter intents. WASD / left stick moves (camera relative),
    /// the fighter turns towards the mouse cursor or the right stick.
    /// With a gamepad and no right-stick input there is a soft lock-on to the closest enemy.
    /// </summary>
    [RequireComponent(typeof(Fighter))]
    public class PlayerController : MonoBehaviour
    {
        public Camera AimCamera;
        public float SoftLockRange = 4f;
        /// <summary>Whose devices move this man: All (one player), or a seat of the split screen.</summary>
        public GameInput.Seat Seat = GameInput.Seat.All;

        /// <summary>The camera this player sees through (split screen: his own), else the arena's.</summary>
        Gladiator.Arena.ArenaCamera Orbit
        {
            get
            {
                if (AimCamera != null && AimCamera.TryGetComponent<Gladiator.Arena.ArenaCamera>(out var own)) return own;
                return Gladiator.Arena.ArenaCamera.Instance;
            }
        }

        /// <summary>The ray under the mouse cursor, through this player's own low-res camera.</summary>
        Ray MouseRay()
        {
            var rs = AimCamera != null ? AimCamera.GetComponent<PS2RenderSetup>() : null;
            if (rs == null) rs = PS2RenderSetup.Instance;
            return rs != null ? rs.ScreenPointToRay(GameInput.MouseScreenPosition) : AimCamera.ScreenPointToRay(GameInput.MouseScreenPosition);
        }

        Fighter fighter;
        public Fighter Fighter => fighter;
        public Weapon NearbyWeapon { get; private set; }
        /// <summary>A free horse close enough to get up on ([E]).</summary>
        public HorseRide NearbyHorse { get; private set; }
        /// <summary>A fallen body within reach to lift (E).</summary>
        public Fighter NearbyBody { get; private set; }
        float dropHeldTime;
        bool dropHandled;

        // T tapped: a quick provocation. T held: the taunt wheel. X held: the activity wheel, X tapped: get up / repeat.
        const float WheelDelay = 0.25f;

        /// <summary>A button that opens a 4-slot wheel when held (Gladiator.UI.TauntWheel).</summary>
        class HoldWheel
        {
            public float HeldTime;
            public Vector2 Mouse;
            public Gladiator.UI.TauntWheel Wheel;
            public bool Open => Wheel != null && Wheel.IsOpen;
            public void Close() { if (Open) Wheel.Close(); HeldTime = 0f; }
        }
        readonly HoldWheel tauntWheel = new HoldWheel(), actWheel = new HoldWheel(), kitWheel = new HoldWheel();
        /// <summary>The healing wheel (held V in chapter I): up the potion, down the bandage.</summary>
        static readonly string[] KitLabels = { "POCION DE VIDA", "PIEDRA DE AFILAR", "VENDAJE", null };
        int lastActivity = 2, pendingActivity = -1;

        /// <summary>True while a wheel is open (movement and attacks are paused).</summary>
        public bool TauntWheelOpen => tauntWheel.Open || actWheel.Open || kitWheel.Open;

        void Awake() { fighter = GetComponent<Fighter>(); fighter.AutoDraw = false; }

        /// <summary>The one played gets the hero's body (rounder, a fuller face): rebuilt once, the first frame.</summary>
        void Start()
        {
            if (fighter == null || fighter.HeroDetail) return;
            var rig = fighter.GetComponentInChildren<Gladiator.Character.HumanoidRig>();
            if (rig == null || fighter.Ragdolled) return;
            fighter.HeroDetail = true;
            Gladiator.Arena.CharacterFactory.RebuildBody(fighter, rig.Appearance, rig.Armor);
        }
        void OnDisable() { NearbyWeapon = null; CloseWheels(); }
        void OnDestroy()
        {
            foreach (var h in new[] { tauntWheel, actWheel, kitWheel }) if (h.Wheel != null) Destroy(h.Wheel.gameObject);
            GameInput.WheelOpen = false;
        }

        void CloseWheels()
        {
            tauntWheel.Close();
            actWheel.Close();
            kitWheel.Close();
            GameInput.WheelOpen = false;
        }

        /// <summary>Runs one hold-wheel. Returns: -2 nothing, -1 tapped, 0..3 slot chosen on release; busy = the wheel takes the input.</summary>
        int UpdateWheel(HoldWheel h, bool held, string title, string[] labels, out bool busy)
        {
            int result = -2;
            if (held)
            {
                h.HeldTime += Time.unscaledDeltaTime;
                if (h.HeldTime >= WheelDelay && !h.Open)
                {
                    if (h.Wheel == null) h.Wheel = Gladiator.UI.TauntWheel.Create(title, labels);
                    if (h == tauntWheel) h.Wheel.SetLabel(Gladiator.UI.TauntWheel.HorseSlot, HorseLabel());
                    if (h == kitWheel) { h.Wheel.SetLabel(0, Supplies.PotionLabel); h.Wheel.SetLabel(2, Supplies.BandageLabel); h.Wheel.SetLabel(1, Supplies.StoneLabel + (fighter.CurrentWeapon != null && WeaponWear.Wears(fighter.CurrentWeapon) ? "  FILO " + WeaponWear.Percent(fighter.CurrentWeapon) : "")); }
                    var view = AimCamera != null ? AimCamera.GetComponent<PS2RenderSetup>() : null;
                    h.Wheel.CenterOn(view != null ? view.ScreenRect.center : new Vector2(0.5f, 0.5f)); // split screen: in this player's half
                    h.Mouse = Vector2.zero;
                    h.Wheel.Open();
                    GameInput.WheelOpen = true;
                }
            }
            if (h.Open)
            {
                int sel = h.Wheel.Selected;
                int bySticks = Gladiator.UI.TauntWheel.SlotFor(GameInput.Move, 0.5f);
                h.Mouse = Vector2.ClampMagnitude(h.Mouse + GameInput.WheelMouseDelta, 120f);
                int byMouse = Gladiator.UI.TauntWheel.SlotFor(h.Mouse, 40f);
                if (bySticks >= 0) sel = bySticks;
                else if (byMouse >= 0) sel = byMouse;
                for (int d = 1; d <= 4; d++) if (GameInput.DigitPressed(d)) sel = d - 1;
                if (sel != h.Wheel.Selected) h.Wheel.SetSelected(sel);
            }
            busy = h.Open;
            if (!held && h.HeldTime > 0f)
            {
                if (h.Open)
                {
                    result = h.Wheel.Selected;
                    if (result < 0) result = -2; // nothing chosen
                    h.Wheel.Close();
                    GameInput.WheelOpen = tauntWheel.Open || actWheel.Open || kitWheel.Open;
                }
                else result = -1;
                h.HeldTime = 0f;
                busy = true;
            }
            return result;
        }

        void Update()
        {
            var prev = GameInput.Enter(Seat);
            try { Tick(); }
            finally { GameInput.Leave(prev); }
        }

        void Tick()
        {
            GameInput.UpdateDeviceMode();
            NearbyWeapon = null;
            NearbyHorse = null;
            NearbyBody = null;
            if (!fighter.IsAlive || AimCamera == null)
            {
                if (TauntWheelOpen || tauntWheel.HeldTime > 0f || actWheel.HeldTime > 0f || kitWheel.HeldTime > 0f) CloseWheels();
                return;
            }
            // a menu of choices open (a conversation): the keys are the menu's, the man stands still
            if (Gladiator.UI.ChoiceMenu.Instance != null && Gladiator.UI.ChoiceMenu.Instance.IsOpen) { fighter.Move(Vector3.zero); return; }
            if (GameInput.WalkTogglePressed)
            {
                fighter.WalkMode = !fighter.WalkMode;
                string msg = fighter.WalkMode ? "CAMINANDO" : "CORRIENDO";
                var gh = Gladiator.UI.GameHUD.For(fighter);
                if (gh != null) gh.ShowOwn(msg, 1f);
                var th = FindAnyObjectByType<Gladiator.UI.TrainingHUD>();
                if (th != null) th.ShowMessage(msg, 1f);
            }

            bool busyT = false, busyA = false;
            if (!actWheel.Open && !kitWheel.Open)
            {
                int t = UpdateWheel(tauntWheel, GameInput.TauntHeld, "BURLA", Gladiator.UI.TauntWheel.Labels, out busyT);
                if (t == -1 && Phalanx.Instance != null && Phalanx.Instance.LocalLeads) Phalanx.Instance.Order(fighter, Phalanx.OrderHold); // leading the phalanx: "aguantad!"
                else if (t == -1) fighter.TryTaunt(Random.Range(0, 2)); // tap: beat the chest or beckon
                else if (t == Gladiator.UI.TauntWheel.HorseSlot) HorseOrder();
                else if (t >= 0) fighter.TryTaunt(Gladiator.UI.TauntWheel.Kinds[t]);
            }
            if (!tauntWheel.Open && !kitWheel.Open)
            {
                int a = UpdateWheel(actWheel, GameInput.ActivityHeld, "ACCION", Gladiator.UI.TauntWheel.ActivityLabels, out busyA);
                if (a == -1)
                {
                    // tap: get up, or repeat the last activity
                    if (fighter.InActivity) fighter.StopActivity();
                    else fighter.TryActivity(lastActivity);
                }
                else if (a >= 0 && Gladiator.UI.TauntWheel.ActivityKinds[a] >= 0)
                {
                    lastActivity = Gladiator.UI.TauntWheel.ActivityKinds[a];
                    if (fighter.InActivity)
                    {
                        // another activity: get up first, then start it
                        if (fighter.ActivityKind != lastActivity) pendingActivity = lastActivity;
                        fighter.StopActivity();
                    }
                    else fighter.TryActivity(lastActivity);
                }
            }
            bool busyK = false;
            if (Supplies.Here && !tauntWheel.Open && !actWheel.Open)
            {
                // held V: the healing wheel; a tap is still the phalanx's call
                int k = UpdateWheel(kitWheel, GameInput.PhalanxHeld, "CURARSE", KitLabels, out busyK);
                if (k == -1 && Phalanx.Instance != null) Phalanx.Instance.Request(fighter);
                else if (k == 0 || k == 1 || k == 2)
                {
                    string said = k == 0 ? Supplies.DrinkPotion(fighter) : k == 1 ? WeaponWear.Sharpen(fighter) : Supplies.PutBandage(fighter);
                    if (said != null) Gladiator.UI.GameHUD.For(fighter)?.ShowMessage(said, 2.5f);
                }
            }
            Supplies.Tick(fighter, Time.deltaTime);
            if (busyT || busyA || busyK) { fighter.Move(Vector3.zero); return; }
            if (pendingActivity >= 0 && fighter.State == FighterState.Idle)
            {
                fighter.TryActivity(pendingActivity);
                pendingActivity = -1;
            }
            else if (pendingActivity >= 0 && !fighter.InActivity) pendingActivity = -1;

            if (fighter.InActivity)
            {
                // Any move / attack / jump gets the fighter up; nothing else happens meanwhile.
                fighter.Move(Vector3.zero);
                if (GameInput.Move.sqrMagnitude > 0.2f || GameInput.LightAttackPressed || GameInput.HeavyAttackPressed ||
                    GameInput.KickPressed || GameInput.JumpPressed || GameInput.DodgePressed || GameInput.BlockHeld)
                    fighter.StopActivity();
                return;
            }

            Vector3 fwd = AimCamera.transform.forward; fwd.y = 0f; fwd.Normalize();
            Vector3 right = AimCamera.transform.right; right.y = 0f; right.Normalize();

            Vector2 m = GameInput.Move;
            Vector3 move = fwd * m.y + right * m.x;
            fighter.Move(move);

            if (fighter.Mounted != null)
            {
                // in the saddle: the horse goes where you steer it; blows down on either side; [E] gets down (slowly)
                // [E] gets down; at a run it is a leap off, into a roll
                if (GameInput.InteractPressed && fighter.MountAnim >= 1f) { if (fighter.RideSpeedNow < 3.5f) fighter.Dismount(); else fighter.LeapOff(); return; }
                // still climbing into the saddle: no blows, spur or weapon changes until he sits
                if (fighter.MountAnim < 1f) { fighter.Spur = false; fighter.SetCharge(false); fighter.SetBlock(false); return; }
                // F in the saddle: the horse rears up (it stands still while it is up)
                if (!fighter.Pillion && !fighter.Mounted.Wagon && GameInput.KickPressed) fighter.Mounted.RearUp();
                if (fighter.Mounted.Rearing) { fighter.Move(Vector3.zero); fighter.Spur = false; }
                if (fighter.Pillion)
                {
                    // on the croup: the other one steers; this one turns in the seat to strike or shoot where he aims
                    fighter.Spur = false;
                    if (fighter.Mounted.Wagon)
                    {
                        // beside the driver on a wagon's bench: he looks about, or shoots with the bow; nothing else
                        bool bow = fighter.CurrentWeapon != null && fighter.CurrentWeapon.Stats.IsBow && !fighter.Sheathed;
                        bool tries = GameInput.LightAttackPressed || GameInput.HeavyAttackPressed;
                        if (tries && !bow)
                        {
                            var ghb = Gladiator.UI.GameHUD.For(fighter);
                            if (ghb != null) ghb.ShowOwn("DESDE EL ASIENTO SOLO PUEDES USAR EL ARCO", 2f);
                        }
                        Vector3 aimB = PillionAim(fwd, right);
                        bool shooting = bow && (tries || GameInput.HeavyAttackHeld || fighter.IsAttacking);
                        if (bow && tries && !fighter.IsAttacking && aimB.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(aimB);
                        fighter.SetFacing(shooting && aimB.sqrMagnitude > 0.01f ? aimB : fighter.Mounted.Forward);
                        if (GameInput.SheathPressed) fighter.ToggleSheath();
                        if (GameInput.SwapPressed) { var swb = GetComponent<WeaponSwap>(); if (swb != null) swb.Swap(); }
                        if (bow && GameInput.LightAttackPressed) fighter.TryAttack(AttackType.Light);
                        if (bow && GameInput.HeavyAttackPressed) fighter.TryAttack(AttackType.Heavy);
                        fighter.SetCharge(bow && GameInput.HeavyAttackHeld);
                        fighter.SetBlock(false);
                        fighter.SetCrouch(false);
                        return;
                    }
                    bool fighting = GameInput.LightAttackPressed || GameInput.HeavyAttackPressed || GameInput.HeavyAttackHeld || GameInput.BlockHeld || fighter.IsAttacking;
                    Vector3 aim = PillionAim(fwd, right);
                    if ((GameInput.LightAttackPressed || GameInput.HeavyAttackPressed) && !fighter.IsAttacking && aim.sqrMagnitude > 0.01f)
                        transform.rotation = Quaternion.LookRotation(aim);
                    fighter.SetFacing(fighting && aim.sqrMagnitude > 0.01f ? aim : fighter.Mounted.Forward);
                    if (GameInput.SheathPressed) fighter.ToggleSheath();
                    if (GameInput.TorchPressed) { Torch.Ensure(fighter); fighter.ToggleTorch(); }
                    if (GameInput.SwapPressed) { var swp = GetComponent<WeaponSwap>(); if (swp != null) swp.Swap(); }
                    if (GameInput.LightAttackPressed) fighter.TryAttack(AttackType.Light);
                    if (GameInput.HeavyAttackPressed) fighter.TryAttack(AttackType.Heavy);
                    fighter.SetCharge(GameInput.HeavyAttackHeld);
                    fighter.SetBlock(GameInput.BlockHeld);
                    fighter.SetCrouch(false);
                    return;
                }
                // the jump key held, with no weapon in hand: the spur
                fighter.Spur = GameInput.SpurHeld && (fighter.CurrentWeapon == null || fighter.Sheathed);
                if (GameInput.SheathPressed) fighter.ToggleSheath();
                if (GameInput.TorchPressed) { Torch.Ensure(fighter); fighter.ToggleTorch(); }
                if (GameInput.SwapPressed) { var sw0 = GetComponent<WeaponSwap>(); if (sw0 != null) sw0.Swap(); }
                if (GameInput.LightAttackPressed) fighter.TryAttack(AttackType.Light);
                if (GameInput.HeavyAttackPressed) fighter.TryAttack(AttackType.Heavy);
                fighter.SetCharge(GameInput.HeavyAttackHeld);
                fighter.SetBlock(GameInput.BlockHeld);
                fighter.SetCrouch(false);
                return;
            }

            Vector3 face = Vector3.zero;
            var orbit = Orbit;
            if (orbit != null && orbit.ShoulderActive)
            {
                // Souls style: face where you walk; locked on, always face the rival.
                // An attack with a direction held snaps the body that way first.
                Fighter lockT = orbit.LockTarget;
                bool attackNow = GameInput.LightAttackPressed || GameInput.HeavyAttackPressed || GameInput.KickPressed;
                if (lockT != null) face = lockT.transform.position - transform.position;
                else if (move.sqrMagnitude > 0.01f)
                {
                    face = move;
                    if (attackNow && fighter.State != FighterState.Airborne && !fighter.IsAttacking)
                        transform.rotation = Quaternion.LookRotation(new Vector3(move.x, 0f, move.z));
                }
            }
            else if (GameInput.UsingGamepad)
            {
                Vector2 a = GameInput.AimStick;
                if (a.sqrMagnitude > 0.09f) face = fwd * a.y + right * a.x;
                else
                {
                    Fighter lockTarget = ClosestEnemy(SoftLockRange);
                    if (lockTarget != null) face = lockTarget.transform.position - transform.position;
                    else if (move.sqrMagnitude > 0.01f) face = move;
                }
            }
            else
            {
                Ray ray = MouseRay();
                var plane = new Plane(Vector3.up, transform.position + Vector3.up * 1f);
                if (plane.Raycast(ray, out float d)) face = ray.GetPoint(d) - transform.position;
            }
            face.y = 0f;
            if (face.sqrMagnitude > 0.04f) fighter.SetFacing(face);

            if (GameInput.SheathPressed) fighter.ToggleSheath(); // R: put the weapon away / draw it
            if (GameInput.TorchPressed) { Torch.Ensure(fighter); fighter.ToggleTorch(); } // H: the torch
            if (GameInput.SwapPressed)
            {
                // Q: the other weapon carried (the hoplite's spear / sword)
                var sw = GetComponent<WeaponSwap>();
                if (sw != null && sw.Swap())
                {
                    var gh = Gladiator.UI.GameHUD.For(fighter);
                    if (gh != null && fighter.CurrentWeapon != null) gh.ShowOwn(fighter.CurrentWeapon.Stats.Name.ToUpper(), 1f);
                }
            }
            if (!Supplies.Here && GameInput.PhalanxPressed && Phalanx.Instance != null) Phalanx.Instance.Request(fighter); // V: form up with the companions / break (chapter I: a tap of the healing wheel)
            if (GameInput.LightAttackPressed)
            {
                // covered (block held) + light: the thrust over the shield, the guard stays up
                if (!(GameInput.BlockHeld && fighter.WeaponInHand && fighter.TryShieldThrust()) && !(GameInput.BlockHeld && fighter.WeaponInHand && fighter.IsAttacking))
                    fighter.TryAttack(AttackType.Light);
            }
            if (GameInput.HeavyAttackPressed) fighter.TryAttack(AttackType.Heavy);
            if (GameInput.KickPressed)
            {
                // leading the phalanx the kick button is the order to shove (othismos)
                if (Phalanx.Instance != null && Phalanx.Instance.LocalLeads) Phalanx.Instance.Order(fighter, Phalanx.OrderPush);
                else fighter.TryAttack(AttackType.Kick);
            }

            // G: a tap drops the weapon at your feet; held for 0.35 s it throws it.
            bool g = GameInput.DropHeld;
            if (g) dropHeldTime += Time.deltaTime;
            if (g && !dropHandled && dropHeldTime >= 0.35f) { dropHandled = true; if (fighter.Hauling != null) BodyCarry.Throw(fighter); else fighter.TryThrow(); }
            if (!g)
            {
                if (dropHeldTime > 0f && !dropHandled) { if (fighter.Hauling != null) BodyCarry.Drop(fighter); else fighter.DropAtFeet(); }
                dropHeldTime = 0f;
                dropHandled = false;
            }
            fighter.SetCharge(GameInput.HeavyAttackHeld);
            // under the arrows E (use) covers too: the shield goes up over the head
            bool arrowCover = Phalanx.Cover && GameInput.InteractHeld;
            fighter.SetBlock(GameInput.BlockHeld || arrowCover);
            fighter.ShieldOverhead = Phalanx.Cover && (GameInput.BlockHeld || arrowCover);
            fighter.SetCrouch(GameInput.CrouchHeld);

            bool hauling = fighter.Hauling != null;
            // crouching behind a foe, a dagger on you: E taps to knock him out, held to kill him
            bool tookDown = Takedowns();
            NearbyWeapon = hauling || tookDown ? null : Weapon.FindNearestGround(transform.position, Fighter.PickupRadius);
            bool picked = tookDown || NearbyWeapon != null && GameInput.InteractPressed && fighter.TryPickup(NearbyWeapon);
            // a body on the shoulder: E puts it down
            if (hauling && GameInput.InteractPressed) { BodyCarry.Drop(fighter); picked = true; }
            // no weapon there: a fallen body to lift onto the shoulder
            NearbyBody = !hauling && NearbyWeapon == null && BodyCarry.CanLift(fighter) ? BodyCarry.Nearest(fighter) : null;
            if (!picked && NearbyBody != null && GameInput.InteractPressed && BodyCarry.PickUp(fighter, NearbyBody)) picked = true;
            // nothing of that: a horse to get up on
            NearbyHorse = NearbyWeapon == null && NearbyBody == null && !hauling ? HorseRide.NearestFor(fighter, transform.position, 2.6f) : null;
            if (!picked && NearbyHorse != null && GameInput.InteractPressed && fighter.TryMount(NearbyHorse))
            {
                picked = true;
                var gh = Gladiator.UI.GameHUD.For(fighter);
                if (gh != null) gh.ShowOwn(NearbyHorse.Wagon ? (fighter.Pillion ? "¡AL CARRO!   VAS DE ACOMPAÑANTE: SOLO PUEDES MIRAR O USAR EL ARCO   [E] BAJAR" : "¡AL CARRO!   W / A / D: GUIAR A LOS CABALLOS   [E] BAJAR")
                                               : fighter.Pillion ? "¡A LA GRUPA!   TU COMPAÑERO LLEVA EL CABALLO   CLIC: ATACAR / DISPARAR   [E] BAJAR"
                                                               : "¡A CABALLO!   CLIC: GOLPEAR A LOS LADOS   [E] BAJAR", 3f);
            }
            // Gamepad A is both pick up and jump: picking up wins.
            if (!picked && GameInput.JumpPressed) fighter.TryJump(move);
            if (GameInput.DodgePressed) fighter.TryDodge(move);
        }

        /// <summary>On the croup: where he aims (the shoulder camera's look or the lock-on, the right stick, the mouse).</summary>
        /// <summary>The foe a takedown can be done on now (the HUD's line), and the one E is being held on.</summary>
        public Fighter NearbyVictim { get; private set; }
        Fighter takeOn; float takeHeld;

        /// <summary>E on a foe from behind: a tap knocks him out when let go, held long enough kills him. True while
        /// E is about that (nothing else takes it).</summary>
        bool Takedowns()
        {
            if (takeOn != null)
            {
                if (!Takedown.Victim(fighter, takeOn) || !Takedown.CanDo(fighter)) { takeOn = null; return false; }
                if (GameInput.InteractHeld)
                {
                    takeHeld += Time.deltaTime;
                    if (takeHeld >= Takedown.HoldToKill) { Takedown.Do(fighter, takeOn, true); takeOn = null; }
                    return true;
                }
                Takedown.Do(fighter, takeOn, false);
                takeOn = null;
                return true;
            }
            NearbyVictim = Takedown.Target(fighter);
            if (NearbyVictim != null && GameInput.InteractPressed) { takeOn = NearbyVictim; takeHeld = 0f; return true; }
            return false;
        }

        /// <summary>Tests: the takedown as E would do it (a tap, or held).</summary>
        public bool DebugTakedown(bool kill) { var t = Takedown.Target(fighter); return t != null && Takedown.Do(fighter, t, kill); }

        Vector3 PillionAim(Vector3 fwd, Vector3 right)
        {
            Vector3 face = Vector3.zero;
            var orbit = Orbit;
            if (orbit != null && orbit.ShoulderActive)
                face = orbit.LockTarget != null ? orbit.LockTarget.transform.position - transform.position : fwd;
            else if (GameInput.UsingGamepad)
            {
                Vector2 a = GameInput.AimStick;
                if (a.sqrMagnitude > 0.09f) face = fwd * a.y + right * a.x;
                else { var e = ClosestEnemy(SoftLockRange); face = e != null ? e.transform.position - transform.position : fwd; }
            }
            else
            {
                Ray ray = MouseRay();
                var plane = new Plane(Vector3.up, transform.position);
                if (plane.Raycast(ray, out float d)) face = ray.GetPoint(d) - transform.position;
            }
            face.y = 0f;
            return face.sqrMagnitude > 0.01f ? face.normalized : Vector3.zero;
        }

        // ------------------------------------------------------------------ the horse slot of the T wheel
        /// <summary>A free horse here he could claim (the one he rides, or one beside him).</summary>
        HorseRide ClaimableHere()
        {
            if (fighter.Mounted != null)
                return !fighter.Pillion && !fighter.Mounted.Wagon && fighter.Mounted.Owner == null ? fighter.Mounted : null;
            var h = HorseRide.Nearest(transform.position, 4f);
            return h != null && !h.Wagon && h.Owner == null && h.Passenger == null ? h : null;
        }

        string HorseLabel() => ClaimableHere() != null ? "RECLAMAR ESTE CABALLO" : "LLAMAR AL CABALLO";

        /// <summary>The colour of this player's saddle cloth: his colour in the room online, red alone.</summary>
        Color ClothColour()
        {
            var ns = Gladiator.Net.NetSession.Instance;
            int c = ns != null && ns.Active && ns.Local != null ? ns.Local.Color : 0;
            return Gladiator.Net.NetSession.TeamColors[Mathf.Clamp(c, 0, Gladiator.Net.NetSession.TeamColors.Length - 1)];
        }

        void HorseOrder()
        {
            var gh = Gladiator.UI.GameHUD.For(fighter);
            var claim = ClaimableHere();
            var mine = HorseRide.OwnedBy(fighter);
            if (claim != null)
            {
                claim.Claim(fighter, ClothColour(), true);
                gh?.ShowOwn(mine != null && mine != claim ? "CABALLO RECLAMADO (EL ANTERIOR QUEDA LIBRE): SOLO TU LO LLEVAS"
                                                              : "CABALLO RECLAMADO: SOLO TU LO LLEVAS.  [T] MANTENIDO: LLAMARLO", 3.5f);
                return;
            }
            if (mine == null) { gh?.ShowOwn("AUN NO TIENES CABALLO: ACERCATE A UNO LIBRE (O SUBETE) Y RECLAMALO CON [T]", 3.5f); return; }
            if (fighter.Mounted == mine) { gh?.ShowOwn("YA VAS EN TU CABALLO", 2f); return; }
            if (fighter.Mounted != null) { gh?.ShowOwn("BAJA DEL CABALLO PARA LLAMAR AL TUYO", 2.5f); return; }
            if (mine.Rider != null) { gh?.ShowOwn("TU CABALLO VA OCUPADO", 2f); return; }
            mine.CallTo(fighter, true);
            gh?.ShowOwn("LLAMAS A TU CABALLO...", 2f);
        }

        Fighter ClosestEnemy(float range)
        {
            Fighter best = null;
            float bestD = range * range;
            foreach (var f in Fighter.All)
            {
                if (f == fighter || !f.IsAlive || !fighter.IsFoe(f)) continue;
                float d = (f.transform.position - transform.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = f; }
            }
            return best;
        }
    }
}

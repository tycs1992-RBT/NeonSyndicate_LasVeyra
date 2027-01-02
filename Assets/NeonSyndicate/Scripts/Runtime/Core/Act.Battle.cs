using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The buttons of the crystal battle. "Bare" means on foot with the gauntlets or another close weapon in hand, no gun: then
    /// the buttons that belong to guns do something for the gauntlets instead. R (X on a controller) claps his hands and changes
    /// the pairs, X (LB with RT) is the special of the second style, C (Y in a fight) calls the pet, 1 to 4 (the D-pad) are the
    /// quick powers. With the guard or aim button held his palms are open: the attack button is the palm blast, held it is the
    /// beam, R (X) the volley, and X (RT) the far move of his style. With a gun out every one of them has its old meaning.
    /// </summary>
    public static partial class Act
    {
        /// <summary>A press shorter than this is a tap where the same button also has a hold.</summary>
        public const float TapTime = 0.22f;

        /// <summary>On foot, with no gun and nothing to throw in his hands.</summary>
        public static bool Bare
        {
            get
            {
                PlayerController p = Game.Player;
                return p != null && !p.InVehicle && p.Weapons != null && p.Weapons.Current != null && p.Weapons.Current.Fire == FireKind.Melee;
            }
        }

        /// <summary>A fight is on and his hands are bare: the context button of the pad calls the pet, held it still uses things.</summary>
        public static bool BareFight { get { return Bare && (CombatDirector.InCombat || HeartfallSystem.Fights); } }

        /// <summary>What stands beside him wants the held button of a fight for itself: a full anchor or a fallen ally of a Heartfall, or his pet's back.</summary>
        public static bool UseFirst
        {
            get
            {
                Interactable near = Game.Player != null ? Game.Player.Focus : null;
                return near != null && (near.FirstInFight || near.Priority >= Interactable.BattlePriority);
            }
        }

        /// <summary>
        /// In a fight with bare hands LB has been guarding for a while: RB is then a blow out of the guard, not the Third Eye.
        /// The Third Eye asks for both bumpers at nearly the same moment.
        /// </summary>
        private static bool GuardFirst { get { return BareFight && Pad.Held(PadButton.LB) && Pad.HeldTime(PadButton.LB) > 0.2f; } }

        /// <summary>His palms are open and aim: right mouse button (which also guards) or LT.</summary>
        public static bool FarAimHeld { get { return Free && Bare && (GInput.GameMouse(1) || (PadFree && Pad.Held(PadButton.LT)) || (Game.Player != null && Game.Player.Kneels)); } }

        /// <summary>The palm blast: the attack button (left mouse, RB) went down while the palms aim.</summary>
        public static bool PalmDown { get { return FarAimHeld && (GInput.GameMouseDown(0) || (PadFree && !Pad.Held(PadButton.LB) && Pad.Down(PadButton.RB))); } }

        /// <summary>The beat of a clash: an attack button (left mouse, RB, RT) went down, whatever else he holds.</summary>
        public static bool ClashPress { get { return Free && (GInput.GameMouseDown(0) || (PadFree && (Pad.Down(PadButton.RB) || Pad.Down(PadButton.RT)))); } }

        /// <summary>The button of the palm blast is still held: after a moment both palms send the beam.</summary>
        public static bool PalmHeld { get { return FarAimHeld && (GInput.GameMouse(0) || (PadFree && Pad.Held(PadButton.RB))); } }

        /// <summary>The volley from spread fingers: R, or a tap of X on a controller, while the palms aim.</summary>
        public static bool VolleyDown { get { return FarAimHeld && (GInput.Down(Keys.Reload) || (PadFree && Pad.Tapped(PadButton.West))); } }

        /// <summary>The far move of his style: X, the front side button of a mouse, or RT, while the palms aim.</summary>
        public static bool FarDown
        {
            get { return FarAimHeld && (GInput.Down(Keys.Cover) || Side(true, true) || (PadFree && !Pad.Held(PadButton.LB) && Pad.Down(PadButton.RT))); }
        }

        /// <summary>The button of the far move is still held (it charges the cannon and draws the bow).</summary>
        public static bool FarHeld { get { return Free && (GInput.Held(Keys.Cover) || Side(true, false) || (PadFree && Pad.Held(PadButton.RT))); } }

        /// <summary>The clap that changes the pairs of gauntlets: R, or a tap of X on a controller. With the palms open the same button is the volley.</summary>
        public static bool SwapHands { get { return Free && Bare && !FarAimHeld && (GInput.Down(Keys.Reload) || (PadFree && Pad.Tapped(PadButton.West))); } }

        /// <summary>The special of the second style: X, the front side button of a mouse, or LB with RT. With the palms open the same key is the far move.</summary>
        public static bool HandSpecial
        {
            get { return Free && Bare && ((!FarAimHeld && (GInput.Down(Keys.Cover) || Side(true, true))) || (PadFree && Pad.Held(PadButton.LB) && Pad.Down(PadButton.RT))); }
        }

        /// <summary>The form wheel: Y held, or LB with D-pad right held. Down starts it, HeldRaw also reads while the wheel owns the input.</summary>
        public static bool FormWheelDown { get { return Free && (GInput.Down(ArmKey) || PadChordDown(PadButton.DRight)); } }
        public static bool FormWheelHeldRaw { get { return GInput.Held(ArmKey) || (Pad.Connected && Pad.Held(PadButton.LB) && Pad.Held(PadButton.DRight)); } }

        /// <summary>In an open form wheel this button gives the form to the off hand: the right mouse button or RB.</summary>
        public static bool WheelOffHand { get { return GInput.MouseDown(1) || (Pad.Connected && Pad.Down(PadButton.RB)); } }

        // ------------------------------------------------------------------ the four quick powers

        private static readonly float[] NumberAt = { -9f, -9f };
        private static readonly bool[] NumberDone = { true, true };
        private static int _numberFrame = -1;
        private static readonly bool[] NumberTap = new bool[2], NumberHold = new bool[2];

        private static bool HasGadget(int slot) { return Game.Gadgets != null && Game.Gadgets.ClaimsNumberKey(slot + 1); }

        /// <summary>Keys 1 and 2 are shared: a tap casts the quick power, a hold readies the gadget. Worked out once per frame.</summary>
        private static void TickNumbers()
        {
            if (_numberFrame == Time.frameCount) return;
            _numberFrame = Time.frameCount;
            for (int i = 0; i < 2; i++)
            {
                NumberTap[i] = NumberHold[i] = false;
                bool down = GInput.Down(GadgetKey(i)) || GInput.Down(GadgetPadKey(i)), held = GInput.Held(GadgetKey(i)) || GInput.Held(GadgetPadKey(i));
                if (down)
                {
                    NumberAt[i] = Time.unscaledTime;
                    NumberDone[i] = false;
                    // Without a gadget in the slot there is nothing to wait for.
                    if (!HasGadget(i)) { NumberTap[i] = true; NumberDone[i] = true; }
                }
                if (NumberDone[i]) continue;
                if (held && Time.unscaledTime - NumberAt[i] >= TapTime) { NumberHold[i] = true; NumberDone[i] = true; }
                else if (!held) { NumberTap[i] = Time.unscaledTime - NumberAt[i] < TapTime + 0.05f; NumberDone[i] = true; }
            }
        }

        /// <summary>
        /// LB has been held as a guard for a moment in a fight or a breach. D-pad right then casts its quick power: only a quick LB with
        /// D-pad right draws the gun, so nobody pulls one out by accident behind his guard.
        /// </summary>
        public static bool LongGuard { get { return Bare && (CombatDirector.InCombat || HordeSystem.InBreach) && Pad.Held(PadButton.LB) && Pad.HeldTime(PadButton.LB) > 0.2f; } }

        /// <summary>One of the four quick powers (0 to 3) was asked for: keys 1 to 4, or a tap of the D-pad (left, up, right, down).</summary>
        public static bool QuickPower(int i)
        {
            if (!Free || !Bare || i < 0 || i > 3) return false;
            if (i < 2)
            {
                TickNumbers();
                if (NumberTap[i]) return true;
            }
            else if (GInput.Down(i == 2 ? KeyCode.Alpha3 : KeyCode.Alpha4)) return true;
            if (!PadFree || (Pad.Held(PadButton.LB) && !(i == 2 && LongGuard))) return false;
            return Pad.Tapped(i == 0 ? PadButton.DLeft : i == 1 ? PadButton.DUp : i == 2 ? PadButton.DRight : PadButton.DDown);
        }

        /// <summary>The same keys while a wheel owns the input: they put the chosen power on a quick button.</summary>
        public static int QuickSlotRaw
        {
            get
            {
                for (int i = 0; i < 4; i++) if (GInput.Down(KeyCode.Alpha1 + i)) return i;
                if (!Pad.Connected) return -1;
                if (Pad.Down(PadButton.DUp)) return 1;
                if (Pad.Down(PadButton.DRight)) return 2;
                if (Pad.Down(PadButton.DDown)) return 3;
                return Pad.Down(PadButton.West) ? 0 : -1;
            }
        }

        // ------------------------------------------------------------------ the pet and the context button

        /// <summary>The pet is called with C while no gun is out.</summary>
        private static bool PetKeyDown { get { return Bare && GInput.Down(Keys.Shoulder); } }
        private static bool PetKeyHeld { get { return Bare && GInput.Held(Keys.Shoulder); } }

        /// <summary>Y on a controller in a fight: a tap calls the pet unless an enemy can be finished.</summary>
        private static bool PadPetTap
        {
            get
            {
                if (!PadFree || !BareFight || UnleashPad || !Pad.Tapped(PadButton.North)) return false;
                PlayerController p = Game.Player;
                return p.Combat == null || (p.Combat.FinishTarget == null && !p.Combat.Finishing);
            }
        }

        /// <summary>He sits on his pet: there a held Y gets him off, and LB with D-pad up makes them one.</summary>
        private static bool OnPet { get { PlayerController p = Game.Player; return p != null && p.Mounted; } }

        /// <summary>Y held on a controller in a fight: the pet and he become one (with a full bond, a master already before), or two again.</summary>
        public static bool PadFormHold { get { return Game.Bonds != null && Game.Bonds.HoldMakesOne && !OnPet && !UseFirst && PadFree && BareFight && !UnleashPad && Pad.HoldStarted(PadButton.North); } }

        /// <summary>
        /// The held button that makes a master and him one: C, or LB with D-pad up while no fight runs or he rides (in a fight on foot Y
        /// does it, and LB with D-pad up opens the hearts, as U always does).
        /// </summary>
        public static bool PetOneHeld
        {
            get
            {
                if (PetKeyHeld) return true;
                return Pad.Connected && (!BareFight || OnPet) && Pad.Held(PadButton.LB) && Pad.Held(PadButton.DUp);
            }
        }

        /// <summary>Y on a controller in a fight ends a dazed enemy at once.</summary>
        public static bool PadFinish { get { return PadFree && BareFight && !UnleashPad && Pad.Down(PadButton.North); } }

        /// <summary>LT held while the two buttons of the bond do something (the Link, Unleash, a great attack): Y belongs to that.</summary>
        private static bool UnleashPad
        {
            get
            {
                BondSystem b = Game.Bonds;
                return b != null && Pad.Held(PadButton.LT) && (b.UnleashOn || b.LineOn || b.Whole || b.UnleashReady || b.LineReady);
            }
        }

        /// <summary>
        /// The two buttons of the bond went down: the right mouse button held and C, on a controller LT held and Y. They draw the Link, a
        /// master with a full bond takes its ancient shape with them, and the one being gives its great attack.
        /// </summary>
        public static bool BondChordDown { get { return Free && Bare && ((GInput.GameMouse(1) && GInput.Down(Keys.Shoulder)) || (PadFree && Pad.Held(PadButton.LT) && Pad.Down(PadButton.North))); } }

        /// <summary>C or Y is still held after those two went down.</summary>
        public static bool BondKeyHeld { get { return Free && (GInput.Held(Keys.Shoulder) || (PadFree && Pad.Held(PadButton.North))); } }
    }
}

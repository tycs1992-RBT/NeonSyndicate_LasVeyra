using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The buttons of the Link and the trade of places. Right mouse button and C (LT and Y) draw the line at once; with a master whose bar
    /// is full a tap is Unleash and a held press is the line. While the line holds, the pet button alone trades places, and the two buttons
    /// held let go of it.
    /// </summary>
    public sealed partial class BondSystem
    {
        private float _chordT = -1f, _tradeAt, _tradeTurn, _tradeYaw, _tradeWish;
        private bool _lineWaitUp;

        /// <summary>One frame of the two buttons. True while they (or the press that just did something) own the pet button.</summary>
        private bool TickLineButton()
        {
            bool key = Act.BondKeyHeld;
            // A press while the pet still leaps to its place is remembered: the two trade as soon as it stands there.
            if (_tradeWish > 0f && (!_lineOn || Time.time > _tradeWish)) _tradeWish = 0f;
            if (_tradeWish > 0f && _lineAtPlace)
            {
                _tradeWish = 0f;
                TradePlaces();
            }
            if (_lineWaitUp)
            {
                if (!key) _lineWaitUp = false;
                return true;
            }
            if (_chordT >= 0f)
            {
                _chordT += Time.unscaledDeltaTime;
                if (!key)
                {
                    _chordT = -1f;
                    if (_lineOn) TradePlaces();
                    else TryUnleash();
                    return true;
                }
                if (_chordT < BondLineRules.HoldSeconds) return true;
                _chordT = -1f;
                _lineWaitUp = true;
                if (_lineOn) EndLine(null);
                else StartLine();
                return true;
            }
            if (!Act.BondChordDown) return false;
            CompanionRecord r = Active;
            if (r == null) return false;
            if (_whole)
            {
                // As one the two buttons are the great attack.
                _lineWaitUp = true;
                TryGreat();
                return true;
            }
            if (_lineOn)
            {
                _chordT = 0f;
                ShowPress(r);
                return true;
            }
            bool unleash = UnleashReady;
            string why = WhyNoLine();
            if (unleash && why.Length == 0)
            {
                _chordT = 0f;
                ShowPress(r);
                return true;
            }
            if (unleash || why.Length == 0)
            {
                _lineWaitUp = true;
                if (unleash) TryUnleash();
                else StartLine();
                return true;
            }
            // In a fight a press that does nothing says why. Outside of one the pet button stays what it is.
            if (!CombatDirector.InCombat || !Partner(r) || _formOn) return false;
            _lineWaitUp = true;
            PlayRefuse(true);
            Say(why, 2.5f, true);
            return true;
        }

        /// <summary>A press that waits for a tap or a hold shows on his hand at once.</summary>
        private void ShowPress(CompanionRecord r)
        {
            PlayerController pl = Game.Player;
            if (_body != null) _body.Glow(1.6f);
            if (pl != null && Game.Fx != null) Game.Fx.CrystalBurst(ArmWeapons.HandPoint(pl, !_lineRight), PetHeartRules.Crystal(HeartOf(r)), 6, 0.22f);
        }

        /// <summary>He and the pet change places along the line. Also the door for tests. False only when no line is drawn.</summary>
        public bool TradePlaces()
        {
            CompanionRecord r = Active;
            PlayerController pl = Game.Player;
            if (!_lineOn || r == null || pl == null || _body == null) return false;
            if (!_lineAtPlace)
            {
                _tradeWish = Time.time + BondLineRules.TradeWish;
                return true;
            }
            if (Time.time < _tradeAt || pl.IsRagdolled || pl.Climbing || _body.Leaping) return true;
            int stage = StageOf(r);
            Vector3 his = pl.transform.position, pet = _body.transform.position, its = pet;
            RaycastHit hit;
            if (Physics.Raycast(pet + Vector3.up * 1.2f, Vector3.down, out hit, 7f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) its = hit.point;
            Vector3 along = MathUtil.Flat(its - his).normalized, to = his;
            bool room = false;
            for (int i = 0; i < 4 && !room; i++)
            {
                to = his + along * (1.1f * i);
                room = LineRoomFor(stage, ref to);
            }
            if (!room)
            {
                _tradeAt = Time.time + 0.5f;
                PlayRefuse(true);
                Say("No room for " + NameOf(r) + " where you stand.", 2f, true);
                return true;
            }
            WarFamily f = HeartOf(r);
            Vector3 up = Vector3.up * 1.1f;
            _tradeAt = Time.time + BondLineRules.TradeRest;
            _linkMeter = Mathf.Max(0.001f, _linkMeter - BondLineRules.TradeCosts);
            _oneSafeUntil = Mathf.Max(_oneSafeUntil, Time.time + BondLineRules.TradeSafe);
            TradeCuts(r, pl, his, its);
            BondLineFx.Trade(his + up, its + up, f, BondLineRules.TradeSeconds);
            float tall = PetStageRules.BodyHeight(r.Archetype, stage);
            PetFx.Unfold(to + Vector3.up * (tall * 0.5f), to, f, tall, 0.35f);
            Vector3 middle = _lineMiddle != Vector3.zero ? _lineMiddle : (his + its) * 0.5f, face = MathUtil.Flat(middle - its), petFace = MathUtil.Flat(middle - to);
            float yaw = MathUtil.YawOf(face.sqrMagnitude > 0.04f ? face : -along);
            _body.ClearAction();
            _body.Teleport(to + Vector3.up * (_body.Profile.Locomotion == CompanionLocomotion.Hover ? _body.Profile.HoverHeight : 0f), MathUtil.YawOf(petFace.sqrMagnitude > 0.04f ? petFace : along));
            _revealT = 0.18f;
            _body.SetDissolve(0.7f);
            _body.Glow(2f);
            // The dusk beast carries him up: he arrives over them and can fall on them.
            pl.Teleport(its + Vector3.up * (r.Archetype == BondIds.VioletWyvern ? 3f : 0.05f), yaw);
            _tradeYaw = yaw;
            _tradeTurn = pl.Combat == null || pl.Combat.LockTarget == null ? 0.3f : 0f;
            _lineSpot = to;
            _lineHeroWas = pl.transform.position;
            _linePetWas = _body.transform.position;
            _lineFoes.Clear();
            BattleSounds.Play(BattleSounds.Clip.Slip, f, its + up, 0.8f, 0.9f);
            PetSounds.Play(PetSounds.Clip.Leap, to + up, 0.7f, 1.1f);
            CombatDirector.HitStop(0.05f);
            if (Game.Cam != null) Game.Cam.Shake(0.18f);
            Pad.Rumble(0.4f, 0.7f, 0.15f);
            MoveBook.Used("pet.trade");
            _cardRefreshH8S = 0f;
            return true;
        }

        /// <summary>Ground and room for a body of this stage, whoever sees it.</summary>
        private static bool LineRoomFor(int stage, ref Vector3 spot)
        {
            RaycastHit hit;
            if (!Physics.Raycast(spot + Vector3.up * 1.6f, Vector3.down, out hit, 4.6f, Layers.WorldMask, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.55f || !RoomAt(hit.point, stage)) return false;
            spot = hit.point;
            return true;
        }

        /// <summary>Whoever stands on the line while they change places takes a full cut and reels.</summary>
        private void TradeCuts(CompanionRecord r, PlayerController pl, Vector3 a, Vector3 b)
        {
            _lineNear.Clear();
            _lineNear.AddRange(LootCombat.FoesAround((a + b) * 0.5f + Vector3.up, MathUtil.Flat(b - a).magnitude * 0.5f + 1.6f, pl.gameObject));
            int n = 0;
            for (int i = 0; i < _lineNear.Count && n < 16; i++)
            {
                CharacterBase c = _lineNear[i];
                if (c == null || c.IsDead || !IsHostileTarget(c) || c.NeverHarmed || c.InVehicle) continue;
                float along, side = BondLineRules.Beside(a, b, c.transform.position, out along);
                if (along < 0f || along > 1f || Mathf.Abs(side) > BondLineRules.TradeWide + Girth(c) || Mathf.Abs(c.transform.position.y - Mathf.Lerp(a.y, b.y, along)) > 2.8f) continue;
                n++;
                LineCut(r, pl, c, new LineFoe(), along, 1f);
                if (c != null && !c.IsDead && !Creature.InSwarm(c)) Pin(c, 0.5f);
            }
            _lineNear.Clear();
        }

        /// <summary>After a trade the camera swings round, so that he looks at the crowd again.</summary>
        private void TickTrade(PlayerController pl)
        {
            if (_tradeTurn <= 0f) return;
            _tradeTurn -= Time.unscaledDeltaTime;
            if (Game.Cam == null || pl == null) return;
            float left = Mathf.DeltaAngle(Game.Cam.Yaw, _tradeYaw);
            Game.Cam.Yaw += left * Mathf.Clamp01(Time.unscaledDeltaTime * 14f);
            if (_tradeTurn <= 0f || Mathf.Abs(left) < 1f) _tradeTurn = 0f;
        }
    }
}

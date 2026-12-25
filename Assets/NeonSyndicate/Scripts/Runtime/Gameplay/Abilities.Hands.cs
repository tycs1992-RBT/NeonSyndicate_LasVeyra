using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The powers leave his hands. Every cast begins with the hand shape of its power (PowerHandLook): the light of the family
    /// runs into the hand for a tenth of a second, then the power starts at that hand and an echo hand of crystal light shows
    /// what he did. A power that saves his life (ward, step, dash, mend) acts at once and shows the hand while it acts. Nothing
    /// here changes a cost, a damage number, a cooldown or a save.
    /// </summary>
    public sealed partial class Abilities
    {
        /// <summary>False: every power acts in the frame of the button press again (the hand shape and the echo hand still show).</summary>
        public bool HandGather = true;
        /// <summary>True: the older throwing arm plays as well (it was the only arm before the hand poses of the powers).</summary>
        public bool OldThrowArm;

        private const float WellSeconds = 0.6f;

        private int _handPower = -1, _handLast = -1, _handShown = -1;
        private float _handIn, _handWait = 0.1f;
        private bool _handNow;
        private EchoHand _wellHand;
        private float _wellAge = -1f, _wellSize;
        private Vector3 _wellAt;
        private Quaternion _wellTurn = Quaternion.identity;
        private bool _handAimed;
        private Vector3 _handAim;
        private float _handAimIn;

        /// <summary>
        /// Called by Cast once the press is known to be allowed. True: the hand gathers its light first and Cast comes again
        /// by itself when it is full (at most PowerHandLook.MostGather later); the press counts as taken.
        /// </summary>
        private bool HandHolds(int index, PlayerController p)
        {
            if (_handNow)
            {
                _handLast = index;
                _handAimed = false;
                return false;
            }
            if (_handPower >= 0) return true;
            bool caught = p.Combat != null && p.Combat.HasCaught;
            float wait = HandGather ? PowerHandLook.Gather(index, p.InVehicle, caught) : 0f;
            if (wait <= 0f)
            {
                _handLast = index;
                _handAimed = false;
                return false;
            }
            _handPower = index;
            _handIn = _handWait = wait;
            HandShow(index, p, wait + 0.3f);
            return true;
        }

        /// <summary>A power that falls onto a place says where and after how many seconds (the first place of a cast counts).</summary>
        private void HandAims(Vector3 at, float seconds)
        {
            if (_handAimed) return;
            _handAimed = true;
            _handAim = at;
            _handAimIn = seconds;
        }

        /// <summary>The hand snaps into the shape of the power and the family's light runs into it.</summary>
        private void HandShow(int index, PlayerController p, float seconds)
        {
            _handShown = index;
            if (p.InVehicle || p.Rig == null) return;
            if (p.Anim != null) p.Anim.CastPower(index);
            HandGlow(index, p, CrystalPowerRules.KindOf(index) == PowerKind.Heavy ? 0.62f : 0.42f, seconds);
        }

        /// <summary>The glow on the hand or the hands that cast this power.</summary>
        private void HandGlow(int index, PlayerController p, float size, float seconds)
        {
            if (p.Rig == null) return;
            PowerHandSide side = PowerHandLook.Of(index).Side;
            WarFamily f = CrystalPowerRules.FamilyOf(index);
            if (side != PowerHandSide.Left && p.Rig.HandR != null) Visuals.Hand(f, p.Rig.HandR, size, seconds);
            if (side != PowerHandSide.Right && p.Rig.HandL != null) Visuals.Hand(f, p.Rig.HandL, size, seconds);
        }

        /// <summary>Family of the power, rarity of the pair he wears (or -1 for the bare crystal), bigger in a breach.</summary>
        private static HandTone HandToneOf(int index)
        {
            LootGauntletSave worn = LootGauntlets.WornOf(Gauntlets.Main);
            return new HandTone(CrystalPowerRules.FamilyOf(index), worn != null ? worn.Rarity : -1, HordeSystem.InBreach);
        }

        /// <summary>The flat way he casts: toward the crosshair, or the way he stands when that lies behind him.</summary>
        private static Vector3 HandForward(PlayerController p)
        {
            Vector3 body = MathUtil.Flat(p.transform.forward), aim = MathUtil.Flat(p.AimPoint - p.transform.position);
            if (body.sqrMagnitude < 0.0001f) body = Vector3.forward;
            body.Normalize();
            if (aim.sqrMagnitude < 0.25f) return body;
            aim.Normalize();
            return Vector3.Dot(aim, body) < -0.2f ? body : aim;
        }

        /// <summary>Where the hand of a power is when the power leaves it. Never behind a wall: then it is the chest.</summary>
        private static Vector3 HandPlace(PlayerController p, PowerHandLookRow row)
        {
            Vector3 chest = p.ChestPosition, forward = HandForward(p);
            Vector3 at = PowerHandLook.LeavePoint(row.Leave, row.Side, p.transform.position, chest, forward, Vector3.Cross(Vector3.up, forward));
            if (row.Leave != PowerHandPlace.Ground && Physics.Linecast(chest, at, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return chest;
            return at;
        }

        /// <summary>The start of a shot on foot: the palm, the fist or the fingertips of the power that was cast last.</summary>
        private Vector3 HandStart(PlayerController p)
        {
            PowerHandLookRow row = PowerHandLook.Of(_handLast);
            if (!PowerHandLook.Shoots(row.Leave)) row = PowerHandLook.Of(CrystalPowerRules.Sunbolt);
            return HandPlace(p, row);
        }

        /// <summary>The casting hand itself this frame (the middle of both for two hands), for the light that gathers on it.</summary>
        private static Vector3 HandBone(PlayerController p, PowerHandLookRow row)
        {
            if (p.Rig == null || p.Rig.HandR == null || p.Rig.HandL == null) return HandPlace(p, row);
            if (row.Side == PowerHandSide.Both) return (p.Rig.HandR.position + p.Rig.HandL.position) * 0.5f;
            return row.Side == PowerHandSide.Left ? p.Rig.HandL.position : p.Rig.HandR.position;
        }

        /// <summary>Every frame: the gather runs out and lets the power go, and the hand above a gravity well closes.</summary>
        private void TickHands(PlayerController p)
        {
            if (_handPower >= 0)
            {
                if (p.IsDead || p.IsRagdolled) _handPower = -1;
                else
                {
                    if (Time.timeScale > 0f) _handIn -= Time.unscaledDeltaTime;
                    HandFx.Gather(HandBone(p, PowerHandLook.Of(_handPower)), HandToneOf(_handPower), 1f - Mathf.Clamp01(_handIn / Mathf.Max(0.01f, _handWait)));
                    if (_handIn <= 0f)
                    {
                        int index = _handPower;
                        _handPower = -1;
                        _handNow = true;
                        try { Cast(index); }
                        finally { _handNow = false; }
                        _handShown = -1;
                    }
                }
            }
            if (_wellAge < 0f) return;
            _wellAge += Time.deltaTime;
            if (_wellHand == null || _wellAge >= WellSeconds)
            {
                if (_wellHand != null) _wellHand.Break(Vector3.down * 4f);
                _wellHand = null;
                _wellAge = -1f;
                return;
            }
            float t = _wellAge / WellSeconds;
            // It sinks onto the well while it closes.
            _wellHand.Set(_wellAt + Vector3.down * (_wellSize * 0.35f * t), _wellTurn, _wellSize * Mathf.Lerp(1f, 0.7f, t), Mathf.Clamp01(_wellAge / 0.12f));
        }

        /// <summary>A cast worked: the hand shows (when it did not gather before) and the echo hand of the power leaves it.</summary>
        private void HandCast(int index, PlayerController p)
        {
            if (_handShown != index) HandShow(index, p, 0.35f);
            _handShown = -1;
            PowerHandLookRow row = PowerHandLook.Of(index);
            if (p.InVehicle && row.Leave != PowerHandPlace.Vehicle) return;
            HandTone tone = HandToneOf(index);
            bool calm = PowerFx.Calm, left = row.Side == PowerHandSide.Left;
            float size = PowerHandLook.EchoSize(index, tone.Crowd, calm);
            int count = PowerHandLook.EchoCount(index, tone.Crowd, calm);
            Vector3 forward = HandForward(p), right = Vector3.Cross(Vector3.up, forward), chest = p.ChestPosition;
            Vector3 from = HandPlace(p, row), place = WorldObjects.CastPoint(index, p);
            Vector3 way = place - from;
            way = way.sqrMagnitude < 1f ? forward : way.normalized;
            switch (row.Echo)
            {
                case PowerEcho.Chain: EchoChain(p, row, from, size, count, tone); break;
                case PowerEcho.Flies: EchoFlies(index, row, from, way, right, size, tone); break;
                case PowerEcho.Stands:
                    if (index == CrystalPowerRules.ShardGaze)
                    {
                        // A mouth for the beam: one claw above and one below its root.
                        float jaw = 0.16f + size * 0.42f;
                        HandLight.Throw(row.EchoShape, false, from + Vector3.up * jaw, from + Vector3.up * (jaw + 0.06f) + way * 0.7f, Quaternion.LookRotation(way, Vector3.up), size, row.Seconds, tone);
                        HandLight.Throw(row.EchoShape, true, from - Vector3.up * jaw, from - Vector3.up * (jaw + 0.06f) + way * 0.7f, Quaternion.LookRotation(way, Vector3.down), size, row.Seconds, tone);
                    }
                    else
                    {
                        // The ward: two palms as tall as he is, a step in front of him, the fingers up.
                        Vector3 wall = chest + forward * 0.9f + Vector3.up * 0.15f;
                        Quaternion ahead = Quaternion.LookRotation(forward, Vector3.up);
                        HandLight.Throw(row.EchoShape, false, wall + right * (size * 0.1f), wall + right * (size * 0.3f) + forward * 0.5f, ahead, size, row.Seconds, tone);
                        HandLight.Throw(row.EchoShape, true, wall - right * (size * 0.1f), wall - right * (size * 0.3f) + forward * 0.5f, ahead, size, row.Seconds, tone);
                    }
                    break;
                case PowerEcho.StaysBehind:
                {
                    Vector3 gone = MathUtil.Flat(p.transform.position - _castFrom);
                    gone = gone.sqrMagnitude < 0.25f ? forward : gone.normalized;
                    Vector3 stood = _castFrom + Vector3.up * 1.2f;
                    HandLight.Throw(row.EchoShape, left, stood, stood + gone * 1.6f, Quaternion.LookRotation(Vector3.Cross(gone, Vector3.up), gone), size, row.Seconds, tone);
                    break;
                }
                case PowerEcho.Closes:
                    if (_wellHand != null) _wellHand.Break(Vector3.down);
                    _wellSize = size;
                    _wellAt = _gravityPoint + Vector3.up * (1.4f + size * 0.6f);
                    _wellTurn = Quaternion.LookRotation(Vector3.down, forward);
                    _wellHand = HandLight.Lead(HandShape.Claw, left, tone);
                    _wellHand.Set(_wellAt, _wellTurn, size, 0f);
                    _wellHand.Shape(HandShape.Grip, WellSeconds * 0.7f);
                    _wellAge = 0f;
                    // The pull is seen from the hand: a dark line from his palm to the well.
                    Visuals.Streak(tone.Family, from, _gravityPoint + Vector3.up * 1.2f, 0.07f, 0.3f);
                    break;
                case PowerEcho.Pressed:
                    if (row.Leave == PowerHandPlace.Vehicle)
                    {
                        // The seal: a fist stamps down onto the nose of the ride, in front of him, and keeps up with it while it drives.
                        Vehicle ride = p.CurrentVehicle;
                        Vector3 nose = chest + forward, drift = Vector3.zero;
                        float stamp = size;
                        if (ride != null)
                        {
                            bool open = ride.Def.IsBike;
                            nose = ride.transform.position + ride.transform.forward * (ride.Def.Length * (open ? 0.46f : 0.36f)) + Vector3.up * (ride.Def.Height * 0.6f);
                            drift = ride.Velocity * row.Seconds;
                            if (open) stamp *= 0.7f;
                        }
                        HandLight.Throw(row.EchoShape, left, nose + Vector3.up * 1.8f, nose + drift + Vector3.up * (stamp * 0.6f), Quaternion.LookRotation(Vector3.down, forward), stamp, row.Seconds, tone);
                    }
                    else
                    {
                        // The mend: two cupped hands lift the water from his hips to his chest, the palms up.
                        Quaternion up = Quaternion.LookRotation(Vector3.up, forward);
                        Vector3 hips = chest + forward * 0.35f - Vector3.up * 0.5f, heart = chest + forward * 0.22f;
                        HandLight.Throw(row.EchoShape, false, hips + right * 0.3f, heart + right * 0.12f, up, size, row.Seconds, tone);
                        HandLight.Throw(row.EchoShape, true, hips - right * 0.3f, heart - right * 0.12f, up, size, row.Seconds, tone);
                    }
                    break;
                case PowerEcho.Sweeps:
                {
                    // The veil: two splayed hands, crossed before his face, are drawn apart and down.
                    Vector3 face = chest + forward * 0.45f + Vector3.up * 0.5f, low = chest + forward * 0.45f - Vector3.up * 0.45f;
                    HandLight.Throw(row.EchoShape, false, face - right * 0.1f, low + right * 0.75f, Quaternion.LookRotation(forward, Vector3.up), size, row.Seconds, tone);
                    HandLight.Throw(row.EchoShape, true, face + right * 0.1f, low - right * 0.75f, Quaternion.LookRotation(forward, Vector3.up), size, row.Seconds, tone);
                    break;
                }
                case PowerEcho.Rises:
                    for (int i = 0; i < count; i++)
                    {
                        Vector3 lean = i == 0 ? Vector3.zero : right * (i == 1 ? 2.2f : -2.2f) + forward * 1.2f;
                        HandLight.Throw(row.EchoShape, left, from, from + Vector3.up * (tone.Crowd ? 9f : 6f) + lean, Quaternion.LookRotation(forward, Vector3.up), size, row.Seconds, tone);
                    }
                    Visuals.Streak(tone.Family, from, from + Vector3.up * (tone.Crowd ? 9f : 6f), 0.06f, 0.3f);
                    break;
                case PowerEcho.Falls:
                {
                    // He tears the sky down: a line from his fists up, and the great fist comes down with the crystal.
                    Vector3 onto = _handAimed ? _handAim : place;
                    float fall = _handAimed ? Mathf.Clamp(_handAimIn, 0.2f, 1.5f) : row.Seconds;
                    Visuals.Streak(tone.Family, from, from + Vector3.up * 7f + (onto - from) * 0.25f, 0.06f, 0.3f);
                    HandLight.Throw(row.EchoShape, left, onto + Vector3.up * 16f, onto + Vector3.up * (size * 0.6f), Quaternion.LookRotation(Vector3.down, forward), size, fall, tone);
                    break;
                }
                case PowerEcho.Pounds:
                {
                    // He slaps the ground: a great palm comes down on it from above, the fingers ahead.
                    Vector3 ground = from + forward * (size * 0.35f);
                    HandLight.Throw(row.EchoShape, left, ground + Vector3.up * (1.2f + size * 0.5f), ground, Quaternion.LookRotation(Vector3.down, forward), size, row.Seconds, tone);
                    // The crack runs from his palm to the first blade.
                    if (index == CrystalPowerRules.ShardfallGarden && _bladeAt.Count > 0) Visuals.Streak(tone.Family, from, _bladeAt[0] + Vector3.up * 0.05f, tone.Crowd ? 0.16f : 0.1f, 0.35f);
                    break;
                }
            }
        }

        /// <summary>A hand that flies from his hand along the power: the palm behind the orb, the finger with the dart, the blade ahead of the dash.</summary>
        private void EchoFlies(int index, PowerHandLookRow row, Vector3 from, Vector3 way, Vector3 right, float size, HandTone tone)
        {
            bool left = row.Side == PowerHandSide.Left;
            float reach = index == CrystalPowerRules.StaticLance ? 6f : index == CrystalPowerRules.VoltDash ? 5f : index == CrystalPowerRules.Sunbolt ? 3f : index == CrystalPowerRules.GlassSight ? 1.2f : 2.4f;
            Quaternion facing;
            // A flat hand flies fingers first with the palm to the side, a pointing or a fanned hand with the palm down, the others palm first.
            if (row.EchoShape == HandShape.Knife) facing = Quaternion.LookRotation(left ? right : -right, way);
            else if (row.EchoShape == HandShape.Point || row.EchoShape == HandShape.Spread) facing = Quaternion.LookRotation(Vector3.Cross(right, way).sqrMagnitude > 0.01f ? Vector3.Cross(right, way) : Vector3.down, way);
            else facing = Quaternion.LookRotation(way, Vector3.up);
            if (index == CrystalPowerRules.VoltDash && _dashDir.sqrMagnitude > 0.01f) way = _dashDir.normalized;
            HandLight.Throw(row.EchoShape, left, from, from + way * reach, facing, size, row.Seconds, tone);
        }

        /// <summary>Ember Chain: a burning fist from his fist to the first foe, and one more from foe to foe.</summary>
        private void EchoChain(PlayerController p, PowerHandLookRow row, Vector3 from, float size, int count, HandTone tone)
        {
            Vector3 forward = HandForward(p);
            List<CharacterBase> foes = FoesIn(p.transform.position, 28f);
            Vector3 at = from;
            // The nearest foe in front of the last fist each time: the same order the fire takes.
            for (int n = 0; n < count; n++)
            {
                CharacterBase next = null;
                float best = float.MaxValue;
                for (int i = 0; i < foes.Count; i++)
                {
                    Vector3 to = foes[i].ChestPosition - at;
                    float d = to.sqrMagnitude;
                    if (d < 0.36f || d >= best || (n == 0 && Vector3.Dot(MathUtil.Flat(to).normalized, forward) < 0.2f)) continue;
                    best = d;
                    next = foes[i];
                }
                if (next == null) break;
                Vector3 end = next.ChestPosition, way = (end - at).normalized;
                HandLight.Throw(row.EchoShape, n % 2 == 1, at, end, Quaternion.LookRotation(way, Vector3.up), size, row.Seconds + 0.04f * n, tone);
                foes.Remove(next);
                at = end;
            }
            if (at == from) HandLight.Throw(row.EchoShape, false, from, from + forward * 3f, Quaternion.LookRotation(forward, Vector3.up), size, row.Seconds, tone);
        }
    }
}

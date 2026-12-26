using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The pet is seen: the large attacks in the colour of its heart (PetFx draws them), the name of its tag move over its
    /// head, a short sign when it does something for him, the wider blows of a senior and a master, and the sparks of a baby.
    /// </summary>
    public sealed partial class BondSystem
    {
        internal const int SignGuard = 0, SignSetOff = 1, SignFinish = 2;
        private const float SignSeconds = 1.6f, NameSeconds = 1.35f;
        private static readonly string[] SignWords = { "TOOK THE BLOW", "SET IT OFF", "FINISHED" };

        private readonly List<CharacterBase> _wideList = new List<CharacterBase>(12);
        private int _signKind = -1;
        private float _signAt = -99f, _tagNameAt = -99f, _sparkAt, _sparkAskedAt;
        private string _tagNameOf = "", _tagNameBy = "";
        private WarFamily _tagNameHeart;

        /// <summary>How wide the moves of this pet reach: its stage and the level of its heart.</summary>
        internal static float ReachOf(CompanionRecord r)
        {
            return PetStageRules.Reach(StageOf(r)) * Mathf.Lerp(1f, PetBattleRules.HeartReach(HeartLevelOf(HeartOf(r))), 0.35f);
        }

        // ------------------------------------------------------------------ its attacks

        private void ShowOwn(CompanionRecord r, Vector3 feet, Vector3 at)
        {
            Vector3 dir = MathUtil.Flat(at - _body.transform.position);
            WarFamily f = HeartOf(r);
            PetFx.Own(PetBattleRules.Index(r.Archetype), f, StageOf(r), feet, at, dir.sqrMagnitude > 0.01f ? dir.normalized : _body.transform.forward, ReachOf(r));
            PetSounds.Play(PetSounds.Clip.Slam, at, 0.55f, 1.15f - 0.13f * StageOf(r));
            if (StageOf(r) >= PetStageRules.Senior && Game.Cam != null) Game.Cam.Shake(0.05f * StageOf(r));
        }

        /// <summary>A far attack: the body flies with PetFx, the damage with the lance that belongs to it.</summary>
        private void FarShot(CompanionRecord r, Vector3 from, CharacterBase who, float damage, bool takes, float wait = 0f)
        {
            if (who == null) return;
            int pet = PetBattleRules.Index(r.Archetype), before = _shots.Count;
            float speed = pet == 2 ? 55f : pet == 1 || pet == 3 ? 19f : 27f;
            Lance(from, who, HeartOf(r), 0.9f, speed, wait, damage, 1.5f, takes, BattleSource.Pet);
            if (_shots.Count == before) return;
            PetShot s = _shots[_shots.Count - 1];
            s.Pet = pet;
            s.Stage = StageOf(r);
            s.Reach = ReachOf(r);
        }

        /// <summary>The wide part of a big pet's blow: whoever stands near the one it strikes gets a share.</summary>
        private void Wide(CompanionRecord r, CharacterBase main, Vector3 at, float radius, float damage)
        {
            PlayerController pl = Game.Player;
            if (radius <= 0f || pl == null || r == null) return;
            _wideList.Clear();
            _wideList.AddRange(LootCombat.FoesAround(at, radius, pl.gameObject));
            for (int i = 0; i < _wideList.Count && i < 8; i++)
            {
                CharacterBase c = _wideList[i];
                if (c == null || c == main || c.IsDead || !IsHostileTarget(c) || c.NeverHarmed) continue;
                PetBlow(r, c, damage, 1f, at, 10f, false, BattleSource.Pet);
            }
            _wideList.Clear();
        }

        // ------------------------------------------------------------------ the sparks of a baby

        /// <summary>By itself a baby throws a small spark now and then.</summary>
        private void TickBaby(CompanionRecord r, PlayerController pl)
        {
            if (r == null || StageOf(r) != PetStageRules.Baby || _body == null || _body.Hidden || pl == null || pl.IsDead || pl.InVehicle || !CombatDirector.InCombat || Time.time < _sparkAt) return;
            if (FarBaby(pl)) return;
            CharacterBase foe = EngagedTargetH8S(pl);
            if (foe == null || foe.IsDead || !IsHostileTarget(foe)) foe = NearestFoe(pl, 12f);
            _sparkAt = Time.time + (foe == null ? 0.6f : PetStageRules.SparkPause * Random.Range(0.85f, 1.15f));
            if (foe != null) ThrowSpark(r, foe, false);
        }

        /// <summary>True when it was told to wait and he fights somewhere else.</summary>
        private bool FarBaby(PlayerController pl) { return (_body.transform.position - pl.transform.position).sqrMagnitude > 20f * 20f; }

        /// <summary>The pet button with a baby in a fight: one big spark that leaves its mark. True when the button was for that.</summary>
        private bool BabyButton()
        {
            CompanionRecord r = Active;
            PlayerController pl = Game.Player;
            if (r == null || pl == null || StageOf(r) != PetStageRules.Baby || _body == null || _body.Hidden || pl.InVehicle) return false;
            if (r.State == (int)CompanionState.Fused || r.State == (int)CompanionState.Resting || FarBaby(pl)) return false;
            CharacterBase foe = TogetherTarget(pl);
            if (foe == null || !IsHostileTarget(foe)) foe = CombatDirector.InCombat ? NearestFoe(pl, 14f) : null;
            if (foe == null) return false;
            if (Time.time < _sparkAskedAt)
            {
                PlayRefuse(true);
                return true;
            }
            _sparkAskedAt = Time.time + PetStageRules.SparkAsked;
            _sparkAt = Mathf.Max(_sparkAt, Time.time + 2f);
            NoteCommandH8S(false);
            ThrowSpark(r, foe, true);
            MoveBook.Used("pet.spark");
            return true;
        }

        private void ThrowSpark(CompanionRecord r, CharacterBase foe, bool big)
        {
            Vector3 from = _body.MouthPosition;
            WarFamily f = HeartOf(r);
            _body.SetLook(foe.ChestPosition);
            _body.PlayAction(CreatureAction.Spit, 0.4f, 0.2f, 0.4f, null);
            _body.Glow(big ? 2f : 1f);
            PetFx.Spark(f, from, foe.ChestPosition, big);
            PetSounds.Play(PetSounds.Clip.Leap, from, big ? 0.6f : 0.35f, big ? 1.35f : 1.6f);
            // The asked one fills the whole mark, its own only warms the enemy up.
            PetBlow(r, foe, OwnWorth(r) * (big ? 1f : 0.35f), big ? 9f : 0.4f, from, big ? 10f : 2f, false, BattleSource.Pet);
            PetXpAdd(r, PetBattleRules.XpOwnHit);
        }

        // ------------------------------------------------------------------ signs

        /// <summary>It did something for him: a picture over its head, words beside its card, its face lights up.</summary>
        private void ShowSign(int kind, CompanionRecord r)
        {
            float now = Time.unscaledTime;
            if (r == null || (kind == _signKind && now - _signAt < 1f) || (kind == SignFinish && _signKind == SignGuard && now - _signAt < 0.8f)) return;
            _signKind = kind;
            _signAt = now;
            if (_body == null || _body.Hidden) return;
            float tall = PetStageRules.BodyHeight(r.Archetype, StageOf(r));
            PetFx.Sign(kind, HeartOf(r), _body.HeadPosition + Vector3.up * (0.3f + 0.2f * tall), 0.75f + 0.3f * StageOf(r));
        }

        /// <summary>0 to 1: how strongly the face on the card lights up after a sign.</summary>
        private float FaceFlash { get { return Mathf.Clamp01(1f - (Time.unscaledTime - _signAt) / 0.45f); } }

        /// <summary>The tag move begins: its name stands over the pet for a moment.</summary>
        private void ShowTagName(CompanionRecord r)
        {
            _tagNameOf = PetBattleRules.TagName(r.Archetype);
            _tagNameBy = NameOf(r).ToUpperInvariant();
            _tagNameHeart = HeartOf(r);
            _tagNameAt = Time.unscaledTime;
        }

        /// <summary>A line of its own over the pet (Unleash, the rite).</summary>
        private void ShowName(string line, string by, WarFamily f)
        {
            _tagNameOf = string.IsNullOrEmpty(line) ? "" : line.ToUpperInvariant();
            _tagNameBy = by;
            _tagNameHeart = f;
            _tagNameAt = Time.unscaledTime;
        }

        private void DrawSeen(float W, float H)
        {
            DrawTagName(W, H);
            DrawSignChip(W, H);
        }

        private void DrawTagName(float W, float H)
        {
            float t = Time.unscaledTime - _tagNameAt;
            if (t < 0f || t > NameSeconds || _tagNameOf.Length == 0) return;
            Camera cam = Game.Cam != null ? Game.Cam.Cam : null;
            Vector2 at = new Vector2(W * 0.5f, H * 0.30f);
            if (cam != null && _body != null && !_body.Hidden)
            {
                Vector3 sp = cam.WorldToScreenPoint(_body.HeadPosition + Vector3.up * (0.5f + 0.25f * PetStageRules.Height(_body.BuiltStage)));
                float k = UIKit.Scale;
                if (sp.z > 0.2f) at = new Vector2(sp.x / k, (Screen.height - sp.y) / k);
            }
            at.x = Mathf.Clamp(at.x, 380f, W - 380f);
            at.y = Mathf.Clamp(at.y, 190f, H * 0.5f);
            float come = Mathf.Clamp01(t / 0.13f), go = Mathf.Clamp01((NameSeconds - t) / 0.25f), a = come * go;
            int size = Mathf.RoundToInt(Mathf.Lerp(84f, 62f, come));
            Color ink = PetHeartRules.Ink(_tagNameHeart);
            UIKit.Text(new Rect(at.x - 300f, at.y - 80f, 600f, 26f), _tagNameBy, 20, new Color(1f, 1f, 1f, 0.85f * a), TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Text(new Rect(at.x - 450f, at.y - 60f, 900f, 84f), _tagNameOf, size, new Color(ink.r, ink.g, ink.b, a), TextAnchor.MiddleCenter, FontStyle.Bold);
            float half = 210f * come;
            UIKit.Rect(new Rect(at.x - half, at.y + 25f, half * 2f, 4f), new Color(UIKit.Gold.r, UIKit.Gold.g, UIKit.Gold.b, 0.9f * a));
        }

        private void DrawSignChip(float W, float H)
        {
            float t = Time.unscaledTime - _signAt;
            if (_signKind < 0 || t < 0f || t > SignSeconds) return;
            CompanionRecord r = Active;
            if (r == null) return;
            Rect block = CalmHud.Down(HudLayout04E.PetBlock(W, H));
            float a = Mathf.Clamp01(t / 0.1f) * Mathf.Clamp01((SignSeconds - t) / 0.3f), slide = (1f - Mathf.Clamp01(t / 0.14f)) * 26f;
            Rect chip = new Rect(block.xMax + 8f - slide, block.y + 24f, 236f, 52f);
            Color ink = PetHeartRules.Ink(HeartOf(r));
            CrystalUi.Plate(chip, new Color(0f, 0f, 0f, 0.66f * a), new Color(ink.r, ink.g, ink.b, 0.85f * a));
            SignPicture(_signKind, new Vector2(chip.x + 28f, chip.center.y), 36f, new Color(ink.r, ink.g, ink.b, a));
            UIKit.Text(new Rect(chip.x + 56f, chip.y + 1f, chip.width - 62f, chip.height), SignWords[Mathf.Clamp(_signKind, 0, SignWords.Length - 1)], 19, new Color(1f, 1f, 1f, a), TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        /// <summary>The small pictures of the signs: a plate, a burst, a split shard.</summary>
        private static void SignPicture(int kind, Vector2 c, float s, Color ink)
        {
            Color pale = new Color(Mathf.Lerp(ink.r, 1f, 0.6f), Mathf.Lerp(ink.g, 1f, 0.6f), Mathf.Lerp(ink.b, 1f, 0.6f), ink.a);
            if (kind == SignGuard)
            {
                Facet(c + new Vector2(0f, s * 0.10f), s * 0.62f, ink);
                UIKit.Rect(new Rect(c.x - s * 0.44f, c.y - s * 0.42f, s * 0.88f, s * 0.44f), ink);
                UIKit.Rect(new Rect(c.x - s * 0.05f, c.y - s * 0.34f, s * 0.10f, s * 0.72f), pale);
            }
            else if (kind == SignSetOff)
            {
                Matrix4x4 was = GUI.matrix;
                for (int i = 0; i < 4; i++)
                {
                    GUI.matrix = was;
                    UIKit.RotateAround(c, 45f * i);
                    UIKit.Tex(new Rect(c.x - s * 0.5f, c.y - s * 0.055f, s, s * 0.11f), UIKit.White, i % 2 == 0 ? pale : ink);
                }
                GUI.matrix = was;
                Facet(c, s * 0.34f, pale);
            }
            else
            {
                Facet(c + new Vector2(-s * 0.17f, -s * 0.08f), s * 0.40f, ink);
                Facet(c + new Vector2(s * 0.19f, s * 0.10f), s * 0.40f, pale);
                Matrix4x4 was = GUI.matrix;
                UIKit.RotateAround(c, 62f);
                UIKit.Tex(new Rect(c.x - s * 0.62f, c.y - s * 0.035f, s * 1.24f, s * 0.07f), UIKit.White, new Color(0f, 0f, 0f, ink.a));
                GUI.matrix = was;
            }
        }

        private void ClearSeen()
        {
            _signKind = -1;
            _signAt = _tagNameAt = -99f;
            _sparkAt = _sparkAskedAt = 0f;
            _wideList.Clear();
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The den: every companion that rests is at the starter habitat (the sanctuary near the start), each on its own free
    /// spot. It gets up and looks at the player when he comes close. The use button brings one along at once, the one that
    /// was out takes its place. Display bodies only: nobody can hit them, they are built when he comes near and removed
    /// when he leaves. Bondkeeper's Refuge keeps its own two places.
    /// </summary>
    public sealed partial class BondSystem
    {
        private sealed class DenPet
        {
            public int Uid, Evolution;
            public string Spec;
            public Vector3 At;
            public float Yaw;
            public CompanionController Body;
            public CompanionBodyFactory.Job Job;
            public Interactable Prompt;
        }

        private readonly List<DenPet> _den = new List<DenPet>();
        private float _denScan;

        /// <summary>How many companions lie at the den now.</summary>
        public int DenCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _den.Count; i++) if (_den[i].Body != null) n++;
                return n;
            }
        }

        private void TickDen()
        {
            for (int i = _den.Count - 1; i >= 0; i--)
            {
                DenPet d = _den[i];
                CompanionRecord r = Find(d.Uid);
                // Never two bodies of one companion: the moment it is called along, its place is empty.
                if (r == null || r.State != (int)CompanionState.Resting || HasHome(d.Uid)) DropDen(i);
                else if (d.Body == null) RaiseDen(d, r);
            }
            if (_den.Count > 0) CompanionBudget.Homes = CountHomeBodies() + DenCount;
            _denScan -= Time.unscaledDeltaTime;
            if (_denScan > 0f) return;
            _denScan = 1f;
            // An open menu changes nothing here: they still lie there when it closes.
            if (Game.State == GameState.Paused) return;
            Vector3 site = Vector3.zero;
            PlayerController pl = Game.Player;
            StarterHabitat home = StarterHabitat.Instance;
            bool near = pl != null && Game.IsPlaying && !QaTools.Busy && _data.Companions.Count > 0 && home != null && home.VisitPoint(out site)
                && MathUtil.FlatDistance(pl.transform.position, site) < (_den.Count > 0 ? 80f : 65f) && WorldBounds.SameLayer(pl.transform.position, site)
                && (Game.Inner == null || !Game.Inner.IsInner);
            if (!near)
            {
                ClearDen();
                return;
            }
            for (int i = 0; i < _data.Companions.Count; i++)
            {
                CompanionRecord r = _data.Companions[i];
                if (r == null || !BondIds.Has(r.Archetype) || r.State != (int)CompanionState.Resting || HasHome(r.Uid) || InDen(r.Uid)) continue;
                DenPet d = new DenPet { Uid = r.Uid, Evolution = BondRules.EvolutionStage(r.Rank, r.Evolution), Spec = r.Specialization ?? "" };
                if (!DenSpot(site, out d.At))
                {
                    // No room: look again a little later, not every second.
                    _denScan = 6f;
                    return;
                }
                Vector3 look = MathUtil.Flat(site - d.At);
                d.Yaw = look.sqrMagnitude > 0.01f ? Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg : 0f;
                d.Job = CompanionBodyFactory.Request(r.Archetype, r.Seed, d.Evolution, d.Spec, CompanionLooks.DetailFor(r.Archetype, GraphicsPreset.Low));
                _den.Add(d);
                return;
            }
        }

        private void RaiseDen(DenPet d, CompanionRecord r)
        {
            if (d.Job == null || !d.Job.Finished) return;
            CompanionBodyFactory.Job job = d.Job;
            d.Job = null;
            if (job.Failed || job.Body == null) return;
            try
            {
                CompanionProfile prof = ProfileOf(r);
                if (r.Archetype == BondIds.VioletWyvern)
                {
                    // It has legs: at the den it sits on the ground with folded wings instead of hovering.
                    prof = PetHeartProfile.For(prof, HeartOf(r));
                    prof.Locomotion = CompanionLocomotion.Walker;
                    prof.HoverHeight = 0f;
                }
                CompanionController c = CompanionController.Create(job.Body, prof, d.At, d.Yaw, transform);
                c.Uid = -r.Uid;
                c.RestAtDen();
                TamingLook.Paint(c, HeartOf(r));
                c.DisplayName = NameOf(r);
                c.WaitPoint = d.At;
                c.Mode = CompanionMode.Wait;
                d.Body = c;
                int uid = r.Uid;
                d.Prompt = Interactable.Create("Den of " + prof.Title, d.At, 2.6f, "", () => BringFromDen(uid), transform);
                d.Prompt.HeightTolerance = 3f;
                d.Prompt.Condition = () => !CombatDirector.InCombat && !_wildHeld;
                d.Prompt.Blocked = ClosedBecause.Trouble;
                d.Prompt.DynamicPrompt = () => "Press " + UseKey() + " to bring " + NameOf(Find(uid)) + " along";
            }
            catch (System.Exception e) { Log.Exception("Den body", e); }
        }

        private void BringFromDen(int uid)
        {
            string said;
            bool done = SetActive(uid, out said);
            if (done)
                for (int i = _den.Count - 1; i >= 0; i--)
                    if (_den[i].Uid == uid)
                    {
                        if (Game.Fx != null) Game.Fx.CrystalBurst(_den[i].At + Vector3.up * 0.5f, ProfileOf(Find(uid)).Accent, ReducedEffectsH8S ? 5 : 14, 0.4f);
                        DropDen(i);
                    }
            _denScan = 0.3f;
            if (Game.Hud != null && !string.IsNullOrEmpty(said)) Game.Hud.Notify(said, 3f);
        }

        /// <summary>A free, flat place around the middle of the habitat, away from its other animals and prompts.</summary>
        private bool DenSpot(Vector3 site, out Vector3 at)
        {
            for (int i = 0; i < 28; i++)
            {
                Vector2 off = TamingShapes.DenOffset(i);
                at = site + new Vector3(off.x, 0f, off.y);
                float ground;
                if (!CreatureDirector.GroundAt(at, 2.5f, out ground) || Mathf.Abs(ground - site.y) > 1.2f) continue;
                at.y = ground;
                if (Physics.CheckCapsule(at + Vector3.up * 0.75f, at + Vector3.up * 1.7f, 0.55f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                if (Physics.Linecast(site + Vector3.up * 1.2f, at + Vector3.up * 1.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                bool taken = false;
                for (int k = 0; k < _den.Count && !taken; k++) taken = MathUtil.FlatSqrDistance(_den[k].At, at) < 2.4f * 2.4f;
                for (int k = 0; k < Interactable.All.Count && !taken; k++)
                {
                    Interactable o = Interactable.All[k];
                    if (o != null) taken = Mathf.Abs(o.transform.position.y - at.y) < 3f && MathUtil.FlatSqrDistance(o.transform.position, at) < 2.6f * 2.6f;
                }
                if (!taken) return true;
            }
            at = site;
            return false;
        }

        private bool InDen(int uid)
        {
            for (int i = 0; i < _den.Count; i++) if (_den[i].Uid == uid) return true;
            return false;
        }

        private void DropDen(int index)
        {
            DenPet d = _den[index];
            if (d.Job != null) d.Job.Cancelled = true;
            if (d.Body != null) Destroy(d.Body.gameObject);
            if (d.Prompt != null) Destroy(d.Prompt.gameObject);
            _den.RemoveAt(index);
        }

        private void ClearDen()
        {
            if (_den.Count == 0) return;
            for (int i = _den.Count - 1; i >= 0; i--) DropDen(i);
            CompanionBudget.Homes = CountHomeBodies();
        }
    }
}

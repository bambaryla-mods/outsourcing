using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Outsourcing
{
    /// <summary>A skill the employer values, with its weight in the contract's score.</summary>
    public class WeightedSkill
    {
        public SkillDef skill;
        public float weight = 1f;
    }

    /// <summary>A skill level the applicant must have to be considered at all.</summary>
    public class HardSkillReq
    {
        public SkillDef skill;
        public int minLevel = 1;
    }

    /// <summary>One way a worker on this contract can travel home: days in transit and silver per pawn (0 = the free baseline).</summary>
    public class ReturnOption
    {
        public ReturnKind kind = ReturnKind.Foot;
        public int days = 3;
        public int silverPerPawn;
    }

    /// <summary>
    /// A contract type, defined in XML (Defs/ContractDefs). Everything an offer needs: who employs,
    /// how many workers, which skills matter, how dangerous it is, what and how often it pays,
    /// and how workers can travel home. Mods can add contract types with XML alone.
    /// </summary>
    public class ContractDef : Def
    {
        public bool distant;
        public int minSlots = 1;
        public int maxSlots = 1;
        public DangerTier danger = DangerTier.Safe;
        public ThingDef payThing;
        public int payPerPawnPerDelivery = 50;
        public int deliveryIntervalDays = 3;
        public List<WeightedSkill> weights;
        public List<HardSkillReq> hardReqs;
        public List<ReturnOption> returns;

        /// <summary>DefOfs are not initialized while defs are constructed, so the Silver default resolves here instead.</summary>
        public override void ResolveReferences()
        {
            payThing ??= ThingDefOf.Silver;
        }

        public static IEnumerable<ContractDef> LocalDefs => DefDatabase<ContractDef>.AllDefs.Where(d => !d.distant);
        public static IEnumerable<ContractDef> DistantDefs => DefDatabase<ContractDef>.AllDefs.Where(d => d.distant);

        /// <summary>Whether the pawn meets every hard requirement of this contract.</summary>
        public bool HardReqsMet(Pawn p)
        {
            if (hardReqs == null) return true;
            foreach (HardSkillReq req in hardReqs)
            {
                if (SkillLevel(p, req.skill) < req.minLevel) return false;
            }
            return true;
        }

        /// <summary>
        /// Fit of this pawn for the contract, 0..1: each weighted skill contributes level (capped at 12)
        /// over 12, weighted and normalized. Contracts with no weights take anyone (fit 1).
        /// </summary>
        public float Fit(Pawn p)
        {
            if (weights == null || weights.Count == 0) return 1f;
            float total = weights.Sum(w => w.weight);
            if (total <= 0f) return 1f;
            float score = weights.Sum(w => w.weight * (System.Math.Min(SkillLevel(p, w.skill), 12) / 12f));
            return score / total;
        }

        /// <summary>Whether the pawn is acceptable for this contract at all.</summary>
        public bool Accepts(Pawn p) => HardReqsMet(p) && Fit(p) >= Tuning.FitRejectBelow;

        /// <summary>Pay multiplier for this pawn on this contract (see Tuning.PayMultMin/Max).</summary>
        public float PayMult(Pawn p) => Tuning.PayMultMin + Fit(p);

        private static int SkillLevel(Pawn p, SkillDef skill)
        {
            if (p?.skills == null || skill == null) return 0;
            SkillRecord r = p.skills.GetSkill(skill);
            return r?.levelInt ?? 0;
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Outsourcing
{
    /// <summary>The daily danger rolls of the contract world: injuries, deaths, conversions, and employers going under.</summary>
    public static class DangerEvents
    {
        private static readonly DamageDef[] Hurts = { DamageDefOf.Blunt, DamageDefOf.Cut, DamageDefOf.Scratch };

        /// <summary>One roll per deployment per day, against the contract's danger tier. Rarest outcomes roll first.</summary>
        public static void TickDanger(Deployment d, int now)
        {
            ContractDef def = d.Def;
            if (def == null || d.pawn == null || d.pawn.Dead || d.returning) return;

            int day = now / Tuning.TicksPerDay;
            if (d.lastDangerDay >= day) return;
            d.lastDangerDay = day;

            int tier = (int)def.danger;
            if (Rand.Chance(Tuning.ConversionPerDay[tier])) { Convert(d); return; }
            if (Rand.Chance(Tuning.DeathPerDay[tier])) { Death(d); return; }
            if (Rand.Chance(Tuning.SeriousInjuryPerDay[tier])) { SeriousInjury(d); return; }
            if (Rand.Chance(Tuning.MinorInjuryPerDay[tier]))
            {
                Hurt(d.pawn, Rand.Range(3, 8));
                if (d.pawn.Dead) Death(d); // a "minor" roll finished off an already-broken worker
            }
        }

        /// <summary>Minor wear and tear: silent scars that ride home. No letter, no contract change.</summary>
        private static void Hurt(Pawn p, int amount)
        {
            DamageDef dmg = Hurts.RandomElement();
            p.TakeDamage(new DamageInfo(dmg, amount));
        }

        /// <summary>Badly hurt: real wounds, the contract ends, the pawn is shipped home on the free baseline return.</summary>
        private static void SeriousInjury(Deployment d)
        {
            for (int i = 0; i < Rand.RangeInclusive(2, 4); i++) Hurt(d.pawn, Rand.Range(10, 20));
            if (d.pawn.Dead) { Death(d); return; }

            ReturnOption baseline = Recall.Baseline(d.Def);
            Recall.ScheduleReturn(d, baseline.kind, baseline.days);

            Find.LetterStack.ReceiveLetter("OS_SeriousInjuryLabel".Translate(d.pawn.Named("PAWN")),
                "OS_SeriousInjuryText".Translate(d.pawn.Named("PAWN"), d.Def.label.Named("JOB")),
                LetterDefOf.NegativeEvent, new LookTargets(d.pawn), d.Offer?.employer);
        }

        /// <summary>Killed on the job. Local employers take a goodwill hit.</summary>
        private static void Death(Deployment d)
        {
            Pawn p = d.pawn;
            ContractOffer offer = d.Offer;
            Mothball.RemoveForever(p);
            Find.LetterStack.ReceiveLetter("OS_DeathLabel".Translate(p.Named("PAWN")),
                "OS_DeathText".Translate(p.Named("PAWN"), d.Def.label.Named("JOB")),
                LetterDefOf.NegativeEvent, new LookTargets(p), offer?.employer);
            if (offer?.employer != null)
                OutsourcingUtility.AffectGoodwill(offer.employer, -Tuning.DeathGoodwillHit, OS_DefOf.OS_ColonistDiedOnJob, p);
            GameComponent_Outsourcing.Instance.RemoveDeployment(d);
        }

        /// <summary>The pawn made a new life out there. Rare, final, and it may leave a parting gift with the next delivery.</summary>
        private static void Convert(Deployment d)
        {
            Pawn p = d.pawn;
            ContractOffer offer = d.Offer;
            bool local = offer?.employer != null;

            string gift = "";
            if (offer != null)
            {
                offer.giftPending += d.PayPerDelivery;
                gift = "\n\n" + "OS_ConversionGift".Translate(d.PayPerDelivery.Named("AMOUNT"), d.Def.payThing.LabelCap.Named("THING"));
            }

            if (local)
            {
                p.SetFaction(offer.employer); // joins the employer as one of its world pawns
                if (!p.IsWorldPawn()) Find.WorldPawns.PassToWorld(p);
            }
            else
            {
                Mothball.RemoveForever(p);
            }

            Find.LetterStack.ReceiveLetter("OS_ConversionLabel".Translate(p.Named("PAWN")),
                "OS_ConversionText".Translate(p.Named("PAWN"), d.Def.label.Named("JOB")) + gift,
                LetterDefOf.NegativeEvent, new LookTargets(p), offer?.employer);
            GameComponent_Outsourcing.Instance.RemoveDeployment(d);
        }

        /// <summary>Debug: forces a specific outcome on a deployment, bypassing the once-per-day gate.</summary>
        public static void DebugForce(string which, Deployment d)
        {
            switch (which)
            {
                case "minor": Hurt(d.pawn, Rand.Range(3, 8)); break;
                case "serious": SeriousInjury(d); break;
                case "death": Death(d); break;
                case "conversion": Convert(d); break;
            }
        }

        /// <summary>The employer turned hostile or was defeated: its contracts end, workers come home free on the baseline return.</summary>
        public static void EmployerGone(List<Deployment> group)
        {
            ContractOffer offer = group[0].Offer;
            if (offer == null) return;
            bool defeated = offer.employer.defeated;

            List<Pawn> pawns = new List<Pawn>();
            foreach (Deployment d in group.Where(x => !x.returning).ToList())
            {
                ReturnOption baseline = Recall.Baseline(d.Def);
                Recall.ScheduleReturn(d, baseline.kind, baseline.days);
                pawns.Add(d.pawn);
            }
            string pawnList = pawns.Select(px => "  - " + px.LabelShortCap).ToList().ToLineList();
            string key = defeated ? "OS_EmployerDefeatedLabel" : "OS_EmployerHostileLabel";
            string textKey = defeated ? "OS_EmployerDefeatedText" : "OS_EmployerHostileText";

            Find.LetterStack.ReceiveLetter(
                key.Translate(),
                textKey.Translate(offer.employer.Name.Named("EMPLOYER"), pawnList.Named("PAWNS")),
                LetterDefOf.NeutralEvent, new LookTargets(pawns), offer.employer);
        }
    }
}

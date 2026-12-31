using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Outsourcing
{
    /// <summary>Return trips: scheduling, fees, and the arrival pass.</summary>
    public static class Recall
    {
        /// <summary>Schedules a return trip for a deployment. Events use the contract's free baseline; paid upgrades are charged by the dialog before calling this.</summary>
        public static void ScheduleReturn(Deployment d, ReturnKind kind, int days)
        {
            if (d.returning) return;
            d.returning = true;
            d.pendingReturn = kind;
            d.returnArriveTick = Find.TickManager.TicksGame + days * Tuning.TicksPerDay;
        }

        /// <summary>The contract's free baseline return option (a paid option with cost 0, or the first listed).</summary>
        public static ReturnOption Baseline(ContractDef d)
        {
            if (d?.returns == null || d.returns.Count == 0) return new ReturnOption { kind = ReturnKind.Foot, days = 3, silverPerPawn = 0 };
            return d.returns.FirstOrDefault(r => r.silverPerPawn <= 0) ?? d.returns[0];
        }

        /// <summary>The silver fee for breaking a contract outright (waiving the notice period).</summary>
        public static int FeeFor(Deployment d) => Tuning.BreakFeeDaysOfPay * d.PayPerDelivery;

        /// <summary>Breaks the contract: pays the fee (or leaves the pawn on notice), charges the chosen return method, and schedules the return.</summary>
        public static void Break(Deployment d, bool payFee, ReturnOption option, Map map)
        {
            ContractOffer offer = d.Offer;
            if (offer == null) return;
            int now = Find.TickManager.TicksGame;

            // The chosen return method is paid first; if it cannot be charged nothing happens.
            if (option != null && option.silverPerPawn > 0 && !OutsourcingUtility.ChargeSilver(map, option.silverPerPawn)) return;

            if (payFee)
            {
                if (!OutsourcingUtility.ChargeSilver(map, FeeFor(d))) return;
                ScheduleReturn(d, option.kind, option.days);
            }
            else
            {
                d.noticeUntilTick = now + Tuning.NoticeTicks;
                d.noticeReturn = option.kind;
            }

            if (offer.employer != null)
                OutsourcingUtility.AffectGoodwill(offer.employer, -Tuning.BreakGoodwillHit, OS_DefOf.OS_ContractBroken, d.pawn);
        }

        /// <summary>Daily-ish pass: notices that run out start the return; returns that are due arrive. Called from the component tick.</summary>
        public static void TickReturns(int now)
        {
            GameComponent_Outsourcing comp = GameComponent_Outsourcing.Instance;

            // Notice served: the chosen trip starts.
            foreach (Deployment d in comp.Deployments.Where(x => !x.returning && x.noticeUntilTick > 0 && x.noticeUntilTick <= now).ToList())
            {
                ContractDef def = d.Def;
                ReturnOption option = def?.returns?.FirstOrDefault(r => r.kind == d.noticeReturn) ?? Baseline(def);
                ScheduleReturn(d, option.kind, option.days);
                Find.LetterStack.ReceiveLetter("OS_ReturnStartedLabel".Translate(d.pawn.Named("PAWN")),
                    "OS_ReturnStartedText".Translate(d.pawn.Named("PAWN"), KindLabel(option.kind).Named("METHOD")),
                    LetterDefOf.NeutralEvent, new LookTargets(d.pawn), d.Offer?.employer);
            }

            // Arrivals: the pawn comes home with everything, scars included.
            foreach (Deployment d in comp.Deployments.Where(x => x.returning && x.returnArriveTick <= now).ToList())
            {
                Map map = (d.map != null && Find.Maps.Contains(d.map)) ? d.map : Find.AnyPlayerHomeMap;
                if (map == null) continue; // whole colony caravanning: hold and retry (Review Focus 5)

                Mothball.Receive(d, map);
                Find.LetterStack.ReceiveLetter("OS_ReturnedLabel".Translate(d.pawn.Named("PAWN")),
                    "OS_ReturnedText".Translate(d.pawn.Named("PAWN"), KindLabel(d.pendingReturn).Named("METHOD")),
                    LetterDefOf.PositiveEvent, new LookTargets(d.pawn), d.Offer?.employer);
                comp.RemoveDeployment(d);
            }
        }

        public static string KindLabel(ReturnKind kind) =>
            kind switch
            {
                ReturnKind.Foot => "OS_ReturnKindFoot".Translate(),
                ReturnKind.Shuttle => "OS_ReturnKindShuttle".Translate(),
                _ => "OS_ReturnKindSkip".Translate(),
            };
    }
}


using Verse;

namespace Outsourcing
{
    /// <summary>Return trips: scheduling lives here; the recall dialog (paid options) is built on top of it.</summary>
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
    }
}

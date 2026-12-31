using System.Linq;
using LudeonTK;
using Verse;

namespace Outsourcing
{
    public static class DebugActions
    {
        private static GameComponent_Outsourcing C => GameComponent_Outsourcing.Instance;

        [DebugAction("Outsourcing", "Reroll offers", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void RerollOffers() => C.DebugRerollOffers();

        [DebugAction("Outsourcing", "Force deliveries due now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void ForceDeliveries()
        {
            int now = Find.TickManager.TicksGame;
            foreach (var d in C.Deployments.Where(x => !x.returning)) d.nextDeliveryTick = now;
        }

        [DebugAction("Outsourcing", "Force minor injury (random worker)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void ForceMinor() => ForceEvent("minor");

        [DebugAction("Outsourcing", "Force serious injury (random worker)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void ForceSerious() => ForceEvent("serious");

        [DebugAction("Outsourcing", "Force death (random worker)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void ForceDeath() => ForceEvent("death");

        [DebugAction("Outsourcing", "Force conversion (random worker)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void ForceConversion() => ForceEvent("conversion");

        private static void ForceEvent(string which)
        {
            var working = C.Deployments.Where(x => !x.returning && x.pawn != null && x.Def != null).ToList();
            if (working.Count == 0)
            {
                Log.Message("[Outsourcing] No workers abroad to force an event on.");
                return;
            }
            DangerEvents.DebugForce(which, working.RandomElement());
        }

        [DebugAction("Outsourcing", "Skip notices to now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SkipNotices()
        {
            int now = Find.TickManager.TicksGame;
            foreach (var d in C.Deployments.Where(x => x.OnNotice)) d.noticeUntilTick = now;
        }

        [DebugAction("Outsourcing", "Finish returns now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void FinishReturns()
        {
            int now = Find.TickManager.TicksGame;
            foreach (var d in C.Deployments.Where(x => x.returning)) d.returnArriveTick = now;
        }

        [DebugAction("Outsourcing", "Log state", allowedGameStates = AllowedGameStates.Playing)]
        private static void LogState()
        {
            Log.Message($"[Outsourcing] {C.Offers.Count} offers, {C.Deployments.Count} deployments.");
            foreach (ContractOffer o in C.Offers)
                Log.Message($"  offer #{o.id}: {o.def?.defName} ({(o.employer != null ? o.employer.Name : "distant")}), slots {o.SlotsUsedLogged()}/{o.slots}, fillable {o.Fillable}");
            foreach (Deployment d in C.Deployments)
                Log.Message($"  deployment: {d.pawn?.LabelShortCap ?? "null"} on {d.Def?.defName ?? "null"}, returning {d.returning}, notice {(d.OnNotice ? "on" : "off")}, paid {d.payDelivered}");
        }
    }

    public static class ContractOfferDebugExt
    {
        public static int SlotsUsedLogged(this ContractOffer o) => GameComponent_Outsourcing.Instance?.SlotsUsed(o) ?? 0;
    }
}

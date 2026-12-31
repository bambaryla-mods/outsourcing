using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Outsourcing
{
    /// <summary>
    /// Owns all Outsourcing state: open offers and deployments. Auto-registered by RimWorld 1.7
    /// (every non-abstract GameComponent subclass is added to the game on creation and load).
    /// </summary>
    public class GameComponent_Outsourcing : GameComponent
    {
        private List<ContractOffer> offers = new List<ContractOffer>();
        private List<Deployment> deployments = new List<Deployment>();
        private List<CourierDelivery> couriers = new List<CourierDelivery>();
        private bool initialFillDone;
        private int nextOfferId = 1;

        public static GameComponent_Outsourcing Instance => Current.Game?.GetComponent<GameComponent_Outsourcing>();

        public GameComponent_Outsourcing(Game game) { }

        public List<ContractOffer> Offers => offers;
        public List<Deployment> Deployments => deployments;

        public ContractOffer OfferById(int id) => offers.FirstOrDefault(o => o.id == id);

        /// <summary>Offers still open for new assignments (not expired, def intact).</summary>
        public List<ContractOffer> OpenOffers => offers.Where(o => o.Fillable).ToList();

        public int SlotsUsed(ContractOffer offer) => deployments.Count(d => d.offerId == offer.id);

        private void AddOffer(ContractOffer o)
        {
            o.id = nextOfferId++;
            offers.Add(o);
        }

        public void AddCourier(CourierDelivery c) => couriers.Add(c);

        public void RemoveDeployment(Deployment d) => deployments.Remove(d);

        /// <summary>Debug: drops untaken offers and refills the board.</summary>
        public void DebugRerollOffers()
        {
            offers.RemoveAll(o => SlotsUsed(o) == 0);
            initialFillDone = true;
            int now = Find.TickManager.TicksGame;
            while (OpenOffers.Count < Tuning.MinOffers)
            {
                ContractOffer o = OfferGenerator.MakeOffer(now, offers);
                if (o == null) break;
                AddOffer(o);
            }
        }

        /// <summary>Sends the given pawns on the offer (mothballs them) and returns the deployments created.</summary>
        public List<Deployment> Deploy(ContractOffer offer, List<Pawn> pawns, Map map)
        {
            int now = Find.TickManager.TicksGame;
            var created = new List<Deployment>();
            foreach (Pawn p in pawns)
            {
                if (!Mothball.CanSend(p) || SlotsUsed(offer) >= offer.slots) continue;
                Mothball.Send(p);
                var d = new Deployment
                {
                    pawn = p,
                    offerId = offer.id,
                    map = map,
                    startTick = now,
                    nextDeliveryTick = now + offer.def.deliveryIntervalDays * Tuning.TicksPerDay,
                    payMult = offer.def.PayMult(p),
                };
                deployments.Add(d);
                created.Add(d);
            }
            return created;
        }

        public override void GameComponentTick()
        {
            int now = Find.TickManager.TicksGame;
            if (now % Tuning.TickInterval != 0) return;

            // First tick of a game (or an old save): fill the board so the tab is not empty.
            if (!initialFillDone)
            {
                initialFillDone = true;
                while (OpenOffers.Count < Tuning.MinOffers)
                {
                    ContractOffer o = OfferGenerator.MakeOffer(now, offers);
                    if (o == null) break;
                    AddOffer(o);
                }
            }

            if (now % Tuning.NewOfferIntervalTicks == 0 && OpenOffers.Count < Tuning.MaxOffers)
            {
                ContractOffer o = OfferGenerator.MakeOffer(now, offers);
                if (o != null) AddOffer(o);
            }

            try { TickDeployments(now); }
            catch (Exception e) { Log.Error("[Outsourcing] Contract tick failed: " + e); }
        }

        /// <summary>Per-deployment simulation: cleanup, def-removal rescue, danger rolls, employer checks, pay deliveries, courier handovers.</summary>
        private void TickDeployments(int now)
        {
            deployments.RemoveAll(d => d.Gone);
            offers.RemoveAll(o => o.def == null || (o.expireTick <= now && SlotsUsed(o) == 0));

            // A contract def removed by a mod would strand the worker invisible forever: send them home instead (Review Focus 1).
            foreach (Deployment d in deployments.Where(x => x.Def == null && x.pawn != null).ToList())
            {
                Map map = (d.map != null && Find.Maps.Contains(d.map)) ? d.map : Find.AnyPlayerHomeMap;
                if (map == null) break; // hold and retry
                d.pendingReturn = ReturnKind.Shuttle;
                try { Mothball.Receive(d, map); }
                catch (Exception e) { Log.Error("[Outsourcing] Def-removal rescue failed: " + e); }
                Find.LetterStack.ReceiveLetter("OS_DefRemovedLabel".Translate(d.pawn.Named("PAWN")),
                    "OS_DefRemovedText".Translate(d.pawn.Named("PAWN")),
                    LetterDefOf.NeutralEvent, new LookTargets(d.pawn));
                RemoveDeployment(d);
            }

            // Local employers that turned hostile or died end their contracts at once (Review Focus 2).
            foreach (var g in deployments.Where(x => x.Offer?.employer != null).GroupBy(x => x.offerId).ToList())
            {
                List<Deployment> group = g.ToList();
                Faction employer = group[0].Offer.employer;
                if (employer.defeated || employer.HostileTo(Faction.OfPlayer))
                {
                    try { DangerEvents.EmployerGone(group); }
                    catch (Exception e) { Log.Error("[Outsourcing] Employer pass failed: " + e); }
                }
            }

            // One danger roll per deployment per day.
            foreach (Deployment d in deployments.Where(x => !x.returning).ToList())
            {
                try { DangerEvents.TickDanger(d, now); }
                catch (Exception e) { Log.Error("[Outsourcing] Danger roll failed: " + e); }
            }

            // Notices that ran out start the trip; due returns arrive home.
            try { Recall.TickReturns(now); }
            catch (Exception e) { Log.Error("[Outsourcing] Return tick failed: " + e); }

            // Pay deliveries: one shipment per offer, pooled over its working (not returning) deployments.
            foreach (var g in deployments.Where(x => !x.returning && x.Offer?.def != null).GroupBy(x => x.offerId).ToList())
            {
                List<Deployment> group = g.ToList();
                if (group.Min(x => x.nextDeliveryTick) <= now)
                {
                    try { Deliveries.DeliverDue(group, now); }
                    catch (Exception e) { Log.Error("[Outsourcing] Delivery failed: " + e); }
                }
            }

            // Couriers hand over their goods half a day after walking in.
            for (int i = couriers.Count - 1; i >= 0; i--)
            {
                if (couriers[i].dueTick > now) continue;
                try { Deliveries.CourierDump(couriers[i]); }
                catch (Exception e) { Log.Error("[Outsourcing] Courier handover failed: " + e); }
                couriers.RemoveAt(i);
            }
        }

        public override void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
                foreach (Deployment d in deployments)
                    if (d.map != null && !Find.Maps.Contains(d.map)) d.map = null;

            Scribe_Collections.Look(ref offers, "offers", LookMode.Deep);
            Scribe_Collections.Look(ref deployments, "deployments", LookMode.Deep);
            Scribe_Collections.Look(ref couriers, "couriers", LookMode.Deep);
            Scribe_Values.Look(ref initialFillDone, "initialFillDone", false);
            Scribe_Values.Look(ref nextOfferId, "nextOfferId", 1);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                offers ??= new List<ContractOffer>();
                deployments ??= new List<Deployment>();
                couriers ??= new List<CourierDelivery>();
                offers.RemoveAll(o => o?.def == null);
                deployments.RemoveAll(d => d == null);
                couriers.RemoveAll(c => c?.courier == null);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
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

        /// <summary>Sends the given pawns on the offer (mothballs them) and returns the deployments created.</summary>
        public List<Deployment> Deploy(ContractOffer offer, List<Pawn> pawns)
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

            try { TickDeployments(); }
            catch (Exception e) { Log.Error("[Outsourcing] Contract tick failed: " + e); }
        }

        /// <summary>Per-deployment simulation: bookkeeping now, deliveries/events/returns in later tasks.</summary>
        private void TickDeployments()
        {
            deployments.RemoveAll(d => d.Gone);
            offers.RemoveAll(o => o.def == null || (o.expireTick <= Find.TickManager.TicksGame && SlotsUsed(o) == 0));
        }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref offers, "offers", LookMode.Deep);
            Scribe_Collections.Look(ref deployments, "deployments", LookMode.Deep);
            Scribe_Values.Look(ref initialFillDone, "initialFillDone", false);
            Scribe_Values.Look(ref nextOfferId, "nextOfferId", 1);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                offers ??= new List<ContractOffer>();
                deployments ??= new List<Deployment>();
                offers.RemoveAll(o => o?.def == null);
                deployments.RemoveAll(d => d == null);
            }
        }
    }
}

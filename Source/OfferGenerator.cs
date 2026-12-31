using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Outsourcing
{
    public static class OfferGenerator
    {
        /// <summary>
        /// Makes one new offer: distant half the time (under the distant cap), local otherwise.
        /// Returns null when neither pool can serve an offer right now.
        /// </summary>
        public static ContractOffer MakeOffer(int now, List<ContractOffer> current)
        {
            List<Faction> localFactions = OutsourcingUtility.LocalEmployerFactions();
            int distantOpen = current.Count(o => o.Fillable && o.IsDistant);
            bool canDistant = ContractDef.DistantDefs.Any() && distantOpen < Tuning.MaxDistantOpen;
            bool canLocal = localFactions.Count > 0 && ContractDef.LocalDefs.Any();
            bool distant = canDistant && (!canLocal || Rand.Chance(0.5f));
            if (!distant && !canLocal) return null;

            var offer = new ContractOffer { expireTick = now + Tuning.OfferExpiryTicks };
            if (distant)
                offer.def = ContractDef.DistantDefs.RandomElement();
            else
            {
                offer.def = ContractDef.LocalDefs.RandomElement();
                offer.employer = localFactions.RandomElement();
            }
            offer.slots = Rand.RangeInclusive(offer.def.minSlots, offer.def.maxSlots);
            return offer;
        }
    }
}

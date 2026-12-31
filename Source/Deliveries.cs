using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace Outsourcing
{
    /// <summary>A pay shipment riding with a courier that walked in; dumped near the colony when due.</summary>
    public class CourierDelivery : IExposable
    {
        public Pawn courier;
        public int dueTick;
        public string payThingDef; // only these are handed over

        public void ExposeData()
        {
            Scribe_References.Look(ref courier, "courier");
            Scribe_Values.Look(ref dueTick, "dueTick", 0);
            Scribe_Values.Look(ref payThingDef, "payThingDef", "");
        }
    }

    /// <summary>Periodic pay deliveries: one shipment per contract per interval, all its workers pooled.</summary>
    public static class Deliveries
    {
        /// <summary>Delivers the pooled pay of one offer's working deployments. Leaves ticks unchanged when there is no map (retries).</summary>
        public static void DeliverDue(List<Deployment> group, int now)
        {
            Deployment first = group[0];
            ContractOffer offer = first.Offer;
            ContractDef d = first.Def;
            if (offer == null || d == null) return;

            Map map = group.Select(x => x.map).FirstOrDefault(m => m != null && Find.Maps.Contains(m)) ?? Find.AnyPlayerHomeMap;
            if (map == null) return; // whole colony caravanning: hold and retry (Review Focus 5)

            List<Deployment> working = group.Where(x => !x.returning).ToList();
            int amount = working.Sum(x => x.PayPerDelivery) + offer.giftPending;
            offer.giftPending = 0;
            List<Thing> things = MakeThings(d.payThing, amount);
            string employer = offer.employer != null ? offer.employer.Name : "OS_DistantEmployer".Translate();
            bool byPod = offer.IsDistant || (offer.employer?.def?.techLevel ?? TechLevel.Undefined) >= TechLevel.Spacer;

            if (byPod)
            {
                IntVec3 spot = DropCellFinder.TradeDropSpot(map);
                if (things.Count > 0) DropPodUtility.DropThingsNear(spot, map, things, forbid: false);
                Find.LetterStack.ReceiveLetter("OS_DeliveryLabel".Translate(employer),
                    "OS_DeliveryText".Translate(amount.Named("AMOUNT"), d.payThing.LabelCap.Named("THING"), employer.Named("EMPLOYER")),
                    LetterDefOf.PositiveEvent, new LookTargets(new GlobalTargetInfo(spot, map)), offer.employer);
            }
            else
            {
                SendCourier(map, offer, d, things, amount);
            }

            int interval = d.deliveryIntervalDays * Tuning.TicksPerDay;
            foreach (Deployment x in working)
            {
                x.nextDeliveryTick += interval;
                x.payDelivered += x.PayPerDelivery;
            }
        }

        /// <summary>A member of the employer faction walks in with the goods; the component dumps them near the colony half a day later.</summary>
        private static void SendCourier(Map map, ContractOffer offer, ContractDef d, List<Thing> things, int amount)
        {
            PawnKindDef kind = offer.employer.def.basicMemberKind;
            Pawn courier = kind != null ? PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, offer.employer)) : null;
            if (courier == null)
            {
                // No courier could be generated: do not lose the pay, drop it instead.
                IntVec3 spot = DropCellFinder.TradeDropSpot(map);
                if (things.Count > 0) DropPodUtility.DropThingsNear(spot, map, things, forbid: false);
                return;
            }

            RCellFinder.TryFindRandomPawnEntryCell(out IntVec3 edge, map, CellFinder.EdgeRoadChance_Neutral);
            GenSpawn.Spawn(courier, edge, map);
            foreach (Thing t in things) courier.inventory.innerContainer.TryAdd(t, false);
            LordMaker.MakeNewLord(offer.employer, new LordJob_VisitColony(), map, new List<Pawn> { courier });

            GameComponent_Outsourcing.Instance.AddCourier(new CourierDelivery
            {
                courier = courier,
                dueTick = Find.TickManager.TicksGame + Tuning.TicksPerDay / 2,
                payThingDef = d.payThing.defName,
            });

            Find.LetterStack.ReceiveLetter("OS_DeliveryLabel".Translate(offer.employer.Name),
                "OS_DeliveryText".Translate(amount.Named("AMOUNT"), d.payThing.LabelCap.Named("THING"), offer.employer.Name.Named("EMPLOYER"))
                + "\n\n" + "OS_DeliveryCourier".Translate(courier.Named("COURIER")),
                LetterDefOf.PositiveEvent, new LookTargets(courier), offer.employer);
        }

        /// <summary>Hands over whatever the courier still carries of the pay thing, near the courier (or the trade spot if it never made it).</summary>
        public static void CourierDump(CourierDelivery c)
        {
            Pawn courier = c.courier;
            Map map = courier?.MapHeld ?? Find.AnyPlayerHomeMap;
            if (courier == null || map == null) return;

            ThingDef payDef = DefDatabase<ThingDef>.GetNamedSilentFail(c.payThingDef);
            if (payDef != null)
            {
                IntVec3 spot = courier.Spawned ? CellFinder.RandomClosewalkCellNear(courier.Position, map, 4) : DropCellFinder.TradeDropSpot(map);
                foreach (Thing t in courier.inventory.innerContainer.Where(t => t.def == payDef).ToList())
                {
                    if (courier.inventory.innerContainer.Contains(t))
                        courier.inventory.innerContainer.Remove(t);
                    GenPlace.TryPlaceThing(t, spot, map, ThingPlaceMode.Near);
                }
            }
        }

        /// <summary>Stacks an amount of a thing like Comm Recruiter's silver dropper.</summary>
        public static List<Thing> MakeThings(ThingDef def, int amount)
        {
            var result = new List<Thing>();
            while (amount > 0)
            {
                Thing t = ThingMaker.MakeThing(def);
                t.stackCount = Mathf.Min(amount, def.stackLimit);
                amount -= t.stackCount;
                result.Add(t);
            }
            return result;
        }
    }
}

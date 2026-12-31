using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Outsourcing
{
    public static class OutsourcingUtility
    {
        /// <summary>Any spawned comms console (vanilla or modded subclass) on the map that can be used right now.</summary>
        public static bool HasUsableConsole(Map map)
        {
            if (map == null) return false;
            foreach (Building b in map.listerBuildings.allBuildingsColonist)
                if (b is Building_CommsConsole console && console.CanUseCommsNow)
                    return true;
            return false;
        }

        /// <summary>Factions with a settlement within LocalRadius tiles of any player map.</summary>
        public static List<Faction> LocalEmployerFactions()
        {
            var tiles = Find.Maps.Where(m => m.IsPlayerHome).Select(m => m.Tile).ToList();
            var result = new List<Faction>();
            if (tiles.Count == 0) return result;
            foreach (Settlement s in Find.WorldObjects.Settlements)
            {
                Faction f = s.Faction;
                if (!IsEmployerFaction(f) || result.Contains(f)) continue;
                foreach (int tile in tiles)
                {
                    if (Find.WorldGrid.TraversalDistanceBetween(s.Tile, tile) <= Tuning.LocalRadius)
                    {
                        result.Add(f);
                        break;
                    }
                }
            }
            return result;
        }

        /// <summary>A faction local contracts can be taken with. Mirrors Comm Recruiter's hire-faction rules.</summary>
        public static bool IsEmployerFaction(Faction f) =>
            f != null && !f.IsPlayer && !f.Hidden && !f.defeated && !f.temporary && f.def.humanlikeFaction
            && !f.HostileTo(Faction.OfPlayer);

        public static void AffectGoodwill(Faction f, int change, HistoryEventDef reason, GlobalTargetInfo? target = null)
        {
            if (f == null || change == 0 || f.IsPlayer || f.defeated) return;
            f.TryAffectGoodwillWith(Faction.OfPlayer, change, canSendMessage: true, canSendHostilityLetter: true, reason, target);
        }

        /// <summary>Silver in orbital trade beacon range.</summary>
        public static int BeaconSilver(Map map) =>
            map == null ? 0 : TradeUtility.AllLaunchableThingsForTrade(map).Where(t => t.def == ThingDefOf.Silver).Sum(t => t.stackCount);

        /// <summary>Charges silver from beacon range; false (and no charge) when there is not enough.</summary>
        public static bool ChargeSilver(Map map, int amount)
        {
            if (amount <= 0) return true;
            if (BeaconSilver(map) < amount) return false;
            TradeUtility.LaunchSilver(map, amount);
            return true;
        }
    }
}

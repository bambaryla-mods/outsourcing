using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Outsourcing
{
    /// <summary>Sends colonists off-screen as vanilla world pawns and brings them back.</summary>
    public static class Mothball
    {
        /// <summary>Free, adult, living, walking colonist on a player map. No prisoners, slaves, animals, or caravaners.</summary>
        public static bool CanSend(Pawn p)
        {
            return p != null
                && p.IsFreeColonist
                && !p.Dead
                && !p.Destroyed
                && !p.Downed
                && p.Spawned
                && p.Map != null
                && p.Map.ParentFaction == Faction.OfPlayer
                && p.ageTracker?.Adult == true;
        }

        /// <summary>Removes the pawn from the game as an active pawn: off-screen, no needs, no mood, faction and gear intact.</summary>
        public static void Send(Pawn p)
        {
            Caravan caravan = p.GetCaravan();
            if (caravan != null) caravan.RemovePawn(p);
            if (p.Spawned) p.DeSpawn();
            if (!p.IsWorldPawn()) Find.WorldPawns.PassToWorld(p);
        }

        /// <summary>Brings a mothballed pawn home: on foot they walk in from the edge, by shuttle or skip they arrive in a pod.</summary>
        public static void Receive(Deployment d, Map map)
        {
            Pawn p = d?.pawn;
            if (p == null || p.Destroyed || map == null) return;
            if (p.IsWorldPawn()) Find.WorldPawns.RemovePawn(p);
            if (d.pendingReturn == ReturnKind.Foot)
            {
                RCellFinder.TryFindRandomPawnEntryCell(out IntVec3 edge, map, CellFinder.EdgeRoadChance_Friendly);
                GenSpawn.Spawn(p, CellFinder.RandomClosewalkCellNear(edge, map, 4), map);
            }
            else
            {
                IntVec3 spot = DropCellFinder.TradeDropSpot(map);
                DropPodUtility.DropThingsNear(spot, map, new System.Collections.Generic.List<Thing> { p }, forbid: false);
            }
        }

        /// <summary>The pawn is gone for good: death, conversion, discarded.</summary>
        public static void RemoveForever(Pawn p)
        {
            if (p == null || p.Destroyed) return;
            if (p.IsWorldPawn()) Find.WorldPawns.RemovePawn(p);
            p.Destroy();
        }
    }
}

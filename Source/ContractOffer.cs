using RimWorld;
using Verse;

namespace Outsourcing
{
    /// <summary>An open offer on the Outsourcing tab, and (once taken) the contract its workers serve.</summary>
    public class ContractOffer : IExposable
    {
        public ContractDef def;
        public Faction employer; // null for distant contracts
        public int slots;
        public int expireTick;
        public int id; // persistent identity, so deployments can point at their offer across saves
        public int giftPending; // parting gift riding the next delivery (set by a conversion)

        public bool IsDistant => employer == null;
        public bool Fillable => def != null && expireTick > Find.TickManager.TicksGame;

        public void ExposeData()
        {
            Scribe_Defs.Look(ref def, "def");
            Scribe_References.Look(ref employer, "employer");
            Scribe_Values.Look(ref slots, "slots", 1);
            Scribe_Values.Look(ref expireTick, "expireTick", 0);
            Scribe_Values.Look(ref id, "id", 0);
            Scribe_Values.Look(ref giftPending, "giftPending", 0);
        }
    }
}

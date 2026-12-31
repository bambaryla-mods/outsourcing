using System;
using Verse;

namespace Outsourcing
{
    /// <summary>One colonist working abroad: the contract they serve and everything that happens to them out there.</summary>
    public class Deployment : IExposable
    {
        public Pawn pawn;
        public int offerId;
        public Map map;                     // where its pay delivers and the pawn returns
        public int startTick;
        public int nextDeliveryTick;
        public int noticeUntilTick;          // 0 = none
        public ReturnKind noticeReturn;     // method chosen for the trip that starts when the notice ends
        public ReturnKind pendingReturn;     // only meaningful while returning
        public bool returning;
        public int returnArriveTick;
        public int payDelivered;
        public int lastDangerDay = -1;
        public float payMult = 1f;           // fit at hire; the contract's terms are fixed then

        public ContractOffer Offer => GameComponent_Outsourcing.Instance?.OfferById(offerId);
        public ContractDef Def => Offer?.def;
        public bool OnNotice => noticeUntilTick > Find.TickManager.TicksGame;
        public bool Gone => pawn == null || pawn.Destroyed;

        /// <summary>What this pawn earns per delivery (fixed at hire).</summary>
        public int PayPerDelivery => Def == null ? 0 : (int)Math.Round(Def.payPerPawnPerDelivery * payMult);

        public void ExposeData()
        {
            Scribe_References.Look(ref pawn, "pawn");
            Scribe_Values.Look(ref offerId, "offerId", 0);
            Scribe_References.Look(ref map, "map");
            Scribe_Values.Look(ref startTick, "startTick", 0);
            Scribe_Values.Look(ref nextDeliveryTick, "nextDeliveryTick", 0);
            Scribe_Values.Look(ref noticeUntilTick, "noticeUntilTick", 0);
            Scribe_Values.Look(ref noticeReturn, "noticeReturn", ReturnKind.Foot);
            Scribe_Values.Look(ref pendingReturn, "pendingReturn", ReturnKind.Foot);
            Scribe_Values.Look(ref returning, "returning", false);
            Scribe_Values.Look(ref returnArriveTick, "returnArriveTick", 0);
            Scribe_Values.Look(ref payDelivered, "payDelivered", 0);
            Scribe_Values.Look(ref lastDangerDay, "lastDangerDay", -1);
            Scribe_Values.Look(ref payMult, "payMult", 1f);
        }
    }
}

namespace Outsourcing
{
    public static class Tuning
    {
        public const int TicksPerDay = 60000;
        public const int TickInterval = 250;

        // Offers
        public const int MinOffers = 4;
        public const int MaxOffers = 6;
        public const int NewOfferIntervalTicks = 2 * TicksPerDay;
        public const int OfferExpiryTicks = 10 * TicksPerDay;
        public const int MaxDistantOpen = 2;
        public const int LocalRadius = 25;

        // Deliveries
        public const int DeliveryIntervalTicks = 3 * TicksPerDay;

        // Danger odds per deployed pawn per day, indexed by (int)DangerTier: 0 = Safe, 1 = Risky, 2 = Deadly.
        public static readonly float[] MinorInjuryPerDay = { 0.0015f, 0.006f, 0.015f };
        public static readonly float[] SeriousInjuryPerDay = { 0.0008f, 0.003f, 0.008f };
        public static readonly float[] DeathPerDay = { 0.0002f, 0.001f, 0.0035f };
        public static readonly float[] ConversionPerDay = { 0.00005f, 0.0001f, 0.0002f };

        // Recall
        public const int NoticeTicks = 5 * TicksPerDay;
        public const int BreakFeeDaysOfPay = 10;
        public const int BreakGoodwillHit = 3;
        public const int DeathGoodwillHit = 15;

        // Return prices (silver per pawn), fallback for UI display; contracts carry their own values
        public const int ShuttleCost = 200;
        public const int SkipCost = 1500;

        // Pay
        public const float FitRejectBelow = 0.25f;
        public const float PayMultMin = 0.5f;
        public const float PayMultMax = 1.5f; // mult = PayMultMin + fit
    }
}

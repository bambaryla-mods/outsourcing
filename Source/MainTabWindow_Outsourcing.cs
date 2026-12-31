using RimWorld;
using UnityEngine;
using Verse;

namespace Outsourcing
{
    /// <summary>The Outsourcing main tab: open offers on the left, colonists working abroad on the right.</summary>
    public class MainTabWindow_Outsourcing : MainTabWindow
    {
        private const float RowHeight = 46f;
        private const float ColumnGap = 16f;

        private Vector2 offersScroll;

        public override Vector2 InitialSize => new Vector2(1100f, 640f);

        public override void DoWindowContents(Rect inRect)
        {
            GameComponent_Outsourcing comp = GameComponent_Outsourcing.Instance;
            bool hasConsole = OutsourcingUtility.HasUsableConsole(Find.CurrentMap);

            Rect top = inRect.TopPartPixels(hasConsole ? 34f : 66f);
            if (!hasConsole)
            {
                GUI.color = ColorLibrary.RedReadable;
                Widgets.Label(top, "OS_NoConsole".Translate());
                GUI.color = Color.white;
            }

            Rect body = inRect.BottomPartPixels(inRect.height - (hasConsole ? 34f : 66f));
            float columnWidth = (body.width - ColumnGap) / 2f;
            var offersRect = new Rect(body.x, body.y, columnWidth, body.height);
            var deployedRect = new Rect(body.x + columnWidth + ColumnGap, body.y, columnWidth, body.height);

            DrawOffers(offersRect, comp, hasConsole);
            DrawDeployed(deployedRect, comp);
        }

        private void DrawOffers(Rect rect, GameComponent_Outsourcing comp, bool hasConsole)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(rect.TopPartPixels(30f), "OS_OffersHeader".Translate());
            Text.Font = GameFont.Small;

            var offers = comp.OpenOffers;
            Rect listRect = rect.BottomPartPixels(rect.height - 34f);
            if (offers.Count == 0)
            {
                GUI.color = Color.grey;
                Widgets.Label(listRect, "OS_NoOffers".Translate());
                GUI.color = Color.white;
                return;
            }

            float viewHeight = offers.Count * RowHeight;
            var viewRect = new Rect(0f, 0f, listRect.width - 16f, viewHeight);
            Widgets.BeginScrollView(listRect, ref offersScroll, viewRect);
            var row = new Rect(0f, 0f, viewRect.width, RowHeight);
            foreach (ContractOffer offer in offers)
            {
                DrawOfferRow(row, offer, hasConsole);
                row.y += RowHeight;
            }
            Widgets.EndScrollView();
        }

        private void DrawOfferRow(Rect row, ContractOffer offer, bool hasConsole)
        {
            ContractDef d = offer.def;
            string employer = offer.employer != null ? offer.employer.Name : "OS_DistantEmployer".Translate();
            Widgets.Label(new Rect(row.x, row.y, row.width, 20f), d.label + " — " + employer);

            GUI.color = Color.grey;
            string details = DangerLabel(d)
                + " · " + "OS_Slots".Translate(comp_SlotsUsed(offer), offer.slots)
                + " · " + "OS_PayLine".Translate(d.payPerPawnPerDelivery + " " + d.payThing.LabelCap, d.deliveryIntervalDays)
                + " · " + "OS_Expires".Translate((offer.expireTick - Find.TickManager.TicksGame).ToStringTicksToPeriod());
            Widgets.Label(new Rect(row.x, row.y + 22f, row.width, 20f), details);
            GUI.color = Color.white;

            TooltipHandler.TipRegion(row, new TipSignal(OddsTooltip(d) + "\n\n" + d.description, offer.GetHashCode()));
        }

        /// <summary>Placeholder until deployments carry their offer (Task 6).</summary>
        private static int comp_SlotsUsed(ContractOffer offer) => 0;

        private void DrawDeployed(Rect rect, GameComponent_Outsourcing comp)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(rect.TopPartPixels(30f), "OS_DeployedHeader".Translate());
            Text.Font = GameFont.Small;
            // Deployment rows land with Task 6.
            _ = comp;
        }

        public static string DangerLabel(ContractDef d) =>
            d.danger switch
            {
                DangerTier.Deadly => "OS_DangerDeadly".Translate(),
                DangerTier.Risky => "OS_DangerRisky".Translate(),
                _ => "OS_DangerSafe".Translate(),
            };

        /// <summary>The per-day odds tooltip for a contract's danger tier.</summary>
        public static string OddsTooltip(ContractDef d)
        {
            int tier = (int)d.danger;
            return "OS_OddsTooltip".Translate(
                Pct(Tuning.MinorInjuryPerDay[tier]),
                Pct(Tuning.SeriousInjuryPerDay[tier]),
                Pct(Tuning.DeathPerDay[tier]),
                Pct(Tuning.ConversionPerDay[tier]));
        }

        private static string Pct(float odds) => (odds * 100f).ToString("0.###") + "%";
    }
}

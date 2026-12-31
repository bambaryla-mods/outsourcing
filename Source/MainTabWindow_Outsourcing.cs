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
        private Vector2 deployedScroll;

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
                DrawOfferRow(row, offer, hasConsole, comp);
                row.y += RowHeight;
            }
            Widgets.EndScrollView();
        }

        private void DrawOfferRow(Rect row, ContractOffer offer, bool hasConsole, GameComponent_Outsourcing comp)
        {
            ContractDef d = offer.def;
            string employer = offer.employer != null ? offer.employer.Name : "OS_DistantEmployer".Translate();
            Rect textRect = row.LeftPartPixels(row.width - 130f);
            Widgets.Label(new Rect(textRect.x, row.y, textRect.width, 20f), d.label + " — " + employer);

            GUI.color = Color.grey;
            string details = DangerLabel(d)
                + " · " + "OS_Slots".Translate(comp.SlotsUsed(offer), offer.slots)
                + " · " + "OS_PayLine".Translate(d.payPerPawnPerDelivery + " " + d.payThing.LabelCap, d.deliveryIntervalDays)
                + " · " + "OS_Expires".Translate((offer.expireTick - Find.TickManager.TicksGame).ToStringTicksToPeriod());
            Widgets.Label(new Rect(textRect.x, row.y + 22f, textRect.width, 20f), details);
            GUI.color = Color.white;

            TooltipHandler.TipRegion(textRect, new TipSignal(OddsTooltip(d) + "\n\n" + d.description, offer.GetHashCode()));

            // Real gate: the button is inert without a usable console or with all slots filled (the tooltip says why).
            var sendRect = new Rect(row.xMax - 120f, row.y + 10f, 120f, 30f);
            bool full = comp.SlotsUsed(offer) >= offer.slots;
            if (Widgets.ButtonText(sendRect, "OS_Send".Translate(), active: hasConsole && !full))
            {
                Find.WindowStack.Add(new Dialog_Assign(offer, Find.CurrentMap));
            }
            if (!hasConsole || full)
            {
                TooltipHandler.TipRegion(sendRect,
                    new TipSignal(!hasConsole ? "OS_NoConsole".Translate() : "OS_Full".Translate(), sendRect.GetHashCode()));
            }
        }

        private void DrawDeployed(Rect rect, GameComponent_Outsourcing comp)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(rect.TopPartPixels(30f), "OS_DeployedHeader".Translate());
            Text.Font = GameFont.Small;

            var deployed = comp.Deployments;
            Rect listRect = rect.BottomPartPixels(rect.height - 34f);
            if (deployed.Count == 0)
            {
                GUI.color = Color.grey;
                Widgets.Label(listRect.TopPartPixels(30f), "OS_DeployedNone".Translate());
                GUI.color = Color.white;
                return;
            }

            float viewHeight = deployed.Count * RowHeight;
            var viewRect = new Rect(0f, 0f, listRect.width - 16f, viewHeight);
            Widgets.BeginScrollView(listRect, ref deployedScroll, viewRect);
            var row = new Rect(0f, 0f, viewRect.width, RowHeight);
            int now = Find.TickManager.TicksGame;
            foreach (Deployment d in deployed)
            {
                if (d.Def == null || d.pawn == null) continue;
                string employer = d.Offer.employer != null ? d.Offer.employer.Name : "OS_DistantEmployer".Translate();
                Rect textRow = row.LeftPartPixels(row.width - 130f);
                Widgets.Label(new Rect(textRow.x, row.y, textRow.width, 20f), d.pawn.LabelShortCap + " — " + d.Def.label + " (" + employer + ")");
                GUI.color = Color.grey;
                Widgets.Label(new Rect(textRow.x, row.y + 22f, textRow.width, 20f),
                    "OS_DeployedDetail".Translate(d.payDelivered, d.Def.payThing.LabelCap, (now - d.startTick).ToStringTicksToPeriod(), DangerLabel(d.Def)));
                GUI.color = Color.white;
                TooltipHandler.TipRegion(textRow, new TipSignal(OddsTooltip(d.Def), d.pawn.thingIDNumber));

                var actionRect = new Rect(row.xMax - 120f, row.y + 8f, 120f, 30f);
                if (d.returning)
                {
                    GUI.color = Color.grey;
                    Widgets.Label(actionRect, "OS_Returning".Translate((d.returnArriveTick - now).ToStringTicksToPeriod()));
                    GUI.color = Color.white;
                }
                else if (d.OnNotice)
                {
                    GUI.color = Color.grey;
                    Widgets.Label(actionRect, "OS_OnNotice".Translate((d.noticeUntilTick - now).ToStringTicksToPeriod()));
                    GUI.color = Color.white;
                }
                else if (Widgets.ButtonText(actionRect, "OS_Recall".Translate()))
                {
                    Find.WindowStack.Add(new Dialog_Recall(d));
                }
                row.y += RowHeight;
            }
            Widgets.EndScrollView();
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
                Pct(Tuning.MinorInjuryPerDay[tier]).Named("MINOR"),
                Pct(Tuning.SeriousInjuryPerDay[tier]).Named("SERIOUS"),
                Pct(Tuning.DeathPerDay[tier]).Named("DEATH"),
                Pct(Tuning.ConversionPerDay[tier]).Named("CONV"));
        }

        private static string Pct(float odds) => (odds * 100f).ToString("0.###") + "%";
    }
}

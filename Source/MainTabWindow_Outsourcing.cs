using RimWorld;
using UnityEngine;
using Verse;

namespace Outsourcing
{
    /// <summary>The Outsourcing main tab: an orbital scene with the offers and workers over it.</summary>
    [StaticConstructorOnStartup]
    public class MainTabWindow_Outsourcing : MainTabWindow
    {
        private const float RowHeight = 46f;
        private const float PanelX = 18f;
        private const float PanelWidth = 560f;
        private const float OffersHeight = 330f;

        private static readonly Texture2D Background = ContentFinder<Texture2D>.Get("Outsourcing/TabBackground", reportFailure: false);
        private static readonly Color PanelFill = new Color(0.04f, 0.055f, 0.086f, 0.85f);
        private static readonly Color PanelEdge = new Color(0.35f, 0.42f, 0.51f, 0.9f);
        private static readonly Color PointerColor = new Color(0.55f, 0.67f, 0.78f, 0.8f);

        private Vector2 offersScroll;
        private Vector2 deployedScroll;

        public override Vector2 InitialSize => new Vector2(1100f, 640f);

        public override void DoWindowContents(Rect inRect)
        {
            GameComponent_Outsourcing comp = GameComponent_Outsourcing.Instance;
            bool hasConsole = OutsourcingUtility.HasUsableConsole(Find.CurrentMap);

            // The orbital scene: planet lower right, the fleet nearby. Plain dark if the texture is gone.
            if (Background != null) GUI.DrawTexture(inRect, Background);
            else
            {
                GUI.color = new Color(0.03f, 0.04f, 0.10f);
                GUI.DrawTexture(inRect, BaseContent.WhiteTex);
                GUI.color = Color.white;
            }

            float topHeight = hasConsole ? 40f : 70f;
            if (!hasConsole)
            {
                GUI.color = ColorLibrary.RedReadable;
                Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 60f), "OS_NoConsole".Translate());
                GUI.color = Color.white;
            }

            var offersRect = new Rect(inRect.x + PanelX, inRect.y + topHeight, PanelWidth, OffersHeight);
            float deployedTop = offersRect.yMax + 24f;
            var deployedRect = new Rect(inRect.x + PanelX, deployedTop, PanelWidth,
                Mathf.Max(120f, inRect.yMax - deployedTop - 18f));

            Panel(offersRect);
            Panel(deployedRect);

            // The fleet's ships point at the offers; the planet at the workers below.
            var shipAnchor = new Vector2(inRect.x + inRect.width * 0.69f, inRect.y + inRect.height * 0.24f);
            var planetAnchor = new Vector2(inRect.x + inRect.width * 0.60f, inRect.y + inRect.height * 0.72f);
            Vector2 offersEdge = new Vector2(offersRect.xMax, offersRect.y + offersRect.height * 0.5f);
            Vector2 workersEdge = new Vector2(deployedRect.xMax, deployedRect.y + deployedRect.height * 0.5f);
            DrawDashed(shipAnchor, offersEdge);
            DrawDashed(planetAnchor, workersEdge);
            DrawPointerCaption((shipAnchor + offersEdge) / 2f, "OS_PtrOffers".Translate());
            DrawPointerCaption((planetAnchor + workersEdge) / 2f, "OS_PtrLocals".Translate());

            DrawOffers(offersRect.ContractedBy(6f), comp, hasConsole);
            DrawDeployed(deployedRect.ContractedBy(6f), comp);
        }

        /// <summary>Semi-transparent panel the scene shows through.</summary>
        private static void Panel(Rect r)
        {
            Color prev = GUI.color;
            GUI.color = PanelFill;
            GUI.DrawTexture(r, BaseContent.WhiteTex);
            GUI.color = PanelEdge;
            Widgets.DrawBox(r);
            GUI.color = prev;
        }

        /// <summary>Dashed pointer line (1.7 has no dashed-line API; alternate short segments).</summary>
        private static void DrawDashed(Vector2 a, Vector2 b, int segments = 16)
        {
            for (int i = 0; i < segments; i += 2)
            {
                Vector2 p0 = Vector2.Lerp(a, b, i / (float)segments);
                Vector2 p1 = Vector2.Lerp(a, b, (i + 1.3f) / segments);
                Widgets.DrawLine(p0, p1, PointerColor, 2f);
            }
        }

        /// <summary>A label on a dark chip sitting on the pointer line, like a caption on a connector:
        /// the line passes under the chip instead of through the text.</summary>
        private static void DrawPointerCaption(Vector2 at, string text)
        {
            Vector2 size = Text.CalcSize(text);
            var chip = new Rect(at.x - size.x / 2f - 8f, at.y - size.y / 2f - 4f, size.x + 16f, size.y + 8f);
            Color prev = GUI.color;
            GUI.color = PanelFill;
            GUI.DrawTexture(chip, BaseContent.WhiteTex);
            GUI.color = PanelEdge;
            Widgets.DrawBox(chip);
            GUI.color = prev;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(chip, text);
            Text.Anchor = TextAnchor.UpperLeft;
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

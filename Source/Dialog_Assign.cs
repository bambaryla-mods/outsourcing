using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Outsourcing
{
    /// <summary>Picks colonists for a contract's slots: fit %, pay preview, reject reasons.</summary>
    public class Dialog_Assign : Window
    {
        private const float RowHeight = 34f;

        private readonly ContractOffer offer;
        private readonly Map map;
        private readonly HashSet<Pawn> selected = new HashSet<Pawn>();
        private Vector2 scroll;

        public override Vector2 InitialSize => new Vector2(660f, 640f);

        public Dialog_Assign(ContractOffer offer, Map map)
        {
            this.offer = offer;
            this.map = map;
            doCloseX = true;
            forcePause = true;
            absorbInputAroundWindow = true;
        }

        public override void DoWindowContents(Rect inRect)
        {
            GameComponent_Outsourcing comp = GameComponent_Outsourcing.Instance;
            ContractDef d = offer.def;
            string employer = offer.employer != null ? offer.employer.Name : "OS_DistantEmployer".Translate();
            int slotsLeft = offer.slots - comp.SlotsUsed(offer);

            Text.Font = GameFont.Medium;
            Widgets.Label(inRect.TopPartPixels(32f), "OS_AssignTitle".Translate(d.label, employer));
            Text.Font = GameFont.Small;

            // Title (y 0..32), header (y 34..76), list (y 80..H-64), footer buttons (bottom 44).
            Rect headRect = new Rect(inRect.x, inRect.y + 34f, inRect.width, 42f);
            GUI.color = Color.grey;
            Widgets.Label(headRect, "OS_AssignHeader".Translate(slotsLeft, MainTabWindow_Outsourcing.DangerLabel(d), d.deliveryIntervalDays));
            GUI.color = Color.white;

            Rect listRect = new Rect(inRect.x, inRect.y + 80f, inRect.width, inRect.height - 80f - 64f);
            List<Pawn> colonists = map.mapPawns.FreeColonists.Where(Mothball.CanSend).ToList();
            float viewHeight = Mathf.Max(colonists.Count * RowHeight, listRect.height);
            var viewRect = new Rect(0f, 0f, listRect.width - 16f, viewHeight);
            Widgets.BeginScrollView(listRect, ref scroll, viewRect);
            var row = new Rect(0f, 0f, viewRect.width, RowHeight);
            if (colonists.Count == 0)
            {
                GUI.color = Color.grey;
                Widgets.Label(viewRect.TopPartPixels(30f), "OS_NoEligible".Translate());
                GUI.color = Color.white;
            }
            foreach (Pawn p in colonists)
            {
                DrawPawnRow(row, p, slotsLeft);
                row.y += RowHeight;
            }
            Widgets.EndScrollView();

            // Footer: confirm / cancel
            var footer = new Rect(inRect.x, inRect.yMax - 44f, inRect.width, 44f);
            bool canConfirm = selected.Count > 0 && selected.Count <= slotsLeft;
            Rect confirmRect = new Rect(footer.xMax - 210f, footer.y, 200f, 40f);
            if (Widgets.ButtonText(confirmRect, "OS_ConfirmSend".Translate(selected.Count), active: canConfirm))
            {
                comp.Deploy(offer, selected.ToList(), map);
                Close();
            }
            if (Widgets.ButtonText(new Rect(confirmRect.x - 210f, footer.y, 200f, 40f), "OS_Cancel".Translate()))
                Close();
        }

        private void DrawPawnRow(Rect row, Pawn p, int slotsLeft)
        {
            ContractDef d = offer.def;
            bool hardOk = d.HardReqsMet(p);
            float fit = d.Fit(p);
            bool accepted = hardOk && fit >= Tuning.FitRejectBelow;
            bool canPick = accepted && selected.Count < slotsLeft;

            string name = p.LabelShortCap;
            string info;
            if (!hardOk)
                info = "OS_HardReqFail".Translate();
            else if (!accepted)
                info = "OS_PoorFit".Translate(Pct(fit));
            else
            {
                int pay = (int)Mathf.Round(d.payPerPawnPerDelivery * d.PayMult(p));
                info = "OS_FitPay".Translate(Pct(fit), pay);
            }

            // Checkbox first, then the name, then the info in its own column - the fit/pay text
            // can never be covered by the checkbox this way.
            bool checkOn = selected.Contains(p);
            Widgets.Checkbox(row.x, row.y + 5f, ref checkOn, 24f, !canPick && !checkOn);
            if (checkOn) selected.Add(p);
            else selected.Remove(p);

            Widgets.Label(new Rect(row.x + 32f, row.y, 210f, RowHeight), name);
            GUI.color = accepted ? Color.grey : ColorLibrary.RedReadable;
            Widgets.Label(new Rect(row.x + 250f, row.y, row.width - 250f, RowHeight), info);
            GUI.color = Color.white;

            TooltipHandler.TipRegion(row, new TipSignal(
                "OS_FitDetail".Translate(Pct(fit), d.weights?.Select(w => w.skill.LabelCap + " " + w.weight).ToLineList() ?? "-")
                + "\n" + MainTabWindow_Outsourcing.OddsTooltip(d), p.thingIDNumber));
        }

        private static string Pct(float v) => (v * 100f).ToString("0") + "%";
    }
}

using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Outsourcing
{
    /// <summary>Breaks one worker's contract: penalty choice (fee or notice) and return method from the contract's menu.</summary>
    public class Dialog_Recall : Window
    {
        private readonly Deployment deployment;
        private bool payFee = true;
        private int chosenIndex;

        public override Vector2 InitialSize => new Vector2(520f, 520f);

        public Dialog_Recall(Deployment deployment)
        {
            this.deployment = deployment;
            doCloseX = true;
            forcePause = true;
            absorbInputAroundWindow = true;
            chosenIndex = deployment.Def.returns?.IndexOf(Recall.Baseline(deployment.Def)) ?? 0;
            if (chosenIndex < 0) chosenIndex = 0;
        }

        public override void DoWindowContents(Rect inRect)
        {
            ContractDef d = deployment.Def;
            Map map = Find.CurrentMap;
            int beacon = OutsourcingUtility.BeaconSilver(map);
            int fee = Recall.FeeFor(deployment);

            Text.Font = GameFont.Medium;
            Widgets.Label(inRect.TopPartPixels(32f), "OS_RecallTitle".Translate(deployment.pawn.Named("PAWN"), d.label.Named("JOB")));
            Text.Font = GameFont.Small;

            // Title (y 0..32), content (y 36..H-60), footer buttons (bottom 44).
            var content = new Rect(inRect.x, inRect.y + 36f, inRect.width, inRect.height - 36f - 60f);

            // Penalty
            Widgets.Label(content.TopPartPixels(24f), "OS_PenaltyHeader".Translate());
            var noticeRect = new Rect(content.x, content.y + 26f, content.width, 26f);
            bool noticeOn = !payFee;
            Widgets.CheckboxLabeled(noticeRect, "OS_NoticeOption".Translate(Tuning.NoticeTicks / Tuning.TicksPerDay), ref noticeOn, disabled: false);
            if (noticeOn) payFee = false;

            var feeRect = new Rect(content.x, noticeRect.yMax + 2f, content.width, 26f);
            bool feeOn = payFee;
            Widgets.CheckboxLabeled(feeRect, "OS_FeeOption".Translate(fee.Named("FEE")), ref feeOn, disabled: beacon < fee);
            if (feeOn) payFee = true;
            if (beacon < fee)
            {
                GUI.color = ColorLibrary.RedReadable;
                Widgets.Label(new Rect(content.x, feeRect.yMax + 2f, content.width, 20f), "OS_CannotAfford".Translate((fee - beacon).Named("SHORT")));
                GUI.color = Color.white;
            }

            // Return method
            float methodTop = feeRect.yMax + (beacon < fee ? 26f : 8f);
            Widgets.Label(new Rect(content.x, methodTop, content.width, 24f), "OS_MethodHeader".Translate());
            var methods = d.returns ?? new List<ReturnOption>();
            var row = new Rect(content.x, methodTop + 26f, content.width, 30f);
            for (int i = 0; i < methods.Count; i++)
            {
                ReturnOption opt = methods[i];
                int cost = opt.silverPerPawn;
                string label = Recall.KindLabel(opt.kind)
                    + " · " + "OS_Days".Translate(opt.days)
                    + (cost > 0 ? " · " + "OS_Cost".Translate(cost.Named("COST")) : " · " + "OS_Free".Translate());
                bool disabled = cost > beacon;
                if (Widgets.ButtonText(row, label, active: !disabled))
                    chosenIndex = i;
                if (i == chosenIndex) Widgets.DrawHighlight(row);
                if (disabled) GUI.color = Color.grey;
                row.y += 32f;
                GUI.color = Color.white;
            }

            // Confirm
            var confirmRect = new Rect(inRect.xMax - 210f, inRect.yMax - 44f, 200f, 40f);
            bool canConfirm = methods.Count > 0 && (!payFee || beacon >= fee);
            if (Widgets.ButtonText(confirmRect, "OS_RecallConfirm".Translate(), active: canConfirm))
            {
                Recall.Break(deployment, payFee, methods[chosenIndex], map);
                Close();
            }
            if (Widgets.ButtonText(new Rect(confirmRect.x - 210f, inRect.yMax - 44f, 200f, 40f), "OS_Cancel".Translate()))
                Close();
        }
    }
}

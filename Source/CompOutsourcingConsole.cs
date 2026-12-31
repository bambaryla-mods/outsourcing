using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Outsourcing
{
    /// <summary>The "Outsourcing" gizmo on every comms console, opening the job board.</summary>
    [StaticConstructorOnStartup]
    public class CompOutsourcingConsole : ThingComp
    {
        private static readonly Texture2D Icon =
            ContentFinder<Texture2D>.Get("UI/Commands/OS_OpenOutsourcing", reportFailure: false) ?? TexCommand.SquadAttack;

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (parent.Faction != Faction.OfPlayer || !parent.Spawned) yield break;
            var cmd = new Command_Action
            {
                defaultLabel = "OS_OpenOutsourcing".Translate(),
                defaultDesc = "OS_OpenOutsourcingDesc".Translate(),
                icon = Icon,
                action = () => Find.WindowStack.Add(new Dialog_Outsourcing(parent.Map)),
            };
            if (parent is Building_CommsConsole console && !console.CanUseCommsNow)
            {
                cmd.Disable(parent.Map.gameConditionManager.ElectricityDisabled(parent.Map)
                    ? "CannotUseSolarFlare".Translate()
                    : "CannotUseNoPower".Translate());
            }
            yield return cmd;
        }
    }
}

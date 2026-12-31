using RimWorld;
using Verse;

namespace Outsourcing
{
    /// <summary>
    /// Adds the Outsourcing comp to every comms console def (including subclasses).
    /// Done in code rather than an XML patch so modded consoles without a comps node are covered.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class DefInjector
    {
        static DefInjector()
        {
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (def.thingClass == null || !typeof(Building_CommsConsole).IsAssignableFrom(def.thingClass)) continue;
                def.comps ??= new System.Collections.Generic.List<CompProperties>();
                if (def.comps.Any(c => c.compClass == typeof(CompOutsourcingConsole))) continue;
                def.comps.Add(new CompProperties { compClass = typeof(CompOutsourcingConsole) });
            }
        }
    }
}

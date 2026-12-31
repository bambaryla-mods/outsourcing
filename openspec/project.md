# Project: Outsourcing

RimWorld 1.7 mod. Adds an "Outsourcing" main tab where the player sends free colonists on indefinite work contracts with local factions and distant off-world employers, in exchange for periodic pay deliveries.

## Stack
- XML: `Defs/` (main button, history events, contract defs), `Languages/English/Keyed/`. Contract types are XML `ContractDef`s, extensible without code.
- C# in `Source/`, output `1.7/Assemblies/Outsourcing.dll`.
- Build: `dotnet build Source/Outsourcing.csproj -c Release` (SDK 10.0.401 installed).
- RimWorld 1.7 ships on Waylith (CoreCLR, net10.0), not Unity/Mono. The csproj targets `net10.0` and references `Assembly-CSharp.dll` and `UnityStubs.dll` from the game root (`Private=False`). `UnityEngine*` references are redirected to `UnityStubs` at runtime.
- No Harmony. The tab is a vanilla `MainButtonDef`, and the simulation runs from a `GameComponent` (auto-registered in 1.7, no XML needed). Deployed pawns are vanilla off-screen world pawns.
- No dependency on Comm Recruiter. It is a sibling mod with matching conventions, not a companion.

## Conventions
- packageId `bambaryla.outsourcing`, author Bambaryla, namespace `Outsourcing`, def prefix `OS_`.
- Every player-facing string is a Keyed translation; contract labels/descriptions live in their defs.
- Other mods may be read to learn conventions and APIs. Their code is never copied.
- Changes are proposed under `openspec/changes/<id>/` and archived into `openspec/specs/`.
- Every tunable number lives in `Source/Tuning.cs`.

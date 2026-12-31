# Outsourcing

A RimWorld 1.7 mod. Send your colonists to work for others on indefinite contracts.

Player guide: https://bambaryla-mods.github.io/rimworldOutsourcing/

## What it does

- An **Outsourcing** button on every comms console opens a job board listing rotating job offers from two pools: real settlements near you on the world map, and distant off-world employers (war fleets, spacer cities, orbital stations) that exist only as flavor. The button needs a powered, usable console, like every other comms use.
- Every contract is a plain XML def (`<Outsourcing.ContractDef>`) — skills with weights, hard requirements, slots, danger tier, pay form and return methods. The mod ships 22 types (shepherds, doctors, nurses, teachers, bounty hunters, fleet crew, corvette captain...), and more can be added with XML alone (note: RimWorld 1.7 requires the namespace-qualified node name, so write `<Outsourcing.ContractDef>` even in your own mod).
- You send free colonists on indefinite contracts. Fit matters: weak candidates are rejected or earn less, strong fits earn a bonus. Colonists are mothballed off-screen while away — no needs, no mood, no rescue missions.
- Employers deliver pay every few days: caravans or pods with silver, steel, milk, medicine, whatever the contract pays in.
- Each contract shows its danger tier and the exact odds up front. Workers can come home scarred, be shipped home badly wounded, die on the job, or - rarely - stay out there forever.
- Break a contract any time: pay a silver fee or serve a notice period. Returns use the contract's own menu: walk home free, pay for a shuttle, or pay a lot for a skip gate.
- Local contracts carry diplomatic weight: deaths cost the employer faction goodwill, and a hostile or defeated employer ends its contracts at once.

## Building

The C# source is in `Source/`. It targets net10.0 (RimWorld 1.7 on Waylith, CoreCLR). `Outsourcing.csproj` builds `1.7/Assemblies/Outsourcing.dll`:

```
dotnet build Source/Outsourcing.csproj -c Release
```

No Harmony: the button is a `ThingComp` added to every comms console def at startup (the Comm Recruiter pattern), the simulation runs from an auto-registered `GameComponent`.

Removing the mod mid-contract loses the deployed colonists (they stay off-screen world pawns).

## License

[CC BY-NC-SA 4.0](LICENSE)

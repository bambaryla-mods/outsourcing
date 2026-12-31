# Outsourcing — Design

RimWorld 1.7 mod. A new **Outsourcing** main tab lists contract opportunities; the
player sends colonists away on indefinite contracts, receives periodic pay
deliveries, and manages their return. The mirror image of Comm Recruiter: there,
factions send pawns in; here, the player sends pawns out.

## Intent and why

Surplus colonists currently just sit in the colony eating. Outsourcing gives
them ongoing economic value — and real risk — by putting them on the world's
job market. It pairs with Comm Recruiter as a matched set (pawns flow both
directions), but neither mod requires the other.

## Goals

### The tab
- A new main tab, **Outsourcing**, alongside Architect, Work etc. (vanilla
  `MainTabDef` + custom `MainTabWindow`), listing all current opportunities.
- The tab is **gated on a comms console**, like Comm Recruiter's hire window:
  with no comms console in the colony the offers cannot be taken (exact
  presentation — disabled tab, empty tab with a message — is a builder call).
- Opportunities come from two pools:
  - **Local**: generated from real settlements and factions near the player on
    the world map — neighbors want shepherds, a nearby town wants miners.
  - **Distant**: fictional off-world employers that exist only as flavor — a
    war fleet short on crew, a spacer city, an orbital station.
- Local and distant offers share the same tab and mechanics; only the
  diplomatic consequences differ.

### Contracts
- Contract types are **XML defs** (`ContractDef` in `Defs/ContractDefs/`): the
  mod ships a broad set (shepherds, miners, farmers, doctors, nurses, medics,
  teachers, trainers, office workers, factory workers, crafters, bounty
  hunters, companions, researchers, fleet crew, corvette captain, orbital
  techs, salvage crew, spacer artisans...), and other mods — or users — can
  add more with XML alone, no code changes.
- Each contract declares a **skill profile**: valued skills with weights and a
  pay curve, and optionally hard requirements (traits or capabilities). A
  strawberry-picking job weights nothing and pays pennies; a corvette captain
  demands high Intellectual and Shooting and pays handsomely. Weak candidates
  are rejected or earn a fraction of the pay; strong fits earn the full rate
  or a bonus.
- Contracts have **multiple slots**: a fleet wants a crew of 3–5, a neighbor
  one shepherd. Each colonist is scored against the profile individually.
  Contracts can start partially filled (whether all slots must be filled, and
  whether slots can be filled later mid-contract, is a builder call).
- Contracts are **indefinite**: they run until broken, or ended by death,
  conversion, or serious injury. They do not expire while a pawn serves them;
  open offers expire if not taken.
- Pay form is **per contract** — a shepherd job pays in animal produce, an
  officer in silver, a mining outfit in ore. Pay arrives as **periodic
  deliveries** every N days: caravans or pods from local employers, drop pods
  from orbit for distant ones.
- Each contract has a visible **danger tier** (safe / risky / deadly) shown on
  its card, with the concrete per-event odds (injury, death, conversion) in a
  tooltip. Danger drives the economics: deadly tours pay multiples of safe
  jobs.

### While away ("mothballed")
- An assigned colonist is **mothballed**: removed from the game as an active
  pawn, held off-screen (vanilla world-pawn state) by a `GameComponent`. No
  mood, no needs, no food, no visibility, no rescue or interception. Their
  traits, body, and relationships persist intact.
- Mothballed pawns keep whatever they wear and carry, and return with it.
- Only **free colonists** are eligible — no prisoners, slaves, or animals.
- The tab shows each deployed colonist: contract, employer, pay to date,
  time away, and the danger they face.

### Events
- **Minor injuries** accumulate silently; whenever the pawn returns, the
  danger odds' scars ride home with them.
- **Serious injuries** end the contract early: a letter arrives and the pawn
  is shipped home with real wounds, pay flow stops.
- **Death**: a letter arrives; the pawn is gone.
- **Conversion** (very low chance, shown in the odds tooltip): it just happens
  — a letter announces the pawn has made a new life out there and is never
  coming back, perhaps with a parting note or gift. No negotiation, no
  warning beyond the published odds.

### Diplomacy (local only)
- Local contracts are tied to real factions. A colonist dying on the job costs
  goodwill with that faction; low goodwill means fewer or worse local offers.
  Breaking a local contract carries a small goodwill hit on top of the break
  penalty. Distant contracts touch no faction.

### Breaking and returning
- A contract can be broken at any time. The player chooses the penalty:
  a **silver fee**, or a **notice period** — the pawn serves N more days
  before the return trip starts; paying the fee waives the notice.
- Return methods are a **per-contract menu**: each contract declares which
  methods exist, one free baseline, the rest paid upgrades; speed and cost
  live on the contract, not on a global price list. Examples: the fleet job's
  baseline is its own shuttle (free, but no walking home from orbit) with a
  paid skip upgrade; the shepherd walks home free, can hire a taxi shuttle,
  and skip is not offered at all.

## Non-goals

- No dependency on Comm Recruiter and no shared code between the two mods.
- No visible travel for deployed pawns, and no rescue, visit, or interception.
- No management of a mothballed pawn's mood, needs, or activities while away.
- No prisoner, slave, or animal outsourcing.

## Anti-goals

- Hidden odds: the player must always be able to see the risk they signed up
  for. A danger tier with unreachable numbers is a failure.
- A job board floating free of the world for *local* contracts: neighbors are
  real settlements of real factions.
- Pawn micromanagement while away: the point of mothballing is that they're
  gone.

## Constraints

- RimWorld 1.7, which ships on Waylith (CoreCLR, net10.0) — no Unity/Mono,
  no `RimWorldWin64_Data/Managed`. The csproj targets `net10.0` and references
  `Assembly-CSharp.dll` and `UnityStubs.dll` from the game root
  (`Private=False`); `UnityEngine*` references resolve to `UnityStubs` at
  runtime. Build with `dotnet build -c Release`, as Comm Recruiter does.
- No Harmony. The tab is a vanilla `MainTabDef`; the simulation runs from a
  `GameComponent`.
- Every player-facing string is a Keyed translation (`Languages/English/Keyed/`).
- Conventions mirroring Comm Recruiter: packageId `bambaryla.outsourcing`,
  author Bambaryla, namespace `Outsourcing`, def prefix `OS_`, folder layout
  `About/`, `Defs/`, `Languages/`, `Source/`, `1.7/Assemblies/`,
  `LoadFolders.xml`, README, CC BY-NC-SA 4.0 license, `openspec/` for specs.
- Pawns are stored through vanilla world-pawn APIs, the same mechanism Comm
  Recruiter uses for hirees before they arrive — pointed the other way.

## Approaches

1. **Fully standalone sibling mod (chosen).** New folder beside Comm
   Recruiter, same conventions, no dependency. Local contracts use the
   vanilla faction goodwill the game already tracks; the mods rhyme but each
   runs alone. Chosen because vanilla goodwill fully covers the diplomatic
   weight asked for, and each mod stays independently playable and releasable.
2. **Companion mod depending on Comm Recruiter**, sharing its goodwill-tier
   code for one progression across both mods. Rejected: forces players to run
   both, couples builds and releases.
3. **XML-only.** Rejected: mothballing, per-contract simulation, and a custom
   main tab all need C#.

## Decided in conversation

Everything above under Goals reflects decisions made with the author:
mothballed (abstract) over visible travel; both local and distant employers;
skill profiles with per-contract variance (some jobs nearly skill-free);
open odds over hidden; periodic deliveries with per-contract pay form;
break penalty = player's choice of silver fee or notice period, with
per-contract restricted return methods and paid upgrades; injuries split
minor (silent, on return) and serious (contract ends early, shipped home
wounded); death by letter; conversion a very low roll that just happens;
only free colonists eligible; standalone build (approach 1); contracts have
multiple slots; the tab is gated on a comms console.

The following were settled as the author's standing preferences rather than
fresh decisions: mothballed pawns keep and return with their gear (mirrors
Comm Recruiter's hirees going home with what they were given), and the small
goodwill hit on breaking a local contract (diplomatic weight was part of the
chosen approach).

## Left to the builder

All marked as builder calls; initial values are tuning, not design.

- **Offer pacing**: how many offers visible at once, refresh cadence, how
  long untaken offers expire, and the local/distant mix.
- **Contract def balance**: the shipped `ContractDef` set's pay curves,
  weights, slots, and danger assignments are initial values, tuned in XML.
- **Danger odds**: per-tier event probabilities (injury, death, conversion)
  and the minor/serious injury split; conversion stays very low by design.
- **Penalty tuning**: fee scaling, notice lengths, return-method speeds and
  costs per contract.
- **Conversion outcome details**: parting gift, and whether a converted pawn
  becomes a real world pawn at that settlement (local) or is removed
  (distant).
- **Tab UI layout**: cards for offers, deployed-pawn list, assignment flow,
  break/recall flow; icon art starts as a placeholder.
- **RimWorld plumbing**: the letter defs, history events, and Keyed strings
  needed for the above; how offers are persisted in save data.

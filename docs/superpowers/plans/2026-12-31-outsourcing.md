# Outsourcing Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task (Native execution, per the user's standing instruction). Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build the Outsourcing RimWorld 1.7 mod from the approved design: an Outsourcing main tab where the player sends free colonists on indefinite contracts with local factions or distant off-world employers, receives periodic pay deliveries, and manages risk (injury, death, rare conversion) and recall.

**Architecture:** One auto-registered `GameComponent_Outsourcing` owns all state (open offers + deployments) and runs the whole simulation on a 250-tick interval. Pawns on contract are mothballed as vanilla world pawns (sent with `Find.WorldPawns.PassToWorld`, no needs/mood tracking). The tab is a vanilla `MainButtonDef` with a custom `MainTabWindow_Outsourcing`; assignment and recall are dialogs it opens. No Harmony, no XML patches.

**Tech Stack:** C# / net10.0 against RimWorld 1.7 (Waylith, CoreCLR). Build with `dotnet build Source/Outsourcing.csproj -c Release`. No unit test framework exists for this codebase (game API, no test harness); verification per task is a clean Release build plus in-game debug actions, with one dedicated in-game verification pass at the end (same as Comm Recruiter's workflow).

**Spec:** `docs/superpowers/specs/2026-12-31-outsourcing-design.md` (approved). The plan argues from the spec; read both.

## Global Constraints

- Mod folder `Mods/Outsourcing`, packageId `bambaryla.outsourcing`, author Bambaryla, namespace `Outsourcing`, def prefix `OS_`, Keyed prefix `OS_`.
- RimWorld 1.7 only. `Source/Outsourcing.csproj` mirrors CommRecruiter.csproj exactly (net10.0, `Assembly-CSharp` + `UnityStubs` from game root `..\..\..` with `Private=False`, output `..\1.7\Assemblies\`).
- No Harmony. GameComponent subclasses auto-register in 1.7 (verified: no `GameComponentDef` needed). The tab is a `MainButtonDef` with `tabWindowClass`.
- No dependency on Comm Recruiter, no shared code. Other mods may be read for conventions; their code is never copied.
- Every player-facing string is a Keyed translation in `Languages/English/Keyed/Outsourcing.xml`. No literal English in UI code.
- Every tunable number lives in `Source/Tuning.cs` as a const. Values pinned in Task 2 are the initial design values; changing them later is balance work, not redesign.
- Commits: plain messages in Comm Recruiter's style ("Site: tabs in a top bar"), no AI attribution lines.

## Review Focus

The five conditions most likely to bite a player, each pinned to its owning task's verification:

1. **Save/load mid-contract** — deployments restore with their pawn, offer, and pending-return state; no null-pawn crashes after load. Pinned: Task 4 (ExposeData) + Task 11 (load a save with active deployments).
2. **Employer faction turns hostile or defeated while pawns are deployed** — contract ends immediately, pawns recalled free by the contract's baseline return, letter sent; no pawns stuck mothballed forever. Pinned: Task 8 (employer check pass) + Task 11 scenario.
3. **Player cannot pay the break fee or return upgrade** — fee/skip buttons disabled with the beacon-silver shortfall shown; notice period and cheaper methods remain usable. Pinned: Task 9 (payment gating) + Task 11 scenario.
4. **Colony has no comms console / no powered console** — tab shows the gate message; no offers can be taken; already-deployed pawns still tick (deliveries, events, returns work without a console). Pinned: Task 5 (gate applies to taking offers only) + Task 11 scenario.
5. **Delivery or return while the home map is gone (all colonists caravanning)** — fall back to `Find.AnyPlayerHomeMap`; if none, hold the delivery/return until one exists; never drop things into a null map. Pinned: Task 7 + Task 9 (map fallback) + Task 11 scenario.

---

### Task 1: Repo scaffold and openspec

**Files:**
- Create: `About/About.xml`, `LoadFolders.xml`, `README.md`, `LICENSE`
- Create: `openspec/project.md`, `openspec/changes/add-outsourcing/proposal.md`, `openspec/changes/add-outsourcing/tasks.md`, `openspec/changes/add-outsourcing/specs/<capability>/spec.md`
- Create: `Source/Outsourcing.csproj`, `Source/AssemblyInfo.cs`
- Move into git: existing `docs/` (design doc + this plan)

**Interfaces:**
- Produces: a building `Outsourcing.dll`; git repo on branch `main` with everything committed.

- [ ] **Step 1: Initialize the repo**

Run `git init -b main` in `Mods/Outsourcing`. (The folder already holds `docs/`; an earlier auto-block stopped git init — confirm it when prompted.)

- [ ] **Step 2: Write the metadata files**

`About/About.xml` mirrors CommRecruiter's shape: name `Outsourcing`, packageId `bambaryla.outsourcing`, `<supportedVersions><li>1.7</li></supportedVersions>`, description summarizing the design in 2–3 sentences (tab, contracts, deliveries, risk, recall). No `loadAfter`.
`LoadFolders.xml` identical to CommRecruiter's minus the UIRethemed line: `<loadFolders><v1.7><li>/</li><li>1.7</li></v1.7></loadFolders>`.
`README.md`: mirror CommRecruiter's README (What it does / Building / License sections), content from the design doc. Note under Building: "Removing the mod mid-contract loses the deployed colonists (they stay off-screen world pawns)."
`LICENSE`: copy the CC BY-NC-SA 4.0 text from CommRecruiter's LICENSE file verbatim (same license).

- [ ] **Step 3: Write the openspec docs**

`openspec/project.md`: mirror CommRecruiter's (stack, build command, conventions — packageId `bambaryla.outsourcing`, prefix `OS_`, Keyed translations, openspec workflow). `proposal.md`: why/what/impact in CommRecruiter's proposal style, from the design doc. `tasks.md`: this plan's task list, unchecked. Spec deltas, one file per capability: `outsourcing-tab`, `contract-offers`, `deployment`, `pay-deliveries`, `danger-events`, `recall` — each a short spec of that capability's requirements from the design doc.

- [ ] **Step 4: Create the csproj and an empty assembly**

`Source/Outsourcing.csproj`: copy CommRecruiter.csproj, change `RootNamespace`/`AssemblyName` to `Outsourcing`, drop the `UIRethemedCompat` compile-remove line. `Source/AssemblyInfo.cs`: a single placeholder `namespace Outsourcing { }` so the build emits a dll.

- [ ] **Step 5: Build and commit**

Run: `dotnet build Source/Outsourcing.csproj -c Release`
Expected: `Build succeeded`, `1.7/Assemblies/Outsourcing.dll` exists.
Commit everything (metadata, openspec, docs, Source, a `.gitignore` with `obj/` and `1.7/Assemblies/`): message `Initial commit: Outsourcing`.

### Task 2: Defs, DefOf, Tuning, Keyed strings

**Files:**
- Create: `Defs/MainButtonDef.xml`, `Defs/HistoryEventDefs.xml`
- Create: `Source/OS_DefOf.cs`, `Source/Tuning.cs`
- Create: `Languages/English/Keyed/Outsourcing.xml`

**Interfaces:**
- Produces: `OS_DefOf.OS_Outsourcing` (MainButtonDef), history events `OS_DefOf.OS_ColonistDiedOnJob`, `OS_DefOf.OS_ContractBroken`; all constants below for later tasks; Keyed strings for the tab (extended per task as needed).

- [ ] **Step 1: Defs**

`Defs/MainButtonDef.xml` in Numbers' exact shape:

```xml
<MainButtonDef>
  <defName>OS_Outsourcing</defName>
  <label>Outsourcing</label>
  <description>Browse contract offers and manage colonists working abroad.</description>
  <tabWindowClass>Outsourcing.MainTabWindow_Outsourcing</tabWindowClass>
  <order>25</order>
</MainButtonDef>
```

(No hotkey — leave it to a later tuning pass.) `Defs/HistoryEventDefs.xml`: `OS_ColonistDiedOnJob` ("colonist died on an outsourced contract") and `OS_ContractBroken` ("broke an outsourced contract"), same shape as CommRecruiter's.

- [ ] **Step 2: Tuning constants — the pinned initial values**

`Source/Tuning.cs` in CommRecruiter's style (consts, grouped by comment). These are the design's initial values:

```
TicksPerDay 60000; TickInterval 250
Offers: MinOffers 4, MaxOffers 6, NewOfferIntervalTicks 2 days, OfferExpiryTicks 10 days, MaxDistantOpen 2
Delivery: DeliveryIntervalTicks 3 days (default; defs may override 3–5)
Danger per-day odds (floats, per deployed pawn per day):
  Safe:    Minor 0.0015  Serious 0.0008  Death 0.0002  Conversion 0.00005
  Risky:   Minor 0.006   Serious 0.003   Death 0.001    Conversion 0.0001
  Deadly:  Minor 0.015   Serious 0.008   Death 0.0035   Conversion 0.0002
Recall: NoticeTicks 5 days; BreakFeeDaysOfPay 10; BreakGoodwillHit 3 (local only); DeathGoodwillHit 15 (local only)
Return prices (silver per pawn): ShuttleCost 200, SkipCost 1500; LocalRadius 25 world tiles
Pay: FitRejectBelow 0.25; PayMultMin 0.5, PayMultMax 1.5 (mult = 0.5 + fit)
```

- [ ] **Step 3: DefOf and Keyed**

`OS_DefOf.cs`: `MainButtonDef OS_Outsourcing; HistoryEventDef OS_ColonistDiedOnJob, OS_ContractBroken;` in a `DefOf`-marked static class, same pattern as `CR_DefOf`. `Languages/English/Keyed/Outsourcing.xml`: initial strings for the tab (`OS_TabTitle`, `OS_NoConsole`, `OS_OffersHeader`, `OS_DeployedHeader`, `OS_DangerSafe/Risky/Deadly`, `OS_OddsTooltip` with `{MINOR} {SERIOUS} {DEATH} {CONV}` percentages). More keys are added by later tasks in their own steps.

- [ ] **Step 4: Build and commit**

Run: `dotnet build Source/Outsourcing.csproj -c Release` → Build succeeded.
Commit: `Outsourcing: defs, tuning, translations`.

### Task 3: Contract defs (XML) and skill scoring

**Files:**
- Create: `Source/DangerTier.cs`, `Source/ReturnKind.cs`, `Source/ContractDef.cs`
- Create: `Defs/ContractDefs/OutsourcingContracts_Local.xml`, `Defs/ContractDefs/OutsourcingContracts_Distant.xml`
- Modify: `Languages/English/Keyed/Outsourcing.xml` (UI strings only — contract labels/descriptions live in the defs themselves)

**Interfaces:**
- Produces:
  - `enum DangerTier { Safe, Risky, Deadly }`, `enum ReturnKind { Foot, Shuttle, Skip }`
  - `class WeightedSkill { SkillDef skill; float weight; }`, `class HardSkillReq { SkillDef skill; int minLevel; }`, `class ReturnOption { ReturnKind kind; int days; int silverPerPawn; }` (0 cost = free baseline)
  - `class ContractDef : Def { bool distant; int minSlots = 1; int maxSlots = 1; DangerTier danger = DangerTier.Safe; ThingDef payThing = ThingDefOf.Silver; int payPerPawnPerDelivery; int deliveryIntervalDays = 3; List<WeightedSkill> weights; List<HardSkillReq> hardReqs; List<ReturnOption> returns; float Fit(Pawn p); bool HardReqsMet(Pawn p); }` — `Fit` = Σ min(level,12)/12·weight ÷ Σ weight, level 0 if skill missing; defs come from `DefDatabase<ContractDef>` so other mods add contract types with XML alone.

- [ ] **Step 1: The XML schema**

Pinned shape (one def per contract type; `skill` values are vanilla SkillDef defNames: Shooting, Melee, Construction, Mining, Cooking, Plants, Animals, Crafting, Artistic, Medicine, Social, Intellectual). Note: RimWorld 1.7's def loader only resolves short type names for vanilla namespaces, so the node name is namespace-qualified (`<Outsourcing.ContractDef>`), the same convention as Expeditions and Beyond Our Reach:

```xml
<Outsourcing.ContractDef>
  <defName>OS_FleetCrew</defName>
  <label>war fleet crew</label>
  <description>Short flavor sentence shown on the offer card.</description>
  <distant>true</distant>
  <minSlots>3</minSlots>
  <maxSlots>5</maxSlots>
  <danger>Deadly</danger>
  <payThing>Silver</payThing>
  <payPerPawnPerDelivery>900</payPerPawnPerDelivery>
  <deliveryIntervalDays>3</deliveryIntervalDays>
  <weights>
    <li><skill>Shooting</skill><weight>0.6</weight></li>
    <li><skill>Intellectual</skill><weight>0.4</weight></li>
  </weights>
  <hardReqs>
    <li><skill>Shooting</skill><minLevel>6</minLevel></li>
    <li><skill>Intellectual</skill><minLevel>6</minLevel></li>
  </hardReqs>
  <returns>
    <li><kind>Shuttle</kind><days>2</days><silverPerPawn>0</silverPerPawn></li>
    <li><kind>Skip</kind><days>0</days><silverPerPawn>1500</silverPerPawn></li>
  </returns>
</Outsourcing.ContractDef>
```

- [ ] **Step 2: The shipped contract set (initial balance values)**

All local contracts get returns Foot (3 days, 0) + Shuttle (1, 200); all distant get Shuttle (1, 0) + Skip (0, 800), except OS_FleetCrew/OS_CorvetteCaptain with Shuttle (2, 0) + Skip (0, 1500). Pay = per pawn per delivery.

`OutsourcingContracts_Local.xml`:

| defName | slots | weights / hard reqs | danger | pay / interval |
|---|---|---|---|---|
| OS_Shepherds | 1–2 | Animals 1 | Safe | Milk 15 / 3d |
| OS_Haulers | 3–5 | none | Safe | Silver 45 / 3d |
| OS_FarmHands | 3–5 | Plants 1 | Safe | Strawberries 50 / 3d |
| OS_Builders | 1–3 | Construction 1 | Safe | Silver 80 / 4d |
| OS_Miners | 2–4 | Mining 1 | Safe | Steel 40 / 3d |
| OS_FactoryWorkers | 3–6 | Crafting 0.5 | Safe | Silver 55 / 3d |
| OS_Crafters | 1–3 | Crafting 1 | Safe | Silver 90 / 4d |
| OS_Doctors | 1–1 | Medicine 1; Medicine ≥ 8 | Safe | Medicine 8 / 4d |
| OS_Nurses | 2–4 | Medicine 0.6, Social 0.4 | Safe | Silver 60 / 3d |
| OS_Teachers | 1–2 | Social 0.6, Intellectual 0.4 | Safe | Silver 70 / 3d |
| OS_Trainers | 1–2 | Animals 0.5, Melee 0.3, Social 0.2 | Risky | Silver 110 / 3d |
| OS_OfficeWorkers | 2–5 | Intellectual 0.4, Social 0.6 | Safe | Silver 50 / 3d |
| OS_BountyHunters | 1–2 | Shooting 0.6, Melee 0.4; Shooting ≥ 6 | Deadly | Silver 250 / 3d |
| OS_Companions | 1–2 | Social 1 | Safe | Silver 150 / 3d |
| OS_TownGuards | 2–3 | Shooting 1 | Risky | Silver 120 / 3d |

`OutsourcingContracts_Distant.xml`:

| defName | slots | weights / hard reqs | danger | pay / interval |
|---|---|---|---|---|
| OS_OrbitalTechs | 2–4 | Intellectual 0.5, Medicine 0.3, Crafting 0.2 | Risky | Silver 400 / 3d |
| OS_SalvageCrew | 2–4 | Melee 0.5, Crafting 0.5 | Risky | Silver 350 / 4d |
| OS_SpacerArtisans | 1–3 | Crafting 0.6, Intellectual 0.3, Artistic 0.1 | Safe | Silver 300 / 4d |
| OS_FieldMedics | 2–3 | Medicine 1; Medicine ≥ 5 | Risky | Silver 300 / 3d |
| OS_Researchers | 1–3 | Intellectual 1; Intellectual ≥ 8 | Risky | Silver 500 / 4d |
| OS_FleetCrew | 3–5 | Shooting 0.6, Intellectual 0.4; both ≥ 6 | Deadly | Silver 900 / 3d |
| OS_CorvetteCaptain | 1–1 | Intellectual 0.6, Shooting 0.4; both ≥ 8 | Deadly | Silver 1200 / 3d |

- [ ] **Step 3: Implement ContractDef and the Fit formula exactly as specified in Interfaces**

- [ ] **Step 4: Build and commit**

Run: `dotnet build Source/Outsourcing.csproj -c Release` → Build succeeded.
Commit: `Outsourcing: XML contract defs and skill scoring`.

### Task 4: Offers, the GameComponent, and the pool

**Files:**
- Create: `Source/ContractOffer.cs`, `Source/GameComponent_Outsourcing.cs`, `Source/OfferGenerator.cs`

**Interfaces:**
- Consumes: `ContractDef` (via `DefDatabase<ContractDef>`), `Tuning`.
- Produces:
  - `class ContractOffer : IExposable { ContractDef def; Faction employer; int slots; int expireTick; void ExposeData(); }` (employer null = distant; `def` saved with `LookMode.Def`; slots rolled in minSlots..maxSlots).
  - `class GameComponent_Outsourcing : GameComponent` with `static GameComponent_Outsourcing Instance`, `List<ContractOffer> Offers`, `List<Deployment> Deployments` (Deployments type arrives in Task 6 — declare the field now as `List<Deployment>` only after Task 6; until then keep a placeholder empty list to compile, or land the Deployment class in this task as a bare `class Deployment : IExposable { }` stub expanded in Task 6).
  - `static class OfferGenerator { static void TopUp(); }` — brings the pool to `MinOffers` and runs the cadence.
  - `static class OutsourcingUtility { static bool HasUsableConsole(Map map); static List<Faction> LocalEmployerFactions(); static int PayOf(ContractOffer o); static int FitPayMult(Pawn p, ContractDef d); static void ChargeSilver(Map map, int amount) (bool success); static void AffectGoodwill(Faction f, int change, HistoryEventDef reason, GlobalTargetInfo? target); }` (this file lands fully in Task 6+; Task 4 only needs `LocalEmployerFactions`).

- [ ] **Step 1: Local employer pool**

`LocalEmployerFactions()`: visible, humanlike, non-hostile, non-defeated, non-temporary factions with at least one `Settlement` world object within `Tuning.LocalRadius` tiles of any player map tile (`Find.WorldGrid.TraversalDistanceBetween`). Pattern from CommRecruiter's `HireUtility.IsHireFaction`.

- [ ] **Step 2: Offer generation cadence in the GameComponent**

`GameComponentTick` gates on `TickInterval` (CommRecruiter pattern): every tick, if `TicksGame % NewOfferIntervalTicks == 0` and offers < MaxOffers → generate one offer: 50% distant (if `MaxDistantOpen` not reached) else local (pick random eligible faction, random `ContractDef` with `distant == false`); slots rolled uniformly in the def's range; `expireTick = now + OfferExpiryTicks`. Expired offers are dropped silently.

- [ ] **Step 3: ExposeData**

Save offers with `Scribe_Collections.Look(ref offers, "offers", LookMode.Deep)` — inside `ContractOffer.ExposeData`, `def` with `LookMode.Def`, employer with `LookMode.Reference`; PostLoadInit cleanup drops nulls (a def removed by a mod resolves to null and its offers vanish cleanly). Follow CommRecruiter's ExposeData pattern exactly.

- [ ] **Step 4: Build and commit**

Run: `dotnet build Source/Outsourcing.csproj -c Release` → Build succeeded.
Commit: `Outsourcing: offer pool and GameComponent`.

### Task 5: The Outsourcing tab

**Files:**
- Create: `Source/MainTabWindow_Outsourcing.cs`
- Modify: `Languages/English/Keyed/Outsourcing.xml`

**Interfaces:**
- Consumes: `OS_DefOf.OS_Outsourcing`, `GameComponent_Outsourcing.Instance.Offers`.
- Produces: `class MainTabWindow_Outsourcing : MainTabWindow` with `DoWindowContents(Rect)`; a `Deployment` list section reserved (populated in Task 6).

- [ ] **Step 1: Implement the window**

Vanilla `MainTabWindow` subclass. Two sections: Offers (left) and Deployed (right, empty for now). Top of window: if no usable comms console on the current map (`OutsourcingUtility.HasUsableConsole` — any spawned player `Building_CommsConsole` with `CanUseCommsNow`), show `OS_NoConsole` and disable offer actions (Review Focus 4: the gate stops *taking offers* only — the deployed section still renders). Offer row: `def.label` and `def.description` (def-translated by the game), employer label or `OS_DistantEmployer`, danger tier badge, slots, pay thing + amount, expiry, and a per-pawn odds tooltip from the danger constants (`OS_OddsTooltip`).

- [ ] **Step 2: Build and commit**

Run: `dotnet build Source/Outsourcing.csproj -c Release` → Build succeeded. If RimWorld can be launched here: the tab appears with live offers; otherwise verify visually in the Task 11 pass.
Commit: `Outsourcing: main tab with offers`.

### Task 6: Assignment and mothballing

**Files:**
- Create: `Source/Deployment.cs`, `Source/Mothball.cs`, `Source/Dialog_Assign.cs`, `Source/OutsourcingUtility.cs`

**Interfaces:**
- Consumes: `ContractDef.Fit`, `ContractOffer`.
- Produces:
  - `class Deployment : IExposable { Pawn pawn (LookMode.Reference); ContractOffer offer (reference); int startTick, nextDeliveryTick; int noticeUntilTick (0 = none); ReturnKind? pendingReturn; int returnArriveTick; int payDelivered; void ExposeData(); }`
  - `static class Mothball { static bool CanSend(Pawn p); static void Send(Pawn p); static void Receive(Deployment d, Map map); static void RemoveForever(Pawn p); }`
  - `class Dialog_Assign : Window` — opens with an offer; lists free colonists on the current map with fit %, pay preview (per-pawn pay × PayMult, `FitRejectBelow` rows greyed with reason), slot count; confirm creates `Deployment`s.

- [ ] **Step 1: Mothball round-trip**

`CanSend`: free colonist (`IsFreeColonist`), not a prisoner/slave/animal, spawned on a player map, not downed. `Send`: `p.DeSpawn()` (if spawned), defensive caravan removal (`p.GetCaravan()?.RemovePawn(p)`), `Find.WorldPawns.PassToWorld(p)` if not already a world pawn — the pawn keeps faction `Faction.OfPlayer` and all gear. `Receive`: `Find.WorldPawns.RemovePawn(p)`, spawn at `DropCellFinder.TradeDropSpot` (pods/shuttle) or a walk-in edge cell (foot), letter. `RemoveForever`: discard from world (`Find.WorldPawns.RemovePawn(p); p.Destroy()`).

- [ ] **Step 2: Assignment flow**

Confirm in `Dialog_Assign` creates one Deployment per selected pawn (`Mothball.Send` each), fills offer slots; offer stays open (more pawns may be sent until `expireTick`), then appears in the deployed section. `nextDeliveryTick = now + def.deliveryIntervalDays * TicksPerDay`. Add the Keyed strings for the dialog.

- [ ] **Step 3: Build and commit**

Run: `dotnet build Source/Outsourcing.csproj -c Release` → Build succeeded.
Commit: `Outsourcing: assignment and mothballing`.

### Task 7: Pay deliveries

**Files:**
- Modify: `Source/GameComponent_Outsourcing.cs`
- Create: `Source/Deliveries.cs`

**Interfaces:**
- Consumes: `Deployment.nextDeliveryTick`, `ContractDef.payThing/payPerPawnPerDelivery`.
- Produces: `static class Deliveries { static void DeliverDue(List<Deployment> group); }` — deliveries are per-offer: all that offer's deployments deliver together.

- [ ] **Step 1: Deliver due shipments**

When `now >= nextDeliveryTick` for a group: total pay = Σ per-pawn `payPerPawnPerDelivery × PayMult(pawn)`, paid in the def's `payThing` (stacks like CommRecruiter's `DropSilver`). Arrival: distant employer or spacer-tech local → drop pod at trade drop spot; industrial-or-lower local → a generated courier pawn of the employer faction walks in from the map edge, drops the goods near the colony (`GenPlace.TryPlaceThing`), and leaves (`LordJob_ExitMapBest`, CommRecruiter's Revert pattern). Map choice: the offer's origin map if valid, else `Find.AnyPlayerHomeMap`; none → leave `nextDeliveryTick` unchanged and retry next tick (Review Focus 5). Letter for each delivery (`OS_DeliveryLabel/Text`). Set `nextDeliveryTick += interval`, `payDelivered += amount`.

- [ ] **Step 2: Build and commit**

Run: `dotnet build Source/Outsourcing.csproj -c Release` → Build succeeded.
Commit: `Outsourcing: pay deliveries`.

### Task 8: Danger events

**Files:**
- Modify: `Source/GameComponent_Outsourcing.cs`
- Create: `Source/DangerEvents.cs`

**Interfaces:**
- Consumes: `Deployment`, danger odds from `Tuning`.
- Produces: `static class DangerEvents { static void TickDanger(Deployment d); static void EmployerGone(List<Deployment> group); }`

- [ ] **Step 1: Daily rolls per deployment**

Once per day per deployment (track `lastDangerDay` in Deployment): roll against the def's danger-tier odds —
- **Minor injury**: apply a random minor injury hediff to the world pawn immediately (`HealthUtility` random injury; scars ride home silently).
- **Serious injury**: apply 2–4 major injuries, end the contract: letter (`OS_SeriousInjuryLetter`), pawn starts the def's *baseline* (free) return (reuse Task 9's return scheduling), pay stops.
- **Death**: `Mothball.RemoveForever`, letter; local employer → `AffectGoodwill(employer, -DeathGoodwillHit, OS_ColonistDiedOnJob, pawn)`.
- **Conversion** (very low, shown in odds): `Mothball.RemoveForever` (distant) or leave as that faction's world pawn (local: `SetFaction(employer)` then keep), letter with optional parting gift (a small stack of the pay thing in the next delivery, `OS_ConversionGift` line).

- [ ] **Step 2: Employer pass**

Per active offer: employer hostile or defeated → all its deployments end, pawns recalled on the free baseline return with a letter (`OS_EmployerHostile/Defeated`), goodwill untouched (Review Focus 2). Deployments whose pawn died or was converted are removed from lists.

- [ ] **Step 3: Build and commit**

Run: `dotnet build Source/Outsourcing.csproj -c Release` → Build succeeded.
Commit: `Outsourcing: danger events and employer checks`.

### Task 9: Break, notice, and recall

**Files:**
- Modify: `Source/GameComponent_Outsourcing.cs`, `Source/MainTabWindow_Outsourcing.cs`
- Create: `Source/Dialog_Recall.cs`, `Source/Recall.cs`

**Interfaces:**
- Consumes: `ReturnOption`s, `OutsourcingUtility.ChargeSilver`, `Mothball.Receive`.
- Produces: `class Dialog_Recall : Window` (per deployment); `static class Recall { static void ScheduleReturn(Deployment d, ReturnKind kind, bool free); static int FeeFor(Deployment d); static void TickReturns(); }`

- [ ] **Step 1: The recall dialog**

Two choices for the penalty: **notice** (free, `noticeUntilTick = now + NoticeTicks`, pay continues) or **fee** (`FeeFor` = `BreakFeeDaysOfPay` × per-pawn pay, silver from beacon range via `ChargeSilver`; button disabled with shortfall if unaffordable — Review Focus 3). Then the return menu: the def's `ReturnOption`s, paid ones charging `silverPerPawn × remaining pawns`; baseline free when contract-ended-by-events. Confirm → `ScheduleReturn` sets `pendingReturn` + `returnArriveTick` (now + option days × TicksPerDay; skip = now). Local break also costs `BreakGoodwillHit` goodwill with reason `OS_ContractBroken`.

- [ ] **Step 2: Arrivals**

`TickReturns` (in the component's interval tick): when due, `Mothball.Receive` at the origin map (fallback `Find.AnyPlayerHomeMap`, else hold — Review Focus 5), letter (`OS_ReturnedLetter`), deployment removed, offer slot freed.

- [ ] **Step 3: Build and commit**

Run: `dotnet build Source/Outsourcing.csproj -c Release` → Build succeeded.
Commit: `Outsourcing: break, notice, and recall`.

### Task 10: Debug actions

**Files:**
- Create: `Source/DebugActions.cs`
- Modify: `Languages/English/Keyed/Outsourcing.xml`

**Interfaces:**
- Consumes: everything above (LudeonTK `[DebugAction]` pattern from CommRecruiter's DebugActions.cs).

- [ ] **Step 1: Add debug actions**

Category "Outsourcing": Reroll offers; Force delivery due now; Force minor/serious injury, death, conversion (on a random or picked deployment); Skip notice to now; Finish returns now; Log offers and deployments.

- [ ] **Step 2: Build and commit**

Run: `dotnet build Source/Outsourcing.csproj -c Release` → Build succeeded.
Commit: `Outsourcing: debug actions`.

### Task 11: In-game verification and final polish

**Files:**
- Modify: `openspec/changes/add-outsourcing/tasks.md` (check boxes), `README.md` if anything drifted.

- [ ] **Step 1: Run the full scenario pass in-game**

With the mod loaded alone (Comm Recruiter absent), using debug actions to compress time: tab + comms-console gate (no console / unpowered console); take a local and a distant contract; scoring rejects a poor fit; deliveries arrive (pod + courier-walk variants); minor injuries on return; serious injury mid-contract; death (goodwill drop, letter); conversion; break by notice and by fee; foot/shuttle/skip returns; recall with unaffordable fee disabled; employer turns hostile mid-contract; save/load mid-contract with active deployments (Review Focus 1); colony with all colonists caravanning at delivery time (Review Focus 5); a contract type added as a standalone XML def (no code) appears in the pool and works end-to-end. Where launching RimWorld in-session is not possible, hand this checklist to the user to run and fix everything reported before checking the box.

- [ ] **Step 2: Update openspec tasks and commit**

Mark `openspec/changes/add-outsourcing/tasks.md` complete for what passed. Commit: `Outsourcing: verified scenarios`.

---

## Self-review notes

- Spec coverage: XML-extensible contract defs (T3), tab (T2, T5), pools local/distant (T3, T4), skill profiles + slots (T3, T6), indefinite contracts + expiry-only-for-new-assignments (T4), periodic deliveries per-contract pay form (T3, T7), danger tiers + open odds (T2, T5, T8), mothballing + gear + eligibility (T6), minor/serious injury split (T8), death (T8), low conversion (T8), goodwill diplomacy (T8, T9), break fee-or-notice (T9), per-contract return menus (T3, T9), comms-console gate (T5), standalone (T1). No gaps.
- The plan pins names, signatures, and the full tuning table; bodies are left to the implementer except where the algorithm *is* the decision (Fit formula, odds table, the XML def schema and shipped contract set).
- Types are consistent across tasks: `ContractOffer/Deployment/ReturnKind/DangerTier` are each defined once (Task 4 Deployment stub noted explicitly).

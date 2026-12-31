# Change: Send colonists on outsourced work contracts through the Outsourcing tab

## Why
Vanilla gives surplus colonists nothing to do but eat. Outsourcing puts them on the world's job market: they leave, keep earning, and come back with silver, goods, scars - or not at all. It pairs with Comm Recruiter (pawns flow both directions) without requiring it.

## What Changes
- New "Outsourcing" main tab (vanilla `MainButtonDef`) listing rotating job offers. Taking offers requires a usable comms console.
- Offers come from two pools: **local** contracts from real settlements and factions near the player on the world map (diplomatic weight: deaths cost goodwill, hostile/defeated employers end contracts), and **distant** fictional off-world employers (war fleets, spacer cities, orbital stations) with no diplomatic ties.
- Contract types are XML `ContractDef`s: skill weights, hard requirements, slots, danger tier (safe/risky/deadly), pay thing + per-pawn amount, delivery interval, and a per-contract return menu (foot/shuttle/skip with days and cost). 22 types ship; more can be added with XML alone.
- Assignment scores each colonist against the contract's profile: poor fits are rejected, pay scales with fit (50%-150%).
- Deployed colonists are mothballed as off-screen world pawns with their gear: no needs, no mood, no rescue. Only free colonists are eligible.
- Employers deliver pay every few days: caravans (courier walk-in) or drop pods, in the contract's currency (silver, steel, milk, medicine...).
- Danger odds are shown upfront per tier. Per day per pawn: minor injuries (silent, ride home), serious injuries (contract ends, shipped home wounded), death (letter; local: goodwill), and a very low conversion chance (the pawn stays out there forever, with a letter).
- Breaking a contract any time: silver fee or notice period, then a return method from the contract's menu. Local breaks also cost a little goodwill.
- Returns arrive at the home map: walk-in (foot), drop pod (shuttle), instant (skip).

## Impact
- New capabilities: outsourcing-tab, contract-offers, deployment, pay-deliveries, danger-events, recall.
- One auto-registered `GameComponent` holds all state; saves store offers and deployments. A contract def removed by a mod cleans up on load.
- No Harmony, no XML patches, no dependencies.

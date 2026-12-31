# recall

## ADDED Requirements

### Breaking
- A contract SHALL be breakable at any time. The player SHALL choose the penalty: a silver fee (10 days of the pawn's pay, from orbital trade beacon range; disabled with shortfall shown if unaffordable) or a free notice period of 5 days during which pay continues.
- Breaking a local contract SHALL also cost 3 goodwill with the employer (reason `OS_ContractBroken`).

### Return methods
- Returns SHALL use the contract def's return menu: one free baseline plus paid upgrades, each with days and per-pawn silver cost (paid up front from beacon range; disabled with shortfall if unaffordable).
- A fleet-style contract's baseline SHALL be its shuttle; a local farm job's baseline SHALL be walking; skip SHALL be unavailable where the def omits it.

### Arrival
- Foot returns SHALL arrive as walk-ins, shuttle/skip as drop pods (skip is instant).
- Returns SHALL go to the origin map or `Find.AnyPlayerHomeMap`; with no player map they SHALL wait.
- A returned pawn SHALL arrive with its gear and accumulated injuries; the deployment ends and the offer slot is freed.

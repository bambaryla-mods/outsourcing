# deployment

## ADDED Requirements

### Mothballing
- An assigned colonist SHALL be removed from the game as an active pawn and held as a vanilla off-screen world pawn by the `GameComponent`, keeping faction, gear, traits, body and relationships intact.
- Mothballed pawns SHALL have no mood, needs, food or visibility, and SHALL NOT be rescuable, visitable or interceptable.
- Mothballed pawns SHALL return with whatever they wear and carry.
- The tab SHALL show each deployment: contract, employer, pay to date, time away and danger.

### Persistence
- Deployments and offers SHALL persist in the save (pawn and def by reference) and restore on load without null crashes.
- Deployments whose pawn died, was removed, or whose contract def vanished SHALL be dropped cleanly on load.

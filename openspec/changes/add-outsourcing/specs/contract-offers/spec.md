# contract-offers

## ADDED Requirements

### Pools
- Offers SHALL come from two pools: **local** offers tied to a real non-hostile, non-defeated, visible humanlike faction with a settlement within 25 world tiles of a player map, and **distant** offers with no faction and no diplomatic consequences.
- The pool SHALL hold 4-6 open offers, gain one every 2 days while below the cap, at most 2 distant offers open at once, and untaken offers SHALL expire after 10 days.

### Offers
- An offer SHALL roll its slot count uniformly within the contract def's min/max slots.
- Offers MAY be taken partially; slots remain fillable until the offer expires even while some pawns serve it.
- Serving contracts SHALL NOT expire; expiry only stops new assignments.

### Assignment
- Only free colonists (not prisoners, slaves, or animals) on player maps SHALL be eligible.
- Each colonist SHALL be scored against the contract's weighted skills (fit 0-1, level capped at 12); colonists below fit 0.25 or failing a hard requirement SHALL be rejected.
- Pay SHALL scale with fit: multiplier 0.5 + fit (50%-150%).

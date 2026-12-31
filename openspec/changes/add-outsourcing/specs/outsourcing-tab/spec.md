# outsourcing-tab

## ADDED Requirements

### Tab
- The mod SHALL add an "Outsourcing" main tab via a vanilla `MainButtonDef` (defName `OS_Outsourcing`, window `Outsourcing.MainTabWindow_Outsourcing`).
- The tab SHALL show open offers and deployed colonists.
- The tab SHALL require a usable (spawned, powered, player-owned) comms console on the current map to take offers; without one it SHALL show a gate message, and deployed colonists SHALL continue to tick (deliveries, events, returns) regardless of the gate.
- The tab SHALL display each offer's contract label/description (def-translated), employer, danger tier, slots, pay form and expiry.
- Each offer and deployment SHALL expose the concrete per-day odds (injury, serious injury, death, conversion) in a tooltip; the odds SHALL NOT be hidden.

### Extension
- Contract types SHALL be XML `ContractDef`s loadable by any mod without code changes, with fields for slots, danger, pay thing/amount/interval, skill weights, hard skill requirements and return options.
- A `ContractDef` removed by a mod SHALL clean up gracefully on load (its offers vanish, saves stay valid).

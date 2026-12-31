# pay-deliveries

## ADDED Requirements

### Deliveries
- Pay SHALL arrive as periodic deliveries, one per contract per interval (per def, 3-5 days), as a single shipment for all pawns serving it.
- Total pay SHALL be the sum of each pawn's per-delivery amount times its fit multiplier.
- Distant employers and spacer-tech local employers SHALL deliver by drop pod; lower-tech local employers SHALL send a courier that walks in, drops the goods and leaves.
- Deliveries SHALL go to the origin map or `Find.AnyPlayerHomeMap`; with no player map, delivery SHALL wait and retry.
- Each delivery SHALL be announced by a letter and counted in the deployment's pay-to-date.

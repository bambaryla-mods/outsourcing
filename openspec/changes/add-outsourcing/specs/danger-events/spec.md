# danger-events

## ADDED Requirements

### Daily rolls
- Each deployed pawn SHALL roll once per day against its contract's danger tier, with the odds shown in the UI: Safe (minor 0.0015 / serious 0.0008 / death 0.0002 / conversion 0.00005), Risky (0.006 / 0.003 / 0.001 / 0.0001), Deadly (0.015 / 0.008 / 0.0035 / 0.0002).
- **Minor injury**: a minor injury hediff SHALL be applied silently; it rides home on return.
- **Serious injury**: 2-4 major injuries SHALL be applied, the contract SHALL end, a letter SHALL arrive, and the pawn SHALL be shipped home on the contract's free baseline return; pay stops.
- **Death**: the pawn SHALL be removed forever, a letter SHALL arrive; for a local employer, goodwill SHALL drop by 15.
- **Conversion** (very low): a letter SHALL announce the pawn is never coming back; local converts join the employer faction as world pawns, distant converts are discarded. A parting gift MAY ride the next delivery.

### Employer pass
- A local employer turning hostile or defeated SHALL end all its contracts: pawns recalled free on the baseline return with a letter, goodwill untouched.

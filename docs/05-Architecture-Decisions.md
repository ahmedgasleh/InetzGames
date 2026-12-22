# Architecture Decisions

This records baseline constraints and agreed direction for future work. It
does not claim that the corresponding architecture has already been
implemented. An explicitly approved milestone is required before changing
scope or introducing implementation.

## DEC-001 - Keep .NET 10 target frameworks

**Status:** Accepted for the baseline  
**Decision:** Preserve existing .NET 10 target frameworks unless an upgrade is
explicitly approved.  
**Context:** All twelve projects target .NET 10; the MAUI project defines
Android, iOS, Mac Catalyst, and Windows targets. SDK selection is not pinned
because `global.json` is absent. See [Baseline Verification](04-Baseline-Verification.md).

## DEC-002 - Keep game engines independent

**Status:** Accepted direction; implemented for the Sha gameplay engine
**Decision:** Game engines must remain independent of MAUI, persistence, and
networking. Keep platform presentation, transport, and storage outside game
rules.  
**Context:** The Sha library contains topology, immutable game-state data
models, placement and movement transitions, capture execution, and
pending-capture state. It has no dependency on MAUI, persistence, networking,
or other platform services. The Sha test project and mobile presentation
project reference the Sha library; the mobile layer reads immutable board
snapshots and static topology without adding presentation dependencies to the
engine.

## DEC-003 - Reuse the same engine for local and server play

**Status:** Accepted direction; not yet implemented  
**Decision:** Mobile single-player and server-authoritative multiplayer must
reuse the same game engine. The server must remain authoritative for
multiplayer state and outcomes.  
**Context:** This is a future design constraint; multiplayer is not
implemented.

## DEC-004 - Confirm game rules before implementation

**Status:** Supplied specification documented; approved placement, movement,
capture, and confirmed losing-condition subsets implemented; some
requirements remain open
**Decision:** Do not implement assumed rules. Implement only documented,
explicitly approved behavior and keep unresolved requirements open.
**Context:** The supplied initial Sha rules, board definition, and test
scenarios are recorded in [Sha Game Rules](06-Sha-Game-Rules.md),
[Sha Board Definition](07-Sha-Board-Definition.md), and
[Sha Test Scenarios](08-Sha-Test-Scenarios.md). Placement, movement, capture,
and the two confirmed losing conditions are implemented only within approved
milestones. Draws, blocked movement with more than three pieces, and other
unresolved rules remain undecided. This does not claim independent
verification of traditional rules.

## DEC-005 - Require Somali and English localization

**Status:** Implemented in the mobile app; Somali text remains provisional
**Decision:** Support Somali (`so`) and English (`en`). Do not hardcode
user-facing strings when implementing localized features.  
**Context:** The mobile app supports English (`en`) and Somali (`so`) through
an application-wide language selector, local Preferences, device-language
resolution, and English fallback. The home/settings UI uses shared
`AppResources` files; Sha preview and gameplay use their existing feature
resources. Somali wording awaits native-speaker review. Other product
surfaces, including the backend, are not part of this MAUI localization
milestone.

## DEC-006 - Keep financial authority on the server

**Status:** Accepted constraint for any future wallet/payment scope  
**Decision:** Wallet balances and payment verification must be
server-authoritative.  
**Context:** No wallet or payment capability is implemented or authorized by
this baseline.

## DEC-007 - Test game behavior automatically

**Status:** Accepted requirement; satisfied for implemented Sha behavior
**Decision:** Validate implemented game logic with automated unit tests.  
**Context:** The Sha test project covers static topology, data-model
invariants, placement, movement, formation detection, capture execution,
capture-turn behavior, confirmed losing conditions, and unresolved-state
diagnostics.
The other three test projects still have one empty template test each; those
passes are not behavior coverage.

## DEC-008 - Do not pin SDK without approval in this step

**Status:** Deferred recommendation  
**Decision:** Recommend agreeing on a repository SDK baseline and intentional
roll-forward policy; do not introduce `global.json` in this documentation
step.  
**Context:** The machine has .NET SDKs 6.0.428, 8.0.415, 9.0.313, 10.0.203,
and 11.0.101 installed and currently selects 11.0.101. See
[Baseline Verification](04-Baseline-Verification.md).

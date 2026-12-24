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
milestones. Draws, repetition and other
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

## DEC-009 - Start a Sha rematch with the confirmed previous winner

**Status:** Implemented in the local mobile game lifecycle

**Decision:** When a completed game has an engine-confirmed winner, that
player starts the next game. An active or unresolved game has no winner for
this purpose; abandoning it requires confirmation and a fresh explicit
starting-player selection.

**Context:** The application reads `Outcome.Winner` from the immutable
completed engine state and passes that player identity to
`ShaGameState.CreateNew`. It does not infer a winner from piece counts,
diagnostics, or an unfinished game. The game engine remains responsible for
game outcomes; the mobile layer handles rematch flow.

## Step 05A local game lifecycle

The local gameplay page preserves the completed engine snapshot, board,
counts, outcome reason, and normal application navigation. Its Play Again
action creates a fresh state using only the completed outcome's confirmed
winner. A confirmed restart during active or diagnostically unresolved play
abandons the state and returns to explicit starter selection; cancellation
does not mutate the game. There is no game-history persistence or automatic
resignation.

Language changes continue to refresh presentation resources without
recreating active or completed game state. See
[Sha Mobile Board Preview](10-Sha-Mobile-Board.md) and the
[offline prototype verification guide](12-Sha-Offline-Prototype-Verification.md)
for behavior and manual checks.

## DEC-010 - Separate Sha action selection from execution

Step 07A keeps a seeded selector beside the engine so future hosts can
reuse the same action types and legal queries. The engine alone validates
and executes proposals. A failed selection leaves the snapshot with the
caller. A session can inspect engine diagnostics without interpreting an
empty list as permission to pass. Simulation limits belong to tests only.
See [Sha Computer Opponent](14-Sha-Computer-Opponent.md).

## DEC-011 - Bound strategic evaluation to one turn and a disruption check

Rank engine-generated snapshots and include the best legal earned capture
in a movement score. Keep the existing single-action contract so the caller
can revalidate each proposal. Only recurring patterns trigger an immediate
reply check. There is no recursive search. Prefer continued play over an
unresolved diagnostic when possible. This policy avoids rewarding a block
as a tactical success and leaves the traditional ruling open. Equal scores
retain engine order to make simulations reproducible.

## DEC-012 - Isolate Jare Oodan discovery from gameplay

Preserve the Step 07B benchmark, weights and engine authority. Use the
test assembly to vary one policy phase at a time and to examine alternative
seats after recording a diagnostic. Keep the original snapshot unchanged.
An opening in a hypothetical branch cannot settle consent, concession or
an actual result. The [analysis](15-Sha-Blocked-Game-Analysis.md) records
proposals for review. Cultural responses cannot signal rule decisions.

## DEC-013 - Implement Option A through explicit engine actions

The owner approved [Step 07C-2](17-Sha-Jare-Oodan-and-Concession.md).
Keep the decision with the blocked seat until a request or voluntary
concession. An opening needs no acceptance. Preserve the existing movement
and capture phases with an immutable turn context. Retain all legal capture
targets. Successful restoration is a computer preference pending a separate
decision on mandatory filtering. DEC-012 still applies to unapproved policies.

## DEC-014 - Keep corner-aware play selectable independently

Retain Strategic and its weights as a stable reference. The separate
CornerAware implementation shares action ranking and terminal handling.
Its immutable weights can disable individual positional features or the
single initial-capture reply evaluation. Corners, balance and resilient
formations are preferences. They grant no additional actions or restricted
targets. Use paired legal openings to compare policies before assigning any
future difficulty label. See [benchmark results](14-Sha-Computer-Opponent.md#step-07c-3a-corner-aware-policy).

## DEC-015 - Search engine transitions within bounded iterations

Use the engine's current seat to maximize or minimize. Keep earned captures
inside the turn, including during openings. Bound hypothetical transitions
across iterations, preserve only complete results and fall back to the first
validated proposal. Only confirmed terminal results receive extreme scores.
Path repetition has no effect on game rules. Keep the existing policies
independent of [search configuration and difficulty labels](18-Sha-Advanced-Search-and-Difficulty.md).

## DEC-016 - Confirm the conceding seat on shared devices

Either human may concede after placement. Ask who is acting and name the
winner before submission. Reject stale confirmations by state identity.
Only the engine grants an opening or determines a result. Link the portable
ViewModel and resources into Sha tests, keeping MAUI colors in a partial class.
See [Step 07D-1](19-Sha-Jare-Oodan-Mobile-Integration.md).

## DEC-017 - Serialize offline computer proposals

Use one opponent per game. Serialize selection even if a cancelled worker
returns late. Only the UI context can submit a proposal against the same
session, state and seat. See the [session lifecycle](20-Sha-Offline-Computer-Gameplay.md).

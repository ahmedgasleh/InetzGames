# Sha Board Definition

## Step 03A implementation

The static topology is implemented in the pure .NET 10
`INetz.Games.Sha` library under `INetz.Games.Sha.Board`. It does not depend on
MAUI, ASP.NET Core, persistence, networking, or other platform services.

`ShaPosition` uses zero-based indexes: row 0 is row 1 at the top, and column 0
is column A at the left. `ShaPosition.Parse` and `TryParse` convert
human-readable coordinates A1-G7; parsing is case-insensitive. D4 is a valid
grid coordinate, but is not playable. A default `ShaPosition` is invalid.

Public static board APIs:

- `ShaBoardDefinition.RowCount`, `ColumnCount`, `GridPositionCount`,
  `PlayablePositionCount`, and `NonPlayablePositionCount`.
- `ShaBoardDefinition.PlayablePositions` exposes playable positions in
  row-major order; `IsPlayable` returns false for invalid/default positions.
- `ShaBoardConnectivity.Connections` exposes each undirected connection once,
  with row-major endpoint order. `GetNeighbors` returns row-major neighbors;
  `AreConnected` checks direct connectivity. `GetNeighbors` rejects
  invalid/non-playable positions, while `AreConnected` returns false.
- `ShaFormation.All` exposes the formation catalogue in specification order;
  each formation's `Positions` are in canonical row-major order.
  `ShaFormation.GetContaining` returns formations for a playable position.

Collections are read-only wrappers over private arrays; callers cannot mutate
the board mask, connections, neighbors, catalogue, or formation positions.
Formation values are canonical and value-comparable. The test project
references `INetz.Games.Sha`; no other project references or external
dependencies were added.

Validation completed for Step 03A:

- Sha library Debug build succeeded with 0 warnings and 0 errors.
- Sha topology tests: 59 passed, 0 failed, 0 skipped.
- Full Debug solution build succeeded with 0 warnings and 0 errors.
- Full solution tests: 62 passed, 0 failed, 0 skipped. The three non-Sha test
  projects still contain empty template tests.

## Step 03B game-state data models

The Sha library now also represents game data without executing gameplay:

- `ShaPlayerId` defines exactly `PlayerOne` and `PlayerTwo`; `Opponent` maps
  between them and rejects unsupported enum values. Player IDs are independent
  of accounts and presentation.
- `ShaBoardState` is an immutable occupancy snapshot over playable positions.
  Construction copies occupancy input, rejects non-playable or duplicate
  occupancy, and exposes safe occupant, piece-count, occupied-position, and
  empty-position queries through read-only collections.
- `ShaPlayer` stores the unplaced and captured counts. On-board pieces are
  derived, not duplicated. Each player satisfies
  `unplaced + on board + captured = 12`; `ShaGameState` checks the derived
  on-board count against occupancy.
- `ShaGamePhase` represents placement, initial capture, normal movement,
  pending capture, and completed. The model checks that a pending capture has
  a current player and that the completed phase matches the outcome, but
  implements no transitions.
- `ShaInitialCaptureEntitlement` records placement formation status,
  first-formation ownership, whether an entitlement was granted, whether it
  came from fallback, and whether it was used. These recorded facts are
  independent of current board formations; the model does not grant or consume
  entitlements.
- `ShaGameState` holds the immutable board and both player states, starting
  and current players, phase, entitlement records, optional pending-capture
  player, and outcome. It checks piece-count and representation consistency.
  `CreateNew(startingPlayer)` requires an explicit supported player and
  creates an empty placement-phase game. No first-game selection or
  previous-winner policy is introduced.
- `ShaGameOutcome` represents ongoing or completed status, winner, loser, and
  one of the confirmed outcome reasons. It does not determine when a game ends.
- `ShaPlacementAction`, `ShaMovementAction`, and `ShaCaptureAction` represent
  requested input. They validate player IDs and grid-coordinate structure,
  not playability, connectivity, occupancy, turn order, or capture eligibility.

All model properties are read-only. Source collections are copied and exposed
through read-only wrappers. Step 03B does not implement placement or movement
execution, capture execution, formation completion, turn switching, automatic
phase changes, or outcome evaluation.

Step 03B validation:

- Sha topology and data-model tests: 107 passed, 0 failed, 0 skipped.
- Sha library Debug build succeeded with 0 warnings and 0 errors.
- Full solution Debug build succeeded with 0 warnings and 0 errors; Android,
  iOS, Mac Catalyst, and Windows MAUI targets built.
- Full solution tests: 110 passed, 0 failed, 0 skipped. The three
  non-Sha test projects each contain one empty template test.

The unresolved rule questions remain as listed in
[Sha Game Rules](06-Sha-Game-Rules.md); this data-model milestone does not
resolve or implement them.

## Step 03C placement and initial-capture entitlement

The approved placement phase is implemented in the pure .NET Sha library.
`ShaGameEngine.PlacePiece` applies a `ShaPlacementAction` to an immutable
`ShaGameState` and returns a `ShaActionResult`. Success exposes the new
snapshot; rejection exposes the original snapshot unchanged and a
`ShaActionError` code. Error codes are machine-readable identifiers rather
than user-facing messages and can be mapped to Somali and English resources.

Placement validation is deterministic: completed game, wrong phase, wrong
player, no pieces remaining, invalid or non-playable position, then occupied
position. Valid actions add one piece, reduce that player's unplaced count,
preserve piece conservation, and alternate the current player until placement
is complete. `GetLegalPlacementPositions` returns empty playable coordinates
in row-major order only while the current player can place.

`ShaFormationEvaluator.GetCompletedFormations` is a pure query over a board
snapshot. The engine evaluates only formations containing the newly placed
coordinate, so unrelated existing formations do not newly qualify a player.
Multiple formations completed in one placement still grant that player only
one initial entitlement. The grant and the first player to form are recorded
independently of later board occupancy.

After the 24th legal placement, the engine transitions to `InitialCapture`.
When one or both players formed, `CurrentPlayer` is the first player entitled
to capture. If neither formed, the non-starting player receives the fallback
entitlement and becomes current; with 24 alternating placements, this is the
player who placed second. Both players have 12 pieces on the board, no pieces
have been captured, and no further placement is available.

Placement failures include `IncorrectGamePhase`, `WrongPlayer`,
`InvalidOrNonPlayablePosition`, `OccupiedPosition`,
`NoPiecesRemainingToPlace`, and `GameCompleted`. `ShaActionResult.State` is
always present, and `Error` is null only on success. A default
`ShaPosition` cannot be placed in a `ShaPlacementAction` because the action
constructor rejects invalid grid coordinates; non-playable valid coordinates
such as D4 are rejected by the engine.

This step does not execute initial captures, consume entitlements, transition
to normal movement, implement normal movement or movement captures, or
evaluate wins and draws. Formation destruction during placement is not
possible through this engine because placement does not remove pieces; the
entitlement model nevertheless remains independent of current formation
occupancy.

Step 03C validation:

- Sha library Debug build succeeded with 0 warnings and 0 errors.
- Sha topology, model, formation-evaluator, and placement tests: 149 passed,
  0 failed, 0 skipped.
- Full solution Debug build succeeded with 0 warnings and 0 errors, including
  Android, iOS, Mac Catalyst, and Windows MAUI targets.
- Full solution tests: 152 passed, 0 failed, 0 skipped. The three
  non-Sha test projects each contain one empty template test.

## Step 03D movement and pending-capture transitions

`ShaGameEngine.MovePiece` validates and executes one move in the normal
movement phase. It requires the current player to own a piece on a playable
source, an empty playable destination, and one direct connection in
`ShaBoardConnectivity`. It rejects same-position moves, disconnected moves,
jumps, and moves while capture is pending. Rejected actions return the
unchanged state and a machine-readable `ShaActionError`.

The stable movement errors are `CapturePending`, `EmptySourcePosition`,
`SourcePieceNotOwnedByActingPlayer`, `SamePosition`, and
`PositionsNotDirectlyConnected`, in addition to the existing
`GameCompleted`, `IncorrectGamePhase`, `WrongPlayer`,
`InvalidOrNonPlayablePosition`, and `OccupiedPosition` errors. `OccupiedPosition`
also applies to a movement destination.

On success, the source is cleared and the destination occupied in a new
immutable board snapshot. Player allocations, captured counts, initial
capture history, starting player, and outcome remain unchanged. The engine
compares the acting player's completed formation set before and after the
move using `ShaFormation` value equality:

- A formation present only after the move, including a restored formation,
  creates a pending capture for the acting player. The phase becomes
  `PendingCapture`; the current and pending-capture player remain the actor.
- An unchanged formation, a broken formation, or an opponent's formation
  does not create a pending capture. The phase remains `NormalMovement` and
  the turn passes to the opponent.
- No capture is removed or executed, no entitlement is consumed, and no
  automatic outcome is evaluated.

`GetLegalMovementActions` returns all currently available actions for the
current player; `GetLegalMovementDestinations` returns directly connected,
empty destinations for a selected piece owned by that player. Both return
deterministic read-only results and return no actions outside normal movement
or while a capture is pending. A blocked player receives an empty result;
the engine does not skip the turn or decide an outcome.

### Simultaneous formation analysis

All 32 unique connections were examined in both directions (64 legal
directed moves). Every destination belongs to exactly two formations, and
for every directed connection the source belongs to at least one of those
two formations. Since movement vacates the source and only adds occupancy at
the destination, any formation containing the source is broken or incomplete
after the move. Therefore, at most one new formation can be completed by any
single legal movement on the approved topology. This result is covered by an
exhaustive topology test. The traditional multiple-capture question remains
documented as unresolved, but no multiple-capture entitlement behavior is
needed for the current topology.

The recurring D5-D6-D5 example is tested using invariant-valid snapshots for
the pending-capture and later normal-movement turns. Those snapshots model
the intervening capture and opponent turn; capture execution itself is not
implemented. A pending capture prevents the acting player from moving again
until that capture is resolved.

The movement API does not transition from initial-capture resolution into
normal movement because initial capture execution is outside this milestone.
No blocked-player turn skipping, win/loss, or draw behavior is implemented.

Step 03D validation: the Sha library Debug build succeeded with zero warnings
or errors; the Sha test project passed 187 tests with zero failures or skips.
The full solution Debug build succeeded with zero warnings or errors, and the
solution test run passed 190 tests with zero failures or skips (187 Sha tests
and one empty template test in each of the other three test projects).

## Step 03E capture execution and turn management

`ShaGameEngine.CapturePiece` executes one capture in `InitialCapture` or
`PendingCapture`. Capture validation checks game completion, phase, current
player, initial entitlement or pending-capture ownership, target playability,
target availability, and opponent ownership. Rejected actions return the
unchanged state with a stable `ShaActionError`.

The capture-specific errors are `NoCaptureEntitlement`,
`EmptyCapturePosition`, `CaptureTargetNotOpponent`, and
`NoAvailableCaptureTarget`. Existing errors continue to report completed
games, wrong players, incorrect phases, and invalid or non-playable
coordinates. A target that belongs to an existing opponent formation is
legal; no protection, adjacency, distance, or alternate-target rule is
imposed.

On success, the selected opposing piece is removed from a new immutable board
snapshot and the captured-piece count of that piece's owner increases by one.
The capturing player's counts do not change. Both players continue to satisfy
`unplaced + on board + captured = 12`, and the original snapshot is
unchanged. No automatic outcome is evaluated, even if a player falls below
three pieces.

For initial captures, the actor's `ShaInitialCaptureEntitlement` is replaced
with a consumed record while retaining placement formation, first-formation,
and fallback history. If the opponent has an unused initial entitlement,
they become current and `InitialCapture` continues. Otherwise, the game
enters `NormalMovement` with the opponent current. The approved sequences are:

- Both qualify: first-to-form captures, the other captures, and the first
  player to form gets the first normal movement turn.
- Only one qualifies: that player captures; the opponent gets the first
  normal movement turn.
- Neither qualifies: the non-starting (second-placing) player uses the
  fallback capture; the starting player gets the first movement turn.

These transition orders are approved for prototype development, subject to
expert and real-player validation. No additional capture is granted from a
formation remaining on the board, and a consumed initial entitlement cannot
be reused.

For a normal pending capture, the pending capture is cleared, exactly one
opposing piece is removed, and the opponent becomes current in
`NormalMovement`. The capturing player receives no extra movement or capture
turn. A later newly completed or restored formation may establish another
pending capture after that player's next normal movement.

`ShaGameEngine.GetLegalCapturePositions` returns opposing occupied positions
accepted by the same validation used for capture execution, in deterministic
row-major order through a read-only collection. It includes pieces in
formations, excludes the current player's pieces, and returns no targets
outside an eligible capture phase. If the opponent has no pieces, it returns
an empty collection; attempting capture returns `NoAvailableCaptureTarget`
without skipping the turn or changing the phase. This no-target case has no
approved resolution and remains an unresolved gameplay condition.

The recurring-formation integration tests play a complete alternating
placement sequence, execute both initial captures, and then use legal
movement and capture actions to exercise D5-D6-D5. A separate branch lets the
opponent complete C3-D3-E3 and capture the strategically important D6 piece.
Neither branch treats the pattern as an automatic win.

Automatic losing-condition evaluation, draws, repetition, blocked-player
handling, and automatic first-game starter selection remain out of scope.

Step 03E validation: the Sha library Debug build succeeded with zero warnings
or errors; the Sha test project passed 209 tests with zero failures or skips.
The full solution Debug build succeeded with zero warnings or errors, and the
solution test run passed 212 tests with zero failures or skips (209 Sha tests
and one empty template test in each of the other three test projects).

## Board dimensions and coordinates

The board is a 7 by 7 grid. Columns are A through G, left to right; rows are
1 through 7, top to bottom. A coordinate is written column-first, then row
(for example, `D4`).

There are 24 playable dark squares and 25 non-playable light squares. The
centre `D4` is not playable. In the mask below, `1` means playable and `0`
means non-playable:

```text
       A B C D E F G
Row 1: 1 0 0 1 0 0 1
Row 2: 0 1 0 1 0 1 0
Row 3: 0 0 1 1 1 0 0
Row 4: 1 1 1 0 1 1 1
Row 5: 0 0 1 1 1 0 0
Row 6: 0 1 0 1 0 1 0
Row 7: 1 0 0 1 0 0 1
```

Equivalent row masks:

```text
1001001
0101010
0011100
1110111
0011100
0101010
1001001
```

## Movement topology

The board has 32 unique, bidirectional connections. Consecutive positions in
each listed ring are connected, including the final position back to the
first. There are 24 ring connections and 8 additional inter-ring
connections. No other connections are permitted.

### Ring connections

**Outer ring** (8 connections):

```text
A1-D1, D1-G1, G1-G4, G4-G7,
G7-D7, D7-A7, A7-A4, A4-A1
```

**Middle ring** (8 connections):

```text
B2-D2, D2-F2, F2-F4, F4-F6,
F6-D6, D6-B6, B6-B4, B4-B2
```

**Inner ring** (8 connections):

```text
C3-D3, D3-E3, E3-E4, E4-E5,
E5-D5, D5-C5, C5-C4, C4-C3
```

### Additional inter-ring connections

```text
D1-D2
D2-D3
A4-B4
B4-C4
E4-F4
F4-G4
D5-D6
D6-D7
```

Each connection works in both directions. The list contains no diagonal
connections and does not pass through `D4`. A legal move follows exactly one
listed connection to an empty destination; pieces cannot jump over another
position.

## Valid three-piece formations

There are 16 specified formations. A formation is complete only when all
three positions are occupied by the same player's pieces.

**Outer ring:**

```text
A1, D1, G1
A7, D7, G7
A1, A4, A7
G1, G4, G7
```

**Middle ring:**

```text
B2, D2, F2
B6, D6, F6
B2, B4, B6
F2, F4, F6
```

**Inner ring:**

```text
C3, D3, E3
C5, D5, E5
C3, C4, C5
E3, E4, E5
```

**Inter-ring:**

```text
D1, D2, D3
D5, D6, D7
A4, B4, C4
E4, F4, G4
```

## Presentation constraints

The visible board retains its dark-and-light square pattern and does not show
the movement connections as lines. Board coordinates are optional outside
debugging or tutorial contexts. Colours, piece visuals, and movement
indicators are not specified here and remain UI decisions.

The topology is implemented and validated by static topology tests. Placement,
initial-capture entitlement tracking and execution, movement, normal capture
execution, capture-turn transitions, and the two confirmed losing conditions
are implemented as described above. Unresolved gameplay behavior remains
undecided. See [Sha Test Scenarios](08-Sha-Test-Scenarios.md) for coverage and
status.

## Step 03F confirmed losing conditions and turn-boundary evaluation

`ShaGameOutcomeEvaluator.Evaluate` evaluates only during normal movement.
It returns an existing completed outcome unchanged and otherwise declares
the current player the loser when they have fewer than three pieces or
exactly three pieces with no legal movement. Legal movement is queried
through `ShaGameEngine.GetLegalMovementActions`, so blockade detection uses
the same direct-connectivity, occupancy, and no-jumping rules as normal
movement. Three pieces with any legal move may continue; no flying exception
is introduced.

The engine applies this evaluation after a non-capturing movement hands the
turn to the opponent and after a capture resolves and hands the turn over.
It does not evaluate during placement, initial capture, or while a normal
capture is pending. Thus a capture from four to three continues only when the
three-piece player has a legal move, while a capture below three completes
the game immediately. A completed snapshot retains the final board, player
allocations, and capture history, clears pending capture by entering
`Completed`, and rejects later actions. The current player remains the player
whose turn would have begun (the loser).

`ShaGameDiagnostic` reports two unresolved states without changing game
outcomes or turns:

- `BlockedMovementRuleUnresolved` when a current player with more than three
  pieces has no legal move. The game remains ongoing and the turn is not
  skipped.
- `PendingCaptureTargetsUnavailable` when a pending capture has no opposing
  piece to remove. The phase and turn remain unchanged; no substitute target,
  skip, or outcome is inferred. This state is unreachable through ordinary
  legal progression: initial captures begin with 12 pieces per player, and
  normal captures that reduce a player below three complete the game.

The evaluator lives in `INetz.Games.Sha.Engine` and reuses the engine's legal
movement query rather than duplicating movement rules. No project references
or packages were added for Step 03F. Focused evaluation and transition tests
cover both player identities, timing around all phases, completed-game
behavior, capture from four to three and below three, exact-three blockades,
and both unresolved diagnostics.

Step 03F validation:

- Sha library Debug build succeeded with zero warnings and zero errors.
- Sha test project: 221 passed, zero failed, zero skipped.
- Full solution Debug build succeeded with zero warnings and zero errors;
  Android, iOS, Mac Catalyst, and Windows MAUI targets built.
- Full solution tests: 224 passed, zero failed, zero skipped (221 Sha tests
  and one test in each of the other three projects; those remain empty
  template tests).

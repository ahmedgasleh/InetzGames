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

`ShaActionError` currently distinguishes `IncorrectGamePhase`, `WrongPlayer`,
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

The topology is implemented and validated by static topology tests. Placement
and initial-capture entitlement behavior are implemented as described above;
other gameplay scenarios remain proposed or unresolved. See
[Sha Test Scenarios](08-Sha-Test-Scenarios.md) for coverage and status.

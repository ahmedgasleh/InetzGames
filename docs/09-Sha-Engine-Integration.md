# Sha Engine Integration Guide

## Status and boundaries

`INetz.Games.Sha` is a pure .NET 10 game library. The MAUI app references the
library. A MAUI ViewModel can own the current immutable `ShaGameState`, query
the engine for available actions, submit a user-selected action, and replace
its snapshot only after success. The ViewModel should present the returned
state; it must not reproduce board connectivity, formation, turn, capture, or
winning rules.

The mobile app includes a read-only board preview and a local gameplay page
documented in [Sha Mobile Board Preview](10-Sha-Mobile-Board.md). Its
presentation ViewModel owns the current immutable snapshot, queries legal
actions, submits user actions, and only replaces state on success. No MAUI,
platform, persistence, or networking dependency is introduced by the engine
or its tests.

## Create a game

The caller supplies the starting player explicitly. First-game starter
selection remains a presentation-layer choice. The engine does not store or
select a previous-game winner; the mobile app's rematch flow reads the
confirmed winner from the immediately preceding completed outcome and passes
that identity to `CreateNew`.

```csharp
var engine = new ShaGameEngine();
var state = ShaGameState.CreateNew(ShaPlayerId.PlayerOne);
```

The new state has an empty `ShaBoardState`, both players have 12 unplaced
pieces, `CurrentPlayer` is the supplied starter, and `Phase` is
`ShaGamePhase.Placement`.

## Read the current snapshot

Use the state and board APIs directly:

```csharp
var currentPlayer = state.CurrentPlayer;
var phase = state.Phase;
var pendingCapturePlayer = state.PendingCapturePlayer;
var outcome = state.Outcome;

var occupant = state.Board.GetOccupant(ShaPosition.Parse("D1"));
var playerOnePositions = state.Board.GetOccupiedPositions(ShaPlayerId.PlayerOne);
var emptyPositions = state.Board.GetEmptyPositions();
var playerOne = state.GetPlayer(ShaPlayerId.PlayerOne);
var piecesOnBoard = playerOne.PiecesOnBoard;
var piecesNotYetPlaced = playerOne.PiecesNotYetPlaced;
var capturedPieces = playerOne.CapturedPieceCount;
```

`ShaPosition.Parse` accepts coordinates A1-G7; a valid grid coordinate can
still be non-playable, so UI selection should be based on engine queries.
Board query results and state collections are read-only.

## Query and execute actions

Use the query for the current phase to populate interactive choices:

```csharp
var placementPositions = engine.GetLegalPlacementPositions(state);
var movementActions = engine.GetLegalMovementActions(state);
var destinations = engine.GetLegalMovementDestinations(
    state,
    ShaPosition.Parse("A1"));
var capturePositions = engine.GetLegalCapturePositions(state);
```

Queries return read-only collections and return no actions when the phase or
game state does not allow that action. Movement actions contain their acting
player, source, and destination. `GetLegalMovementDestinations` returns only
the current player's legal destinations for the selected source.

Submit the selected action to the corresponding engine method:

```csharp
var result = engine.PlacePiece(
    state,
    new ShaPlacementAction(state.CurrentPlayer, selectedPosition));

if (result.IsSuccess)
{
    state = result.State;
}
else
{
    var error = result.Error;
}
```

Use the matching APIs for the other action types:

```csharp
var movementResult = engine.MovePiece(
    state,
    new ShaMovementAction(state.CurrentPlayer, from, to));

var captureResult = engine.CapturePiece(
    state,
    new ShaCaptureAction(state.CurrentPlayer, capturePosition));
```

On success, replace the ViewModel's state with `result.State` and notify
bindings. On rejection, keep the current state; `result.State` is the original
snapshot and `result.Error` is a machine-readable `ShaActionError`. Map error
codes to localized Somali and English resources in the presentation layer.
Do not display enum names as user-facing messages.

## Phase-aware presentation

- **Placement:** show `GetLegalPlacementPositions`; submit
  `PlacePiece`.
- **Initial capture:** show `GetLegalCapturePositions`; the current player
  has an unused initial-capture entitlement.
- **Normal movement:** show `GetLegalMovementActions` or per-piece
  `GetLegalMovementDestinations`; submit `MovePiece`.
- **Pending capture:** show `GetLegalCapturePositions` and
  `PendingCapturePlayer`; submit `CapturePiece` before allowing another move.
- **Completed:** read `Outcome`, `Winner`, `Loser`, and `Reason`. All legal
  action queries return no actions and further actions are rejected.

`ShaGameOutcomeEvaluator.GetDiagnostic(state)` returns a
`ShaGameDiagnostic?` for a pending capture without a target. This remains
unresolved. Read state.JareOodan separately before querying movement.

## Player identity and localization

`ShaPlayerId.PlayerOne` and `PlayerTwo` identify seats in the game engine.
They are not account IDs, names, colours, or a permanent mapping to a user.
Keep the association between each engine identity and the applicable
participant in the presentation/application layer. Read `CurrentPlayer` and
`PendingCapturePlayer` from the state rather than deriving turn ownership
from placement order or UI state.

Use localized resources for player labels, phases, action errors, outcomes,
and diagnostics. The engine returns identifiers and game data, not localized
text. Somali (`so`) and English (`en`) remain product localization
requirements.

## Computer-controlled turns

Choose a [selector](14-Sha-Computer-Opponent.md) for the assigned seat.
Use `new BasicShaComputerOpponent(seed)` for a seeded session or
`new StrategicShaComputerOpponent()` for deterministic tactical evaluation.
Pass an optional immutable `ShaHeuristicWeights` to adjust preferences.
For positional play, assign `IShaComputerOpponent selector = new CornerAwareShaComputerOpponent();`.
To compare without reply planning pass `new ShaCornerWeights(InitialCaptureLookahead: false)`
as the first argument. The second optional argument configures the shared
tactical weights. For search use
`ShaOpponentFactory.Create(ShaDifficulty.Advanced, search: ShaSearchOptions.Standard)`.
The concrete AdvancedShaComputerOpponent also returns per-call statistics
and accepts a cancellation token. [Schedule search off the UI thread](18-Sha-Advanced-Search-and-Difficulty.md)
and discard stale or cancelled proposals. Use the same dispatch for all four policies.
Hypothetical captures are discarded. After submitting a movement, query
the accepted snapshot again if the engine requires a pending capture. Supply
the configured computer seat even when the current turn belongs to a human.
The following example assumes an existing engine, selector and snapshot.

```csharp
if (selector.TrySelectAction(state, computerPlayer, out var action))
{
    var result = action switch
    {
        ShaRequestOpeningAction request => engine.RequestOpening(state, request),
        ShaPlacementAction place => engine.PlacePiece(state, place),
        ShaMovementAction move => engine.MovePiece(state, move),
        ShaCaptureAction capture => engine.CapturePiece(state, capture),
        _ => throw new InvalidOperationException()
    };

    if (result.IsSuccess)
        state = result.State;
}
```

On rejection retain the snapshot and inspect result.Error. After success
read the returned phase and player again. A pending capture requires a new
selection for that player. On false, inspect the turn, outcome and
ShaGameOutcomeEvaluator.GetDiagnostic(state) before requesting further input.
Leave unresolved positions unchanged.

## Responding to a blocked turn

In [computer mode](20-Sha-Offline-Computer-Gameplay.md), check CurrentPlayer
after every action, including initial and opening captures. A blocked
computer submits its own request. Human input cannot supply computer actions.

The [local implementation](19-Sha-Jare-Oodan-Mobile-Integration.md) passes
BlockedPlayer to RequestOpening and the explicitly confirmed seat to Concede.
On success replace the state, clear selection and refresh the bindings.
On rejection preserve state and translate the returned ShaActionError.

Check state.JareOodan before the ordinary phase prompt. AwaitingDecision
keeps the blocked seat current. A valid request grants OpeningMovement.
Apply the returned state directly. OpeningCapture uses normal CapturePiece.
Do not reconstruct state by swapping seats. A voluntary concession identifies
only the actor and immediately ends post-placement play. Bind the actor
to the caller's seat. No suggestion changes state.
See [Option A](17-Sha-Jare-Oodan-and-Concession.md).

## Public engine API reference

| Capability | API |
| --- | --- |
| Create a new game with an explicit starter | `ShaGameState.CreateNew(startingPlayer)` |
| Place a piece | `ShaGameEngine.PlacePiece(state, action)` |
| Move a piece | `ShaGameEngine.MovePiece(state, action)` |
| Capture an opposing piece | `ShaGameEngine.CapturePiece(state, action)` |
| Query legal placement positions | `GetLegalPlacementPositions(state)` |
| Query legal movement actions | `GetLegalMovementActions(state)` |
| Query one piece's legal destinations | `GetLegalMovementDestinations(state, source)` |
| Query legal capture positions | `GetLegalCapturePositions(state)` |
| Read board occupancy | `ShaGameState.Board` and `ShaBoardState` query methods |
| Read player and phase | `CurrentPlayer`, `Phase`, `PendingCapturePlayer` |
| Read piece allocation | `GetPlayer(playerId)` and `ShaPlayer` counts |
| Read initial capture history | `InitialCaptureEntitlements` |
| Read outcome | `Outcome` and `ShaGameOutcome` |
| Read opening context | `JareOodan`, `BlockedPlayer`, `OpeningPlayer` |
| Request a move | `engine.RequestOpening(state, new ShaRequestOpeningAction(seat))` |
| Concede voluntarily | `engine.Concede(state, new ShaConcedeAction(seat))` |
| Read unresolved-state diagnostic | `ShaGameOutcomeEvaluator.GetDiagnostic(state)` |

These APIs are sufficient for a future ViewModel to operate confirmed game
actions without duplicating gameplay rules. This integration step found no
missing engine capability requiring an API redesign.

## Step 04B mobile gameplay integration

The gameplay page is a separately registered Shell route and is reachable
from Home. Both local human players share the
device. A player must select Player One or Player Two as the starter before
starting; there is no implicit first-game selection.

`ShaGameViewModel` owns the `ShaGameState`, its immutable board snapshot,
current player and phase presentation, selection, optional movement-assistance
state, and user-facing action feedback. It delegates placements, movements,
captures, legal destination queries, outcomes, and diagnostics to the
existing Sha library. A rejected action leaves the existing snapshot intact;
successful actions replace it with `ShaActionResult.State`.

The board control maps a completed touch or mouse interaction through the
same responsive `ShaBoardGeometry` used by drawing. It reports a playable
`ShaPosition`, not a game action. During movement, the ViewModel uses
`GetLegalMovementDestinations` for optional markers. Selection has its own
square outline, independent of the assistance toggle. See the mobile board
guide for manual interaction checks and current runtime results.

## Step 04D localization and state preservation

The mobile app's `ILocalizationService` changes `CurrentUICulture` and
`CurrentCulture` for English (`en`) and Somali (`so`). The selected language
is persisted using MAUI Preferences. Sha game strings remain in the existing
Sha resource pair and are still resolved by `ShaGameLabels`; the engine
continues to expose language-independent enums and state only.

The gameplay page links to Settings with normal Shell navigation. It
refreshes its localized ViewModel properties when it becomes visible again
or when the selected language changes while it is visible. Feedback stores a
resource key rather than translated text, allowing an existing error to be
rendered in the newly selected language. Neither the page nor its
`ShaGameViewModel` is recreated to apply a language change, so the immutable
game snapshot, selection, and pending capture state are retained.

## Step 03G integration and simulation results

The Sha integration tests run complete placement-to-movement workflows from
empty states for both-qualify (each player first), only-PlayerOne-qualifies,
only-PlayerTwo-qualifies, and neither-qualifies with either starting player.
They verify initial capture order, the first normal mover, preserved capture
entitlement when its formation is removed, movement, pending captures, and
immutable snapshots.

Eight test-only simulations used seeds `17, 31, 43, 59, 71, 97, 131, 197`,
alternating the explicit starting player, with a 2,000-action cap per game.
Every action was selected from a public legal-action query. State invariants
were checked after each accepted action. Results:

| Seed | Starter | Actions | Stop reason | Repeated normal positions | Max movement actions without capture |
| ---: | --- | ---: | --- | ---: | ---: |
| 17 | PlayerOne | 222 | Insufficient pieces | 2 | 102 |
| 31 | PlayerTwo | 26 | Unresolved blocked movement (>3 pieces) | 0 | 0 |
| 43 | PlayerOne | 784 | Insufficient pieces | 13 | 487 |
| 59 | PlayerTwo | 160 | Three-piece blockade | 5 | 86 |
| 71 | PlayerOne | 142 | Insufficient pieces | 4 | 21 |
| 97 | PlayerTwo | 237 | Insufficient pieces | 1 | 76 |
| 131 | PlayerOne | 264 | Insufficient pieces | 5 | 122 |
| 197 | PlayerTwo | 397 | Insufficient pieces | 13 | 146 |

All eight simulations stopped on a reported outcome or diagnostic; none hit
the action cap or produced an unexpected action failure or invariant
violation. One replay of seed 17 produced the identical action sequence and
final state. The action cap exists only in tests and is not a production draw
rule.

### Reproduced unresolved blocked state

Seed 31 shows that a blocked player with more than three pieces can occur
through legal play. After all 24 placements, both qualifying players made
their initial captures; PlayerTwo then had no legal movement despite having
11 pieces. This historical replay previously returned the blocked diagnostic.
Since Step 07C-2 expect AwaitingDecision, an ongoing game, no diagnostic
and a valid request from PlayerTwo.

The reproducible action sequence is:

```text
PlayerTwo place D7
PlayerOne place A7
PlayerTwo place A4
PlayerOne place B2
PlayerTwo place F2
PlayerOne place C5
PlayerTwo place B6
PlayerOne place G7
PlayerTwo place E5
PlayerOne place F4
PlayerTwo place D1
PlayerOne place E4
PlayerTwo place F6
PlayerOne place B4
PlayerTwo place C4
PlayerOne place C3
PlayerTwo place D6
PlayerOne place G1
PlayerTwo place E3
PlayerOne place D2
PlayerTwo place D5
PlayerOne place D3
PlayerTwo place A1
PlayerOne place G4
PlayerTwo capture G4
PlayerOne capture C4
```

At the decision, PlayerOne occupies `G1, B2, D2, C3, D3, B4, E4,
F4, C5, A7, G7`; PlayerTwo occupies `A1, D1, F2, E3, A4, D5, E5, B6, D6,
F6, D7`. `G4` and `C4` are empty. Current player is PlayerTwo.

The same eight simulations observed repeated normal-movement positions in
seven runs (43 repeat visits total) and as many as 487 movement actions
between captures (seed 43). These are findings, not draw or repetition rules.
No pending capture without an opposing target was observed. The existing
reachability reasoning remains: initial captures begin with 12 pieces each,
and a normal capture that reduces a player below three completes the game.
The simulation sample does not settle any traditional draw or deadlock rule.

A separate focused integration test starts from an independently constructed
invariant-valid mid-game snapshot and reaches a three-piece blockade through
a legal movement and capture. It is not described as a full game from an
empty board. Seed 59 independently reached that confirmed result in a full
simulation from an empty board.

Step 03G validation:

- Sha test project: 226 passed, zero failed, zero skipped.
- Full solution Debug build: succeeded with zero warnings and zero errors;
  Android, iOS, Mac Catalyst, and Windows MAUI targets built.
- Full solution tests: 229 passed, zero failed, zero skipped. This includes
  226 Sha tests and one empty template test in each of the other three test
  projects.
- `git diff --check`: passed.

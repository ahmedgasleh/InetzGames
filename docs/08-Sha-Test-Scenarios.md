# Sha Test Scenarios

## Status

Board topology, player, occupancy, allocation, game-state,
action-representation, outcome-model, placement, movement, formation
evaluation, and initial-capture-entitlement scenarios are implemented in
`INetz.Games.Sha.Tests`; validation results are recorded in
[Sha Board Definition](07-Sha-Board-Definition.md). Initial and normal
capture execution, post-capture transitions, and the two confirmed losing
conditions are implemented. Step 03G adds full initial-capture workflows,
state invariants, legal-action consistency, terminal integration, and seeded
simulations. The Sha project passes 226 tests; see
[Sha Engine Integration](09-Sha-Engine-Integration.md) for simulation results
and the historical blocked state now covered by Jare Oodan.
Cases depending on unresolved rules are explicitly marked pending and must
not be given assumed outcomes. The test count is cumulative across completed
milestones, not a count of the topology and data-model subset alone.

## Step 03B data-model coverage (implemented)

- Exactly two supported player identifiers, opponent lookup, and invalid ID
  rejection.
- Empty occupancy, valid occupancy queries, per-player counts, invalid and
  duplicate positions, copied input, read-only results, and independent board
  snapshots.
- Twelve-piece allocation conservation, range checking, and board/model count
  consistency.
- New game state for either explicit starting player, empty board, initial
  placement phase, current player, no capture entitlement, no pending capture,
  ongoing outcome, and independent snapshots.
- Capture entitlement facts for first formation, both players qualifying,
  explicit granted and used/unused status, retained status independent of
  current formations, and fallback without a formation.
- The five phase values, pending-capture representation consistency, and
  completed phase/outcome consistency.
- Requested placement, movement, and capture action data with structural
  validation only, plus ongoing/completed outcome values.

## Step 03C placement coverage (implemented)

- Placement validation for phase, acting player, piece availability,
  playability, and occupancy; rejected results retain the original state and
  report stable error codes.
- Immutable placement snapshots, piece conservation, alternating turns,
  both starting-player choices, and legal-placement queries.
- Formation evaluation for all 16 supplied formations, multiple formations
  completed by one placement, mixed ownership, incomplete lines, and unrelated
  existing formations.
- First formation and independent player entitlements, one entitlement for
  multiple lines, retained entitlement facts when a current board snapshot
  lacks that formation, and no capture during placement.
- Complete 24-placement sequences where PlayerOne or PlayerTwo forms first,
  where only either identity qualifies, and where neither forms with fallback
  to the non-starting (second-placing) player.
- Final transition to `InitialCapture`, 12 pieces per player, zero captures,
  correct first capture actor, and rejection of further placement.

## Step 03D movement coverage (implemented)

- Validation for movement phase, current player, source ownership, empty
  source, destination occupancy, playable endpoints, same-position moves,
  direct connectivity, and pending or completed games.
- Immutable movement snapshots, unchanged piece allocations and placement
  history, source/destination occupancy, and unchanged original states after
  rejection.
- Direct horizontal and vertical connections, movement across light squares,
  and rejection of diagonal moves, jumps over empty or occupied positions,
  centre-crossing moves, and disconnected endpoints.
- Newly completed outer-, middle-, inner-ring and inter-ring formations;
  broken, restored, unchanged, and opposing-player formations.
- Pending capture retains the acting player's turn and prevents another
  movement; a move without a new formation passes the turn.
- The D5-D6-D5 recurring-formation strategy, modeled with separate
  invariant-valid movement snapshots at this milestone; full capture
  execution and legal intervening turns are covered in Step 03E below.
- Deterministic read-only legal-action and legal-destination queries,
  including blocked states and all unavailable phases.
- Exhaustive analysis of all 64 directed connections against the 16
  formations; no move can complete two formations simultaneously.

## Step 03E capture coverage (implemented)

- Initial capture validation for phase, acting player, granted and unused
  entitlement, playable target, opponent ownership, empty targets, and
  completed games; rejected results preserve the original snapshot.
- Normal capture validation while capture is pending; capture outside that
  phase, wrong-player capture, own-piece capture, and unavailable targets are
  rejected with stable errors.
- Removal of exactly one opposing piece, captured-count increment for the
  removed piece's owner, unchanged capturing-player count, and conservation
  of all 12 pieces for both players.
- Initial entitlement consumption while preserving first-formation,
  placement-formation, and fallback history.
- Both players qualifying in either first-formation order; one qualifying
  player of either identity; and fallback capture for either placement
  starter, with the approved first normal movement player.
- Earned entitlement remains available after the other player captures a
  piece that destroys its formation.
- Normal pending capture clears the pending player, switches turns, and
  returns to normal movement; the capturing player cannot immediately act
  again.
- Deterministic read-only capture-position queries for initial and normal
  capture, including pieces within an existing formation; no targets outside
  eligible capture phases.
- Complete legal placement and initial-capture sequence followed by the
  recurring D5-D6-D5 formation, a legal opponent turn, and another capture.
- Opponent disruption by completing C3-D3-E3 and capturing D6; no automatic
  victory is inferred.
- A capture below three pieces completes the game for the capturer; capture
  from four to three continues only if the resulting player has a legal move.
- Pending-capture movement does not evaluate the opponent's mobility before
  the capture is resolved.
- A capture that leaves exactly three pieces with no legal move completes the
  game at the turn boundary.
- A pending capture with no opposing target has a diagnostic and remains
  unresolved without skipping the turn. This state is unreachable through
  ordinary legal progression under the implemented outcomes.

## Step 03F confirmed outcome coverage (implemented)

- A player with fewer than three pieces loses after capture.
- A player with exactly three pieces and no legal movement loses at the
  normal-movement turn boundary, whether the blocked player is PlayerOne or
  PlayerTwo.
- Exactly three pieces with at least one legal move does not cause a loss;
  ordinary movement restrictions, including no jumping, remain in effect.
- Mobility is not evaluated during placement, initial capture, or pending
  capture. It is checked after capture resolution or a non-capturing move
  hands the turn to the opponent.
- Completed outcomes remain stable, retain the final board and piece
  allocation, expose no legal actions, and reject further actions.
- More than three blocked pieces enter AwaitingDecision without a winner.
- A pending capture without opposing targets remains unresolved and is
  reported by `PendingCaptureTargetsUnavailable`.

## Step 03G integration and simulation coverage (implemented)

- Empty-game workflows complete all 24 alternating placements and cover both
  players qualifying in either first-formation order, only either player
  qualifying, and neither qualifying with either starter.
- Each workflow resolves all initial captures in order, verifies the first
  normal mover, executes legal normal movement, and resolves a movement
  capture when the move forms a new formation.
- Destruction of a qualifying player's placement formation does not revoke
  their earned initial capture.
- State invariants and immutable prior snapshots are checked throughout the
  complete action workflows and each simulation action.
- Every advertised placement, movement, movement destination, and capture
  tested in the workflows is accepted when executed against its source state.
- A focused valid mid-game action sequence reaches the confirmed
  three-piece-blockade outcome. It is not counted as a complete game from an
  empty board.
- Eight seeded simulations begin from empty games and use only queried legal
  actions, with a 2,000-action test-only cap. Six ended through fewer than
  three pieces, one through three-piece blockade, and one reproduced
  unresolved blocked movement with more than three pieces. None failed the
  invariant checks or hit the cap.
- Repeated positions were observed in seven runs (43 repeat visits total);
  the longest observed sequence without capture was 487 movement actions.
- No simulation reached a pending capture without an available target.
  Seed 31's blocked state, action sequence, and board snapshot are recorded
  in [Sha Engine Integration](09-Sha-Engine-Integration.md).
- Step 03G validation: 226 Sha tests and 229 full-solution tests passed;
  the Debug solution build succeeded with zero warnings and errors.

## Board topology and formations

| ID | Scenario | Expected result |
| --- | --- | --- |
| BOARD-01 | Count playable positions in the board mask. | Exactly 24 are playable. |
| BOARD-02 | Count non-playable positions in the board mask. | Exactly 25 are non-playable. |
| BOARD-03 | Check the centre coordinate D4. | D4 is non-playable. |
| BOARD-04 | Check all positions against the specified row masks. | The 7 rows match `1001001`, `0101010`, `0011100`, `1110111`, `0011100`, `0101010`, `1001001`. |
| BOARD-05 | Count unique undirected movement connections. | Exactly 32 unique connections: 24 ring edges and 8 inter-ring edges. |
| BOARD-06 | Verify bidirectional connectivity. | Every listed A-B connection is also available as B-A; no unlisted reverse-only edges exist. |
| BOARD-07 | Check connectivity graph for diagonal connections and centre crossing. | No diagonal connection or edge through D4 exists. |
| BOARD-08 | Count and compare valid formations. | Exactly 16 distinct formations match the board specification. |
| BOARD-09 | Check formation membership. | Each formation contains three playable positions connected along its specified straight line. |
| BOARD-10 | Query an invalid coordinate, including D4 and out-of-range coordinates. | It is rejected as a playable position. |

## Legal movement

| ID | Scenario | Expected result |
| --- | --- | --- |
| MOVE-01 | Move a piece along a listed connection to an empty position. | **Implemented:** the move is accepted and the origin becomes empty. |
| MOVE-02 | Attempt to move between non-adjacent positions, even if they lie on the same ring. | **Implemented:** the move is rejected; pieces cannot jump. |
| MOVE-03 | Attempt a diagonal move. | **Implemented:** the move is rejected. |
| MOVE-04 | Attempt to move to an occupied position. | **Implemented:** the move is rejected. |
| MOVE-05 | Attempt to move to a non-playable position, including D4. | **Implemented:** the move is rejected. |
| MOVE-06 | Verify direct connectivity uses only the listed topology. | **Implemented:** `AreConnected` and movement execution allow only listed direct edges. |
| MOVE-07 | Move with exactly three pieces when at least one legal move exists. | **Implemented:** movement remains permitted and no loss is declared. |

## Placement and initial capture sequence

| ID | Scenario | Expected result |
| --- | --- | --- |
| PLACE-01 | Create a new game. | **Implemented:** the board is empty and each player has 12 pieces available. |
| PLACE-02 | Place pieces in sequence. | **Implemented:** players alternate turns, one piece per turn. |
| PLACE-03 | Place on an occupied or non-playable position. | **Implemented:** reject without changing the state. |
| PLACE-04 | Attempt placement when the player has no pieces remaining. | **Implemented:** reject with a stable action error. |
| PLACE-05 | Create one or more formations before all 24 pieces are placed. | **Implemented:** record qualifying players and the first qualifier; defer capture execution until placement ends. |
| PLACE-06 | Place the 24th piece. | **Implemented:** transition to `InitialCapture`; no capture is executed. |
| PLACE-07 | Both players formed at least one formation, at different times. | **Implemented:** each earns one entitlement; `CurrentPlayer` is the first qualifier. |
| PLACE-08 | An earned entitlement exists while the current board snapshot no longer contains its formation. | **Implemented as an entitlement-state test:** earned status is not re-derived from board occupancy. Placement itself cannot destroy formations. |
| PLACE-09 | Only one player formed a formation during placement. | **Implemented:** that player receives the sole entitlement and is the first capture actor; the capture and resulting movement turn are implemented in Step 03E. |
| PLACE-10 | A placement completes multiple formations. | **Implemented:** the player earns only one initial entitlement. |
| PLACE-11 | Neither player formed a formation during placement. | **Implemented:** grant fallback entitlement to the non-starting (second-placing) player. |
| PLACE-12 | Start the first-ever game. | **Pending:** first-game starting-player selection is unresolved; tests supply either starting player explicitly. |
| PLACE-13 | Start a subsequent game. | **Proposed:** previous-game winner selection is not part of this milestone. |
| PLACE-14 | Finish initial captures and determine the first normal movement turn when both qualify. | **Implemented for prototype:** the first player to form captures first, the other captures second, and the first player to form moves first; subject to expert and real-player validation. |

## Formations, captures, and turn order

| ID | Scenario | Expected result |
| --- | --- | --- |
| CAPTURE-01 | A movement creates a valid formation not previously complete. | **Implemented:** pending capture is recorded for the moving player and resolved through the capture action. |
| CAPTURE-02 | A previously valid formation was broken, then is restored. | **Implemented:** restoration creates another pending capture on its movement turn. |
| CAPTURE-03 | A formation remains unchanged through a move. | **Implemented:** it does not independently create a pending capture. |
| CAPTURE-04 | Move creates multiple distinct formations simultaneously. | **Not reachable on the approved topology:** exhaustive analysis covers all 64 directed moves; the traditional rule remains unresolved if topology or movement rules change. |
| CAPTURE-05 | Use the D5-D6-D5 recurring-formation example with the required pieces. | **Implemented:** each newly completed/restored formation creates a capture; legal opponent turns and strategic disruption are exercised without an automatic win. |
| CAPTURE-06 | Capture an opposing piece outside any formation. | **Implemented:** one opposing piece is removed and its owner's captured count increases. |
| CAPTURE-07 | Capture an opposing piece that belongs to a formation. | **Implemented:** the capture is permitted; no formation immunity applies. |
| CAPTURE-08 | Resolve a capture. | **Implemented:** the captured position becomes empty and the capturing player does not receive another movement turn. |
| CAPTURE-09 | Complete a capture during normal play. | **Implemented:** normal alternating turn order continues to the other player. |
| CAPTURE-10 | Determine a capture when no eligible opposing piece remains. | **Unresolved:** no legal positions are returned and `PendingCaptureTargetsUnavailable` is reported; an attempted capture is rejected without turn skipping or an inferred outcome. |
| CAPTURE-11 | An earned placement entitlement exists after its formation is absent from the represented board. | **Implemented:** entitlement history is retained after a capture destroys a formation. |

## Winning, blocked states, and unresolved outcomes

| ID | Scenario | Expected result |
| --- | --- | --- |
| WIN-01 | A player is reduced to fewer than three pieces by a capture. | **Implemented:** that player loses immediately after capture. |
| WIN-02 | A player has exactly three pieces and no legal move at their normal-movement turn boundary. | **Implemented:** that player loses. |
| WIN-03 | A player has exactly three pieces and at least one legal move. | **Implemented:** play may continue with normal movement restrictions. |
| WIN-04 | A player has more than three pieces but no legal move. | Await a request or voluntary concession. A request grants one opening turn. |
| DRAW-01 | A position repeats. | **Pending:** repetition and draw conditions are unresolved. |
| DRAW-02 | Gameplay continues for a prolonged period without captures. | **Pending:** no duration or draw rule is specified. |
| CAPTURE-12 | A pending capture has no opposing target. | **Unresolved:** a diagnostic is exposed; phase and turn remain unchanged. The state is unreachable through ordinary legal progression under the confirmed losing conditions. |
| EDGE-01 | Exercise an unusual state or sequence discovered with real players. | Record the case and obtain a rule decision before asserting implementation behavior. |

## Computer-player strategy status

Step 07A adds ShaComputerOpponentTests. Check each selected action against
the phase-specific legal list, reject off-turn requests, compare snapshots
before and after selection and require successful engine execution. Exercise
both capture phases, including a synthetic pending capture without targets.
Check that off-turn requests preserve the seeded sequence.

Replay seeds 17 and 59 through completion and seed 31 through the first
Jare Oodan decision. Expect a request there and no proposals after completion.
Truncate a second seed 17 run at
30 actions and verify another legal action remains available. See the
[simulation table](14-Sha-Computer-Opponent.md#simulation-results).
The baseline has no strategic scoring.

### Step 07B strategic scenarios

StrategicShaComputerOpponentTests replays placements through the engine,
including the Seed 31 opening. Check entitlement, blocking and both initial
captures. For tactical isolation use synthetic boards with unique playable
cells, zero reserves, captured counts balancing each allocation to 12 and
matching current and pending seats. These fixtures omit placement history.
The targetless capture deliberately models an unreachable defensive case.

Verify D5 to D6 and back with an intervening capture and legal reply.
Check that a legal D2 to D3 reply can expose the moving side to a capture.
Isolate weights to test mobility, tie order, breaking a recurring line and
protecting it. With all weights zero a confirmed winning continuation must
still beat the first quiet move. Verify snapshot preservation, wrong seats,
completion, the targetless diagnostic and a playable alternative to another request.

ShaOpponentBenchmarkTests runs [100 balanced games](14-Sha-Computer-Opponent.md#step-07b-benchmark)
and requires every proposal to execute successfully. Timing and win rates
are observations, never pass thresholds.

### Step 07C-1 discovery tests

JareScenarioTests checks the owner's alternating placements, WrongPlayer
rejection, unchanged blocked snapshot, conditional opening, earned captures,
recurrence and interruption. A synthetic four-vacancy board isolates a
two-move opening. Graph traversal checks the connectivity premise for
excluding simultaneous immobility. JareBenchmarkTests compares five schedules,
checks immutable input and engine acceptance, and pins the prior totals.
See [replay instructions and case fields](15-Sha-Blocked-Game-Analysis.md).

### Step 07C-2 production regressions

Replay the owner sequence through RequestOpening, verify the five choices
and both recurring and defensive lines. Test opening captures that restore
play or require another request. Check rejected actions, unchanged snapshots,
entitlement history, both conceding seats and a fresh winner-first game.
The [expectation changes and 300-game run](17-Sha-Jare-Oodan-and-Concession.md)
distinguish first-decision replay tests from full games.

### Step 07C-3A corner-aware play

CornerAwareOpponentTests isolates each of the twelve corners and checks
ring and side balance, first entitlement and defensive blocks on non-corners.
Use the Seed 31 placements to verify worst-reply mobility against every
initial target and legal response. Check that a capture frees a second
source, an immediate confirmed win dominates, and completed states stop.
Exercise D5–D6 and G1–G4, disruption by a possible reply and a complete
opening request, move and capture. Assert immutable inputs, correct seats
and engine acceptance. Tactical fixtures conserve all twelve pieces per seat.

OpeningBenchmarkTests keeps the three no-prefix Step 07C-2 comparisons.
CornerCompetition adds nine paired schedules with four seeded placements.
See [metrics and reproduction](14-Sha-Computer-Opponent.md#step-07c-3a-corner-aware-policy).
Win rates and elapsed times are observations, never test thresholds.

### Step 07C-3B advanced search

AdvancedOpponentTests covers immutable inputs, node budgets, deterministic
replay, interruption, cancellation, compound captures, defensive replies,
recurring lines, path repetition, Jare Oodan and completed games. Tests
use an expired budget or a pre-cancelled token rather than a timing threshold.
ShaReferenceSearchTests compares scores and selected branches against
exhaustive search on placement, initial captures and opening requests.
AdvancedBenchmarkTests is opt-in. See [reproduction and results](18-Sha-Advanced-Search-and-Difficulty.md).

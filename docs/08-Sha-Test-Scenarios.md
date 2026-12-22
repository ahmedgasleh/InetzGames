# Sha Test Scenarios

## Status

Board topology, player, occupancy, allocation, game-state,
action-representation, outcome-model, placement, movement, formation
evaluation, and initial-capture-entitlement scenarios are implemented in
`INetz.Games.Sha.Tests`; validation results are recorded in
[Sha Board Definition](07-Sha-Board-Definition.md). Capture execution,
post-capture transitions, and outcome evaluation remain proposed tests and
are **not implemented or executed**.
Cases depending on unresolved rules are explicitly marked pending and must
not be given assumed outcomes. The Sha project passes 187 tests, including
the 107 topology and data-model tests completed before Step 03C.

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
  invariant-valid snapshots around the unimplemented capture execution.
- Deterministic read-only legal-action and legal-destination queries,
  including blocked states and all unavailable phases.
- Exhaustive analysis of all 64 directed connections against the 16
  formations; no move can complete two formations simultaneously.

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
| MOVE-07 | Move with exactly three pieces when at least one legal move exists. | **Implemented:** movement remains permitted and no outcome is evaluated. |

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
| PLACE-09 | Only one player formed a formation during placement. | **Implemented:** that player receives the sole entitlement and is the first capture actor. Subsequent capture and movement are not implemented. |
| PLACE-10 | A placement completes multiple formations. | **Implemented:** the player earns only one initial entitlement. |
| PLACE-11 | Neither player formed a formation during placement. | **Implemented:** grant fallback entitlement to the non-starting (second-placing) player. |
| PLACE-12 | Start the first-ever game. | **Pending:** first-game starting-player selection is unresolved; tests supply either starting player explicitly. |
| PLACE-13 | Start a subsequent game. | **Proposed:** previous-game winner selection is not part of this milestone. |
| PLACE-14 | Finish initial captures and determine the first normal movement turn when both qualify. | **Pending clarification:** this milestone stops before capture execution or normal movement. |

## Formations, captures, and turn order

| ID | Scenario | Expected result |
| --- | --- | --- |
| CAPTURE-01 | A movement creates a valid formation not previously complete. | **Implemented:** pending capture is recorded for the moving player; removal is not implemented. |
| CAPTURE-02 | A previously valid formation was broken, then is restored. | **Implemented:** restoration creates another pending capture on its movement turn. |
| CAPTURE-03 | A formation remains unchanged through a move. | **Implemented:** it does not independently create a pending capture. |
| CAPTURE-04 | Move creates multiple distinct formations simultaneously. | **Not reachable on the approved topology:** exhaustive analysis covers all 64 directed moves; the traditional rule remains unresolved if topology or movement rules change. |
| CAPTURE-05 | Use the D5-D6-D5 recurring-formation example with the required pieces. | **Implemented as movement-state tests:** each newly completed/restored formation creates pending capture; this is not treated as an automatic win. |
| CAPTURE-06 | Capture an opposing piece outside any formation. | The capture is permitted. |
| CAPTURE-07 | Capture an opposing piece that belongs to a formation. | The capture is permitted; no formation immunity applies. |
| CAPTURE-08 | Resolve a capture. | The captured position becomes empty and the capturing player does not receive another movement turn. |
| CAPTURE-09 | Complete a capture during normal play. | Normal alternating turn order continues to the other player. |
| CAPTURE-10 | Determine a capture when no eligible opposing piece remains. | **Pending clarification:** this edge case has no specified resolution. |
| CAPTURE-11 | An earned placement entitlement exists after its formation is absent from the represented board. | The recorded entitlement remains; active piece removal and capture execution are not implemented. |

## Winning, blocked states, and unresolved outcomes

| ID | Scenario | Expected result |
| --- | --- | --- |
| WIN-01 | A player is reduced to two pieces. | That player loses. |
| WIN-02 | A player has exactly three pieces and no legal move. | That player loses. |
| WIN-03 | A player has exactly three pieces and at least one legal move. | Play may continue with normal movement restrictions. |
| WIN-04 | A player has more than three pieces but no legal move. | **Pending:** outcome/turn handling is unresolved. |
| DRAW-01 | A position repeats. | **Pending:** repetition and draw conditions are unresolved. |
| DRAW-02 | Gameplay continues for a prolonged period without captures. | **Pending:** no duration or draw rule is specified. |
| EDGE-01 | Exercise an unusual state or sequence discovered with real players. | Record the case and obtain a rule decision before asserting implementation behavior. |

## Computer-player strategy status

The recurring-formation example is an illustration of possible strategy, not
a defined AI policy. No AI tests are specified or implemented. A future
computer-player milestone may propose and separately approve strategy tests;
it must not treat a detected double formation as a guaranteed win.

# Sha Test Scenarios

## Status

Board topology, player, occupancy, allocation, game-state, entitlement,
action-representation, and outcome-model scenarios are implemented in
`INetz.Games.Sha.Tests`; validation results are recorded in
[Sha Board Definition](07-Sha-Board-Definition.md). Scenarios for executing
moves, placement, captures, turn switching, phase transitions, and evaluating
winning conditions remain proposed tests and are **not implemented or
executed**. Cases depending on unresolved rules are explicitly marked pending
and must not be given assumed outcomes. The Sha project currently passes 107
tests; this count includes the 59 static topology tests and the Step 03B data
model tests.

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
| MOVE-01 | Move a piece along a listed connection to an empty position. | The move is accepted and the origin becomes empty. |
| MOVE-02 | Attempt to move between non-adjacent positions, even if they lie on the same ring. | The move is rejected; pieces cannot jump. |
| MOVE-03 | Attempt a diagonal move. | The move is rejected. |
| MOVE-04 | Attempt to move to an occupied position. | The move is rejected. |
| MOVE-05 | Attempt to move to a non-playable position, including D4. | The move is rejected. |
| MOVE-06 | Verify direct connectivity uses only the listed topology. | `AreConnected` is true only for the listed direct edges. This static connectivity check is implemented; move execution is not. |
| MOVE-07 | Move with exactly three pieces when at least one legal move exists. | The move remains permitted. |

## Placement and initial capture sequence

| ID | Scenario | Expected result |
| --- | --- | --- |
| PLACE-01 | Create a new game. | The board is empty and each player has 12 pieces available. |
| PLACE-02 | Place pieces in sequence. | Players alternate turns, one piece per turn. |
| PLACE-03 | Place on an occupied or non-playable position. | The placement is rejected and the state does not change. |
| PLACE-04 | Attempt to place more than 12 pieces for one player. | The extra placement is rejected. |
| PLACE-05 | Create one or more formations before all 24 pieces are placed. | Record whether each player qualified and who formed a formation first; do not resolve initial captures yet. |
| PLACE-06 | Place the 24th piece. | Placement phase ends and initial-capture resolution becomes eligible. |
| PLACE-07 | Both players formed at least one formation, at different times. | Each earns one initial capture; the player who formed first captures first. |
| PLACE-08 | Both players qualify and the first qualifying formation is later broken during placement. | The earned initial capture remains; each qualifying player still receives one. |
| PLACE-09 | Only one player formed a formation during placement. | That player gets one initial capture; the opponent then has the normal movement turn. |
| PLACE-10 | A player forms multiple formations during placement. | They still earn at most one initial capture. |
| PLACE-11 | Neither player formed a formation during placement. | The player who placed second receives the initial capture. |
| PLACE-12 | Start the first-ever game. | **Pending:** first-game starting-player selection is unresolved. |
| PLACE-13 | Start a subsequent game. | The previous game's winner places first. |
| PLACE-14 | Finish initial captures and determine the first normal movement turn when both qualify. | **Pending clarification:** the exact next movement actor after the two initial captures must be agreed. |

## Formations, captures, and turn order

| ID | Scenario | Expected result |
| --- | --- | --- |
| CAPTURE-01 | A movement creates a valid formation not previously complete. | The player earns the specified capture opportunity. |
| CAPTURE-02 | A previously valid formation was broken, then is restored. | Restoration earns another capture opportunity. |
| CAPTURE-03 | A formation remains unchanged through a move. | It does not independently earn another capture. |
| CAPTURE-04 | Move creates multiple distinct formations simultaneously. | **Pending clarification:** whether this grants one capture or one per new formation is unresolved. |
| CAPTURE-05 | Use the D5-D6-D5 recurring-formation example with the required pieces. | Each newly completed/restored formation permits a capture; this is not treated as an automatic win. |
| CAPTURE-06 | Capture an opposing piece outside any formation. | The capture is permitted. |
| CAPTURE-07 | Capture an opposing piece that belongs to a formation. | The capture is permitted; no formation immunity applies. |
| CAPTURE-08 | Resolve a capture. | The captured position becomes empty and the capturing player does not receive another movement turn. |
| CAPTURE-09 | Complete a capture during normal play. | Normal alternating turn order continues to the other player. |
| CAPTURE-10 | Determine a capture when no eligible opposing piece remains. | **Pending clarification:** this edge case has no specified resolution. |
| CAPTURE-11 | An earned placement capture's qualifying formation is broken before resolution. | The earned initial capture is retained. |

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

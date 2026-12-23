# Sha Game Rules

## Status and scope

This is the initial functional specification for Sha, the first planned game
in iNetz Games. It documents the rules supplied for Step 02F and does not
implement gameplay.

The rules in **Supplied rules for this specification** are treated as the
confirmed inputs for this documentation step. They have not been independently
verified with traditional-game experts or real players. Items in
**Unresolved rules** remain open and must not be filled in by assumption.
The initial-capture transition order specified below is accepted for
prototype development, subject to expert and real-player validation.
Additional scenarios and tests are described in [Sha Test Scenarios](08-Sha-Test-Scenarios.md).
The local mobile prototype implements the confirmed previous-winner-first
rematch behavior; the first game's starting player still requires explicit
selection.

## Supplied rules for this specification

### Players, pieces, and placement

- Two players participate; each has 12 pieces.
- The board begins empty and has 24 playable positions.
- Players alternate placing one piece at a time on an empty playable position.
- All 24 pieces must be placed before initial captures occur.
- During placement, record whether each player forms at least one valid
  three-piece formation and which player forms one first.
- The winner of the previous game places first in the next game.
- The starting-player selection for the first game is unresolved.
- A formation consists of three positions listed in
  [Sha Board Definition](07-Sha-Board-Definition.md); all three must contain
  pieces belonging to the same player.

### Initial captures

Initial captures are resolved only after placement is complete:

1. If both players formed at least one valid formation during placement, each
   earns one initial capture. The player who formed a formation first captures
   first; the other qualifying player then captures once.
2. If only one player formed a valid formation, that player captures once,
   followed by the opponent's normal movement turn.
3. If neither player formed a valid formation, the player who placed second
   receives the initial capture.
4. A player earns at most one initial capture, regardless of how many
   formations they created during placement.
5. Once earned, an initial capture is not revoked if the qualifying formation
   is later broken.
6. If both players qualify, the first player to form captures first, the
   other qualifying player captures second, and the first player to form
   takes the first normal movement turn. If only one player qualifies, their
   opponent takes the first movement turn. If neither qualifies, the player
   who placed second takes the initial capture and the player who placed
   first takes the first movement turn.

These capture-order transitions are approved for the prototype. They are
implemented in Step 03E and remain subject to expert and real-player
validation.

An initial capture removes one opposing piece. The captured position becomes
empty. The capture does not itself award an additional movement turn.

### Normal movement

- Players alternate movement turns.
- A player moves one piece on a movement turn.
- A move must follow one direct connection in the board topology and end on
  an empty playable position.
- Movement is not permitted diagonally, by jumping over a playable position,
  into an occupied position, or across the non-playable centre.
- Movement is permitted only between directly connected positions; see
  [Sha Board Definition](07-Sha-Board-Definition.md).

### Formations and captures during movement

- Completing a new valid formation earns the right to capture one opposing
  piece.
- Restoring a previously broken formation earns another capture.
- An unchanged existing formation does not independently earn another
  capture.
- A player may capture any opposing piece, including one in an existing
  formation.
- The captured position becomes empty.
- Capturing does not grant an additional movement turn; normal alternating
  turns continue.

The specification distinguishes a newly completed or restored formation from
one that remains unchanged. Whether a single move that completes multiple
distinct formations earns one capture or more requires clarification; see
[Unresolved rules](#unresolved-rules).

### Winning conditions

- A player reduced to fewer than three pieces loses.
- A player with exactly three pieces who has no legal move loses.
- A player with exactly three pieces who can make a legal move may continue.
- Normal movement restrictions still apply when a player has exactly three
  pieces.

These confirmed losing conditions are evaluated when normal movement begins
for a player and after a movement or capture hands the turn to the opponent.
A loss completes the game; subsequent actions are rejected. A capture that
reduces a player below three pieces ends the game immediately after that
capture. A capture from four to three does not itself end the game: the
three-piece player's legal movement is checked at their turn boundary.

The specification still does not determine the result for a blocked player
with more than three pieces. The engine leaves the game ongoing and the turn
with that player, exposing a diagnostic rather than skipping a turn or
declaring an outcome. Likewise, a pending capture with no opposing target
remains unresolved and is diagnosed; no target or turn transition is
invented. Under ordinary legal progression, the latter state is unreachable:
initial captures start with all 12 pieces per player, and normal captures
that reduce the target below three complete the game immediately.

### Strategic example: recurring formations

The following is a supplied strategic example, not a guaranteed win condition:

- A player controls C5, E5, B6, F6, and a movable piece at D5.
- Moving D5 to D6 forms B6-D6-F6 and permits a capture.
- Moving D6 back to D5 restores C5-D5-E5 and permits another capture.
- The opponent continues to receive normal turns and may disrupt the plan by
  forming a three-piece formation and capturing a strategically important
  piece.

A detected recurring or "double formation" pattern does not guarantee
victory. The [Step 07B opponent](14-Sha-Computer-Opponent.md) considers
recurrence and possible disruption as strategic preferences. Only the
engine determines the outcome.

## Owner observations pending traditional review

The owner calls temporary blockage **Jare Oodan**. A player may ask for
an opening. The opponent may agree and could form three and capture while
giving a move. Players sometimes agree to concede after placement. Early
competition for corners and avoiding one-sided placement are strategies.
None changes the confirmed three-piece loss, creates a compulsory pass or
adds a concession outcome. See [Jare Oodan analysis](15-Sha-Blocked-Game-Analysis.md).

## Unresolved rules

Confirm who must agree, whether an opening is compulsory or repeatable,
how a capture affects the obligation and how refusal or concession is handled.

The following must be resolved rather than inferred:

- What happens when a player with more than three pieces has no legal move?
- Under what conditions does the traditional game declare a draw?
- How are repeated positions handled?
- How is prolonged gameplay without captures handled?
- How is the starting player selected for the first game?
- What additional edge cases are found in real-player testing?
- Does a single move that completes multiple distinct formations grant one
  capture or a capture for each newly completed formation?
- What happens if an otherwise earned capture has no eligible opposing piece
  to remove?

Until these questions are decided, do not add unsupported win conditions,
draw rules, turn skipping, or movement exceptions.

## Visual design constraints

- Preserve the original 7 by 7 dark-and-light square board design.
- Do not draw connection lines between playable squares. Connectivity is
  game-state data, not a visible board line.
- Coordinates may be shown for debugging or tutorials but are not required in
  normal gameplay.
- Board colours, piece appearance, and optional movement indicators remain
  for UI design.

See [Sha Board Definition](07-Sha-Board-Definition.md) for the playable mask,
connections, and formations.

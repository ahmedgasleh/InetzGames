# Sha Game Rules

## Status and scope

This is the initial functional specification for Sha, the first planned game
in iNetz Games. It documents the rules supplied for Step 02F and does not
implement gameplay.

The rules in **Supplied rules for this specification** are treated as the
confirmed inputs for this documentation step. They have not been independently
verified with traditional-game experts or real players. Items in
**Unresolved rules** remain open and must not be filled in by assumption.
Additional scenarios and tests are described in [Sha Test Scenarios](08-Sha-Test-Scenarios.md).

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
6. After the initial captures, normal alternating movement begins with the
   appropriate next player. The precise next movement actor after the
   two-capture case should be confirmed before implementation.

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

### Strategic example: recurring formations

The following is a supplied strategic example, not a guaranteed win condition:

- A player controls C5, E5, B6, F6, and a movable piece at D5.
- Moving D5 to D6 forms B6-D6-F6 and permits a capture.
- Moving D6 back to D5 restores C5-D5-E5 and permits another capture.
- The opponent continues to receive normal turns and may disrupt the plan by
  forming a three-piece formation and capturing a strategically important
  piece.

A detected recurring or "double formation" pattern does not guarantee
victory. Computer-player planning based on this pattern is only a possible
future strategy, not an approved AI requirement or implemented behavior.

**Possible computer-player strategy (proposal only):** a future AI could
recognize moves that create or restore formations, while also considering
whether the opponent can disrupt the pattern on their normal turn. This is an
unapproved strategic idea, not a rule or a complete AI design.

## Unresolved rules

The following must be resolved rather than inferred:

- What happens when a player with more than three pieces has no legal move?
- Under what conditions does the traditional game declare a draw?
- How are repeated positions handled?
- How is prolonged gameplay without captures handled?
- How is the starting player selected for the first game?
- What additional edge cases are found in real-player testing?
- After both players earn an initial capture, which player takes the first
  normal movement turn?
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

# Sha Mobile Board and Gameplay

## Status and scope

Step 04A added a reusable responsive MAUI board renderer and a developer
preview route; its screenshot has been reviewed and accepted. Steps 04B and
04C add a separate local two-player gameplay page and localized player status
presentation. They use the approved engine actions and do not implement or
resolve gameplay rules in the presentation layer. Open requirements remain as
documented in [Sha Game Rules](06-Sha-Game-Rules.md).

## Components and public API

The renderer is under `src/INetz.Games.Mobile/Games/Sha`:

- `ShaBoardView` is the reusable `GraphicsView` control. Its `BoardState`
  bindable property accepts a `ShaBoardState?`; `ShowCoordinates` is an
  optional bindable property and defaults to `false`. Its `Theme` property
  selects an immutable `ShaBoardTheme`.
- `ShaBoardDrawable` draws the board, optional coordinates, and occupied
  playable positions. It reads `ShaBoardDefinition` and does not use or draw
  `ShaBoardConnectivity`.
- `ShaBoardGeometry` fits a square board into a `RectF` viewport, calculates
  cell bounds, and maps a point to a grid coordinate. Point mapping returns
  any valid grid square, including non-playable squares; callers must check
  `ShaBoardDefinition.IsPlayable` before treating a coordinate as a game
  position.
- `ShaBoardTheme.Default` centralizes the proposed canvas, square, boundary,
  coordinate, piece, and accent colors. This palette is provisional; final
  colors and piece designs remain UI decisions.
- `ShaGameViewModel` owns the current immutable game snapshot and presentation
  state. It submits engine actions, retains the snapshot on rejection, and
  replaces it only after successful results. It also exposes localized phase,
  current-player, outcome, action-error, and diagnostic text.

The row/column convention comes from `ShaPosition`: row and column indexes
are zero-based, row 0 is the top, and column 0 is the left. Human-readable
labels, when enabled, use A1-G7. The view always reserves the same relative
margin, so toggling coordinate labels does not change board cell geometry.
Zero-sized or invalid drawing bounds produce no drawing, and size changes
invalidate the view for a fresh responsive layout.

Board topology is read from the Sha library; the 7 by 7 playable mask is not
duplicated in mobile code. `ShaBoardState` snapshots are immutable. The
mobile project has one new project reference, to `INetz.Games.Sha`; no
packages, target frameworks, engine dependencies, or architecture layers were
added.

## Navigable preview

The existing counter page is preserved and links to registered Shell routes
`ShaBoardPreviewPage` and `ShaGamePage`. The preview remains read-only and
provides:

- An empty board.
- A partial occupied sample with 12 placements.
- A full board with all 24 placements.
- An optional coordinate-label switch.

Occupied samples are produced by submitting legal placements to
`ShaGameEngine` in deterministic playable-position order. No game state is
manufactured, and preview controls do not submit actions after a board is
displayed. Preview labels are supplied by English and Somali resource files.

## Local gameplay page

The gameplay route is separate from the preview. The player-one and player-two
status panels appear above and below the responsive board, respectively.
Each shows a distinct token symbol and localized player name, on-board piece
count, and explicit current-turn or waiting status. The active panel is also
emphasized with a thicker border, so turn state is not conveyed by colour
alone. During placement, the panels show each player's unplaced count and the
page shows total placement progress. Outside placement, a player's captured
count is shown when nonzero.

All counts and active-player state are read from the current immutable
`ShaGameState` and its `ShaPlayer` values; the presentation layer stores no
parallel counters. The page shows an instruction for the current phase. In
normal movement it prompts for a piece, then a legal empty destination after
selection. A pending formation capture explicitly reports that a formation
was completed and asks for an opposing piece. Initial captures retain their
separate engine-provided phase instruction.

Completed games show the engine-reported winner and localized confirmed
outcome reason while retaining the final board and counts. Engine diagnostics
show the unresolved situation without assigning a winner, drawing the game,
skipping a turn, or altering state. Existing localized action-error feedback
remains non-modal. English resources are authoritative for this prototype;
Somali player/status strings are provisional and require native-speaker
review.

The local players must explicitly select which seat starts before pressing
Start. The game then begins empty in placement phase with 12 unplaced pieces
per player. Starting again during an unfinished game prompts for confirmation;
there is no automatic starter choice.

The board remains in the flexible center row between the compact player
panels, phase/status text, and controls. Its existing geometry preserves a
square board while the surrounding layout can wrap controls and text. Long
localized labels wrap rather than being clipped.

The board emits one playable `ShaPosition` for a completed touch or mouse
interaction. It uses `ShaBoardGeometry.TryCreateBoard` both to draw and to hit
test, ignores non-playable squares and points outside the board, and discards
drag gestures beyond its tap threshold. It contains no engine rules:

- Placement taps submit `ShaPlacementAction`.
- Initial and pending captures submit `ShaCaptureAction`.
- During normal movement, tapping an own piece selects it; tapping it again
  clears selection; another own piece changes selection; a destination
  submits `ShaMovementAction`.
- Rejected actions preserve the displayed state. A rejected move retains its
  selected source so another destination can be tried.
- Successful actions replace the immutable snapshot returned by the engine
  and clear stale selection.
- Optional destination markers are queried from the engine and are disabled
  by default. The selected square outline is always independent of that
  setting.
- Completed games and engine-diagnosed unresolved states are read-only. The
  app displays the confirmed winner or the diagnostic; it does not infer a
  draw, skip a turn, or fabricate an outcome.

## Visual and accessibility boundaries

The renderer preserves the alternating light/non-playable and dark/playable
square design, uses centered square cells with consistent size, draws no
movement or formation lines, and only places pieces on occupied playable
squares. Pieces have distinct colors, outlines, and center details so player
identity is not conveyed by hue alone. The palette aims for clear contrast;
formal contrast measurements and user testing have not been performed.

`GraphicsView` provides a single drawable surface rather than individually
accessible squares. Per-position screen-reader descriptions, keyboard or
switch navigation, and interactive touch semantics are not implemented.
These remain to be designed and validated in a later accessibility milestone.
Somali gameplay copy is provisional and requires native-speaker review.

## Manual verification procedure

1. Select `INetz.Games.Mobile` as the startup project and launch the Windows
   target.
2. From Home, open Sha; choose each starter in separate runs and verify the
   active-player indicator follows the engine.
3. Place pieces in alternating turns. Verify both on-board and unplaced
   counts, progress out of 24, and phase instructions update after each
   accepted placement. Complete applicable initial captures and check the
   entitled player's status.
4. Select an own piece and a legal destination; repeat with an illegal
   destination and verify the board, counters, and turn remain unchanged.
   Verify the prompt changes after selecting a piece and test assistance both
   off and on.
5. Complete a formation and verify the capture instruction, active player,
   feedback, captured-piece count, and subsequent turn follow the engine.
6. Reach a confirmed outcome and verify the winner, reason, final board, and
   counts. Inspect unresolved diagnostic states and verify they remain
   read-only without a fabricated result.
7. Attempt a new game during active play and cancel, then confirm restart.
   Verify completed games do not accept input.
8. Resize the window and repeat coordinate-sensitive taps near board edges
   and corners. Verify panels, wrapped text, controls, board proportions,
   palette, and piece markings remain usable.

The same flow should be repeated on mobile-sized Android and iOS displays
when device targets are available.

## Verification

Validation results:

- Mobile Debug build for Step 04C: succeeded for Android, iOS, Mac Catalyst,
  and Windows; zero warnings and zero errors.
- Sha tests: 226 passed, zero failed, zero skipped.
- Full solution Debug build: succeeded; zero warnings and zero errors.
- Full solution tests: 229 passed, zero failed, zero skipped.
- NuGet vulnerability audit: no vulnerable packages reported across all
  twelve projects.
- `git diff --check`: passed.

Step 04A's screenshot was reviewed and accepted. Steps 04B and 04C have not
received runtime interaction testing. The Step 04C launch attempt again
reported that no startup project was configured and required selecting
`INetz.Games.Mobile`; the application was not launched. Layout, touch mapping,
and gameplay presentation have not been manually verified.
Successful compilation and engine tests do not establish correct UI
interaction. There is no MAUI UI test project in the existing solution, so
the player-panel, counter, phase-prompt, and outcome presentation checks remain
on the manual checklist rather than being reported as automated UI tests.

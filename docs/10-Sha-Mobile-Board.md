# Sha Mobile Board and Gameplay

## Status and scope

Step 04A added a reusable responsive MAUI board renderer and a developer
preview route; its screenshot has been reviewed and accepted. Step 04B adds a
separate local two-player gameplay page. It uses the approved engine actions
and does not implement or resolve gameplay rules in the presentation layer.
Open requirements remain as documented in [Sha Game Rules](06-Sha-Game-Rules.md).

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

The gameplay route is separate from the preview. It presents current player,
phase instruction, piece counts, outcome or unresolved diagnostic, the
responsive board, and optional movement assistance.

The local players must explicitly select which seat starts before pressing
Start. The game then begins empty in placement phase with 12 unplaced pieces
per player. Starting again during an unfinished game prompts for confirmation;
there is no automatic starter choice.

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
   empty placement board begins with that player's turn.
3. Place all 24 pieces in alternating turns. Verify occupied and light
   squares do not accept placements, then complete each applicable initial
   capture before movement begins.
4. Select an own piece and a legal destination; repeat with an illegal
   destination and verify the board and turn remain unchanged. Test changing
   and clearing selection with assistance both off and on.
5. Complete a formation, capture an opposing piece, and verify turn/phase
   changes follow the engine. Verify a piece in an opposing formation remains
   a legal capture target.
6. Attempt a new game during active play and cancel, then confirm restart.
   Verify completed games do not accept input.
7. Resize the window and repeat coordinate-sensitive taps near board edges
   and corners. Verify the original board palette and square proportions.

The same flow should be repeated on mobile-sized Android and iOS displays
when device targets are available.

## Verification

Validation results:

- Mobile Debug build: succeeded for Android, iOS, Mac Catalyst, and Windows;
  zero warnings and zero errors.
- Sha tests: 226 passed, zero failed, zero skipped.
- Full solution Debug build: succeeded; zero warnings and zero errors.
- Full solution tests: 229 passed, zero failed, zero skipped.
- NuGet vulnerability audit: no vulnerable packages reported across all
  twelve projects.
- `git diff --check`: passed.

Step 04A's screenshot was reviewed and accepted. Step 04B's runtime interaction
testing remains pending: the MAUI debug integration reported that no startup
project was configured and required selecting `INetz.Games.Mobile`. The
application was not launched, so touch mapping and gameplay behavior have not
been manually verified. Successful compilation and engine tests do not
establish correct UI interaction.

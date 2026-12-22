# Sha Mobile Board Preview

## Status and scope

Step 04A adds a reusable, responsive MAUI board renderer and a developer
preview route. The view renders only the approved 7 by 7 board squares and
occupancy supplied as an immutable `ShaBoardState`. It does not implement
placement, movement, capture, selection, turn management, game start, or any
other gameplay interaction. The game rules and open requirements remain as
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

The existing counter page is preserved and links to the registered Shell
route `ShaBoardPreviewPage`. The preview provides:

- An empty board.
- A partial occupied sample with 12 placements.
- A full board with all 24 placements.
- An optional coordinate-label switch.

Occupied samples are produced by submitting legal placements to
`ShaGameEngine` in deterministic playable-position order. No game state is
manufactured, and preview controls do not submit actions after a board is
displayed. Preview labels are supplied by English and Somali resource files.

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
These must be designed and validated during the gameplay UI milestone.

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

Windows runtime and visual validation were attempted but could not start:
the MAUI debug integration reported that no startup project is set and
requires the user to select one through the .NET MAUI extension status bar or
command palette. No runtime or visual result is claimed. After selecting
`INetz.Games.Mobile` as the startup project, launch again on the local Windows
target and check the empty, partial, and full boards, coordinate toggle,
centered square geometry, and counter-to-preview navigation.

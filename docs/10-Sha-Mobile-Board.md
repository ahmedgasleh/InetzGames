# Sha Mobile Board and Gameplay

## Status and scope

Step 04A added a reusable responsive MAUI board renderer and a developer
preview route; its screenshot has been reviewed and accepted. Steps 04B and
04C add a separate local two-player gameplay page and localized player status
presentation. Step 04D adds application-wide English/Somali selection and
runtime resource refresh. Gameplay uses the approved engine actions and does
not implement or resolve rules in the presentation layer. Open requirements
remain as documented in [Sha Game Rules](06-Sha-Game-Rules.md).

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
- `ILocalizationService` applies `en` or `so`, resolves saved/device language
  preferences, provides shared application strings, and raises a language
  change event for visible pages.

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

## Application language selection

The shared localization service lives under
`src/INetz.Games.Mobile/Services/Localization`. It uses .NET `CultureInfo`
and the app's two resource sets, without an external localization package.
`Resources/Localization/AppResources.resx` is the English fallback and
`AppResources.so.resx` contains Somali home/settings strings. The existing Sha
resources remain under `Resources/Strings`; all game-engine identifiers and
types remain language-independent.

On startup, a valid saved preference is applied first. If none is available,
the device's preferred UI culture is inspected; `en-*` and `so-*` cultures map
to the supported base language, while unsupported or malformed preferences
fall back to the device language and then English. A malformed stored value is
removed. This does not change the operating-system language. Choosing a
language in Settings saves `en` or `so` with MAUI Preferences, so it works
offline and is restored on later launches.

Settings is reachable from Home, the board preview, and gameplay. It uses
normal Shell navigation for return navigation. Visible screens refresh their
localized labels when the culture changes; a page returning from Settings
refreshes on appearance. `ShaGameViewModel` re-notifies localized properties,
and feedback retains a resource key rather than the old translated string.
Language changes therefore do not replace the game page or its ViewModel and
preserve the immutable Sha state, board occupancy, current player, phase,
selected piece, pending capture, outcome, and diagnostics.

Shared application strings belong in `AppResources`; game-specific strings
should remain in their feature resource sets. Future game modules should
reuse the service/current UI culture rather than placing translations or
language decisions in an engine. The provisional Somali resources and review
status are listed in [Somali Translation Review](11-Somali-Translation-Review.md).

## Navigable preview

The existing counter page is preserved and links to registered Shell routes
`ShaBoardPreviewPage` and `ShaGamePage`. The preview remains read-only and
provides:

- An empty board.
- A partial occupied sample with 12 placements.
- A full board with all 24 placements.
- An optional coordinate-label switch.
- A Settings route for changing the app language.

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
outcome reason while retaining the final board and counts. The Play Again
action uses only that completed outcome's confirmed winner as the next
starting player. It creates a new immutable state with an empty board, 12
unplaced pieces per player, and fresh capture and outcome state; the engine
player identity and its visual piece ownership remain unchanged. No rematch
is started automatically.

Engine diagnostics show the unresolved situation without assigning a winner,
drawing the game, skipping a turn, or altering state. Existing localized
action-error feedback remains non-modal. English resources provide the
fallback/source text, while Somali player/status strings remain provisional
and require native-speaker review; see
[Somali Translation Review](11-Somali-Translation-Review.md).

Before a first game, the local players explicitly select which seat starts.
The game then begins empty in placement phase with 12 unplaced pieces per
player. Starting a new game during active play, including an unresolved
diagnostic state, prompts for confirmation. Cancel preserves the current
state. Confirming abandons the current game without recording a result and
returns to starter selection; a fresh game is created only after the players
choose a starter. A completed game instead offers Play Again, which uses the
confirmed previous winner. The UI does not infer a starter from an abandoned
or unresolved game.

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
   counts. Verify the board is read-only and Play Again is available.
7. Complete separate games with PlayerOne and PlayerTwo as winners. For each,
   select Play Again and verify that the confirmed winner becomes the starter,
   both player identities and piece ownership remain unchanged, the board is
   empty, both players have 12 unplaced pieces, and old captures, selection,
   diagnostics, and outcome feedback are cleared.
8. During active play, attempt New Game and cancel. Verify the complete game
   state, board, selected piece, turn, and pending capture are unchanged.
   Confirm New Game and verify the abandoned game has no result, both starter
   choices are available, and no new board state is created until one player
   is explicitly selected and Start is pressed.
9. Inspect unresolved diagnostic states and verify they remain read-only,
   show no winner or draw, and cannot offer a winner-based rematch. Confirm
   New Game and verify explicit starter selection is required.
10. Resize the window and repeat coordinate-sensitive taps near board edges
   and corners. Verify panels, wrapped text, controls, board proportions,
   palette, and piece markings remain usable.
11. From Home, open Settings and switch between English and Soomaali. Verify
   page titles, Shell navigation, home labels, preview controls, player
   indicators, instructions, errors, outcomes, and diagnostics update.
12. Start a Sha game, place pieces, and select a piece. Open Settings from the
    gameplay page, change the language, then return. Verify the board,
    current player, phase, counters, selected piece, and any pending capture
    remain unchanged while the copy refreshes.
11. Close and reopen the app and confirm the manually selected language is
    restored. Check both languages on mobile-sized layouts for clipping or
    overlap.

The same flow should be repeated on mobile-sized Android and iOS displays
when device targets are available.

## Verification

Validation results for Step 04D:

- Mobile Debug build: succeeded for Android, iOS, Mac Catalyst, and Windows;
  zero warnings and zero errors.
- Full solution Debug build: succeeded; zero warnings and zero errors.
- Full solution tests: 229 passed, zero failed, zero skipped, including all
  226 Sha tests.
- NuGet vulnerability audit: no vulnerable packages reported across all
  twelve projects.
- Resource audit: all 15 shared application and 59 Sha keys have Somali
  counterparts; no missing, extra, or empty values and no formatting
  placeholder mismatches.
- `git diff --check`: passed.

The existing solution has no mobile UI test project. The Sha engine tests
remain language-independent; language resolution, page refresh, preference
restoration, and state-preservation interaction are not automated UI tests.

Step 04A's screenshot was reviewed and accepted. Steps 04B, 04C, and 04D have
not received runtime interaction testing. The Step 04D MAUI launch attempt
reported that no startup project was configured and required selecting
`INetz.Games.Mobile`; the application was not launched. Language switching,
saved-preference restoration, gameplay-state preservation, responsive layout,
and touch interaction have not been manually verified. Successful
compilation and engine tests do not establish correct UI behavior.

To unblock Windows verification, set `src/INetz.Games.Mobile` as the startup
project in Visual Studio, select the Local Machine/Windows target, and start
debugging. In VS Code, select `INetz.Games.Mobile` using the .NET MAUI
extension's startup-project status bar or command-palette command, select the
Windows target, and launch the app. Then execute the manual checklist above.
## Step 07D-1 local controls

In [computer setup](20-Sha-Offline-Computer-Gameplay.md) select the level,
piece marker and starter. The board appears on start. The same renderer
shows both modes. During selection the status identifies the computer phase
and the board ignores taps. Settings and New Game remain available.

Starter buttons disappear during play. Request a Move appears under the
blocked prompt. Concede shares the wrapping footer with Settings and New
Game after placement. The page scrolls when the player panels, prompts,
250-unit minimum board height and controls exceed the viewport. Board
drawing and hit testing are unchanged. The ViewModel also ignores blocked
taps if an event reaches it. Native interaction and layout still need the
[device replay](19-Sha-Jare-Oodan-Mobile-Integration.md).

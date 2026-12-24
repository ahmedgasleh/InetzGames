# Step 07D-1 · Local Sha on one device

The page displays the immutable engine result. The two people sharing the
device identify their own seats. The app does not authenticate them.
[Engine decisions and exceptions](17-Sha-Jare-Oodan-and-Concession.md)
apply unchanged. This replay uses local two-player mode.
In [computer games](20-Sha-Offline-Computer-Gameplay.md) only the human
can confirm their own concession. Computer requests and opening turns use
the same engine actions without the shared-device seat dialog.

| State | Interaction |
| --- | --- |
| Placement | Select an empty position. No concession. |
| Initial or ordinary capture | Tap an opposing piece. CapturePiece decides legality. |
| Normal movement | Select a piece and destination. Assistance uses the engine's destination query. |
| AwaitingDecision | The bold Jare Oodan prompt identifies the blocked seat. Ignore board input. Request a Move submits RequestOpening for that seat once. |
| OpeningMovement | The helper makes one MovePiece action. Assistance remains optional. No successful-opening filter. |
| OpeningCapture | The helper chooses any engine-legal capture. Wait for CapturePiece before returning control. |
| Targetless capture diagnostic | Show the diagnostic and lock the board. No automatic result. |
| Completed | Announce winner and reason, disable play and offer Play Again. Only concession changes the displayed pieces. |

An accepted action clears selection. Rejected actions keep state and show
localized feedback. A request leaves pieces untouched. Follow the resulting
turn even when the same player needs to request again. No automatic request.
Settings refreshes text without starting a game.

During active post-placement play either seat can choose Concede, select
their own name and confirm the named opponent's victory. Dismiss either
dialog to keep the game. Only one prompt chain can run. A changed state
invalidates the reply. New Game separately confirms abandonment without a win.

## Traditional surrender

The product owner described collecting one's remaining pieces to declare
surrender. After the engine confirms concession, DisplayBoard immediately
shows only the winner's original positions. GameState.Board and BoardState
retain both colors. The losing panel reports the collected count separately
from captures. Cancelling keeps the original view. Ordinary wins show both
colors. Play Again derives its display from the new position, with no
animation or delayed cleanup.

## Windows and Android replay

Run each branch from a fresh local game with Player 2 (red) first.
Tap left to right, alternating red and ivory automatically.

```text
A7 G1 G7 A1 C5 E5 C3 F6 B2 F2 B6 E3
D5 G4 A4 D6 C4 D3 D7 E4 F4 D1 B4 D2
```

Red captures E4, then ivory captures F4. Expect 11 each. Try tapping D5.
Expect no selection, winner or movement. Check both actions and the red
prompt. Switch languages in Settings and return.

1. Request twice rapidly. Expect one ivory turn. Try assistance off and on.
   Move E5 to E4. Red moves D5 to E5. Ivory moves G4 to F4, making
   F2-F4-F6. Capture C3. Red should move normally with ten pieces.
2. Instead, immediately after the request move G4 to F4. This exercises
   opening capture. Switch language before capture. Try F4 (invalid), then
   C3. Check the next red prompt against the engine. On a repeat block
   confirm the same actions reappear and no request happens automatically.
3. Try Concede from the decision and separately with an opening piece
   selected. Cancel and compare board, selection, counts and instructions.
   Repeat, confirm and check the other seat wins by concession. Play Again
   must start that winner on an empty board with 12 each, no selection or
   opening and the same language. Repeat with seats reversed and compare
   with both ordinary loss reasons. Test New Game cancellation separately.

On narrow screens check wrapping, vertical scrolling, all corners, tap
alignment and access to the bottom controls in both languages. Record build,
OS, language, seat, moves and screenshots in the [verification log](12-Sha-Offline-Prototype-Verification.md).

## Evidence and limits

Windows Debug launched. The Somali starter screen and placement at 2/24
were observed during user interaction. A later ordinary formation prompt
asked Player 2 to capture with 10 ivory and 11 red on the board. Is dhiib
and Ciyaar cusub were separate controls. No Android device appeared in ADB.
The decision, both opening branches, dialogs, outcomes, rematches, portrait
layout and live language change remain unverified on devices. The linked
ViewModel tests exercise engine routing and translated resources without
native controls. They do not verify layout or native dialogs. Somali needs
native Sha review.

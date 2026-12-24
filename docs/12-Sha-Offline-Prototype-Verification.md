# Sha Offline Prototype Verification

## Status

Step 05C carries forward the Step 05B checklist. Use a separate environment
record per run. Automated tests do not establish UI behavior. For player
sessions use the [experienced-player guide](13-Sha-Experienced-Player-Testing.md).

### Android evidence supplied by the product owner

The owner reported a screenshot showing successful launch and correct mobile
board rendering. Ten ivory pieces remained. All three remaining red pieces
(D1, G1 and A7) were blocked. The game automatically declared PlayerOne the
winner and correctly gave the reason that the opponent had three pieces and
no legal move. Play Again was visible. Its execution and the preceding moves
were not observed. Device model, OS version, build and capture date were
not supplied. Repeat these checks on the evaluation build.

The application has previously required selecting `INetz.Games.Mobile` as
the MAUI startup project before launch. If the IDE reports no startup project,
select the existing mobile project and Windows or Android target; do not
recreate the solution or projects.

## Environment record

| Field | Record |
| --- | --- |
| Session code and date | Not run |
| Commit or working-tree revision | Not run |
| IDE and version | Not run |
| Target device/emulator and OS | Not run |
| Selected language | Not run |
| Result and notes | Not run |

## Windows and Android launch

For each available target:

1. Select `INetz.Games.Mobile` as the startup project and launch the app.
2. Verify Home opens, Sha routes to the existing game page, and Settings
   remains accessible through the existing application navigation.
3. Repeat on Windows Local Machine and an Android device or emulator when
   available. Record unavailable targets as not run rather than passed.

## Board and complete-game interaction

1. Check the original alternating light/dark board, ivory and terracotta
   pieces, player panels, responsive square layout, and absence of visible
   connection lines.
2. Resize the Windows window through narrow and wide layouts. On Android,
   check the available screen sizes and orientations. Verify text wraps,
   controls remain reachable, and the board remains square and tappable.
3. Start games separately with PlayerOne and PlayerTwo. Place all 24 pieces
   in alternating turns. Verify board occupancy, the two 12-piece
   allocations, turn indicators, placement progress, and phase prompts.
4. Include placements that make both players form a valid three-piece
   formation, in either first-formation order. Verify initial captures follow
   the engine's entitlement and ordering. Repeat with only one qualifying
   player, and with neither qualifying to exercise the documented fallback.
5. In normal movement, verify own-piece selection, legal connected moves,
   rejected movement without state loss, capture prompting, a completed
   capture, and the next turn. Verify a new formation can earn a capture
   again after being broken and restored. Check that capturing a piece in an
   existing formation is allowed by the engine.
6. Exercise a recurring double-formation strategy. Verify each newly formed
   formation permits its engine-reported capture and that the opposing player
   continues to receive normal turns; do not treat the strategy as a
   guaranteed win.
7. Reach confirmed completed outcomes for each possible winner. Verify the
   winner and reason come from the engine, final board and piece counts stay
   visible, and board interaction is disabled.

## Rematch and restart lifecycle

1. After a PlayerOne win, choose Play Again. Verify PlayerOne starts the new
   placement phase. Repeat after a PlayerTwo win and verify PlayerTwo starts.
2. For each rematch, verify the board is empty, both players have 12 unplaced
   pieces, identities and visual piece ownership are unchanged, and the
   previous outcome, capture entitlement, pending capture, selection, and
   diagnostic feedback do not carry over.
3. During an active game, invoke New Game and cancel. Verify the entire
   current snapshot and presentation remain unchanged, including board,
   current player, selected piece, and any pending capture.
4. Invoke New Game again and confirm. Verify the old game is abandoned
   without a winner or loss, the board is not replaced with a fresh game yet,
   and the starter must be explicitly selected before starting.
5. Repeat confirmation and cancellation while awaiting a Jare Oodan decision.
   Verify there is no winner-based rematch, inferred draw, turn skip, or
   automatic board change.

## Language and saved preference

1. Switch between English and Soomaali from Settings. Check navigation,
   player/status panels, phase instructions, errors, confirmed outcomes,
   restart confirmation, Play Again, and previous-winner feedback.
2. Change language during an active game with a selected piece and during a
   pending capture. Verify the language changes but the game, selection,
   current player, board, and entitlement are preserved.
3. Change language on a completed game. Verify its final board and confirmed
   outcome remain unchanged and Play Again still uses the same winner.
4. Close and relaunch the app after selecting each language. Verify the saved
   preference is restored. Check for clipping or overlap on small layouts.
5. Somali text is provisional. Record terminology or phrasing concerns for
   native-speaker review rather than silently treating translation as
   approved.

## Step 07D-1A · Is Dhiib

Use the [11 versus 11 replay](19-Sha-Jare-Oodan-Mobile-Integration.md#windows-and-android-replay).
Record both colors' positions and capture counts. Cancel and compare.
Confirm once for each seat in separate games. Check that all 11 surrendered
pieces disappear, the other 11 stay put and each capture count stays at one.
Try tapping, switch languages, then check Play Again clears the surrender
label, restores 12 each and starts the winner. Compare both ordinary wins.
Record device evidence separately from automated ViewModel results.

## Seed 31 and Jare Oodan mobile verification

Keep the earlier two-human results separate from the
[computer runtime evidence](20-Sha-Offline-Computer-Gameplay.md#runtime-evidence).
Windows Advanced placement was observed. Android computer play remains untested.

Use the recorded legal action sequence in
[Sha Engine Integration - Reproduced unresolved blocked state](09-Sha-Engine-Integration.md#reproduced-unresolved-blocked-state).
After the final initial captures the engine awaits PlayerTwo's decision
with 11 pieces. The old blocked diagnostic is retired. Also run the
[owner replay and alternate branches](19-Sha-Jare-Oodan-Mobile-Integration.md).

Verify localized status, Request a Move,
opening player instructions, capture and repeat requests. Check voluntary
concession confirmation and cancellation, retained counts, concession reason
and winner-first Play Again. New Game must still abandon without a result.
See [engine transitions](17-Sha-Jare-Oodan-and-Concession.md).

## Offline operation

On each target with connectivity already unavailable, cold-launch the installed
app, open Sha, complete a local game, start a rematch and change language.
Record any network prompts, stalls or unavailable controls and the last action.

## Results

| Manual scenario | Windows | Android |
| --- | --- | --- |
| Launch and board rendering | Launched, partial board visible in Somali | Observed by owner |
| Home navigation, resizing or rotation and touch interaction | Not run | Not run |
| Placement and initial captures | Observed 2/24 only, one each | Not run |
| Movement, recurring formation and capture | Somali Player 2 formation capture prompt observed at 10 ivory and 11 red, recurrence unverified | Not run |
| Blocked three, PlayerOne win, reason and Play Again visibility | Not run | Observed by owner |
| Other outcomes and final board input lock | Not run | Not run |
| Winner starts rematch after PlayerOne win | Not run | Not run |
| Winner starts rematch after PlayerTwo win | Not run | Not run |
| Restart cancellation and confirmation | Not run | Not run |
| Seed 31 status, request, opening and retry | Not run | Not run |
| Concession, reason and winner-first rematch | Not run | Not run |
| Active and completed game language switching | Not run | Not run |
| Language preference after relaunch | Not run | Not run |
| Offline operation | Not run | Not run |

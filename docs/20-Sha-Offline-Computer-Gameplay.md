# Step 07D-2 · Offline Sha against the computer

## Start a game

Open Play Sha. Local two-player keeps Player 1 and Player 2 and the
shared-device concession dialog. For Play against computer, choose a
difficulty and your pieces. Ivory rings are Player 1, red dots Player 2.
The opposite seat belongs to the computer. Choose You or Computer to start,
then Start game. Changing the setup clears the starter choice. No first
starter is inferred. Setup defaults to local play, Beginner and ivory.

| Level | ShaOpponentFactory policy |
| --- | --- |
| Beginner | Basic, fresh random seed per game |
| Intermediate | Strategic |
| Advanced | Advanced, Standard search (depth 3, 192 nodes) |

These labels are provisional. CornerAware remains available separately in
the library. No new policy, difficulty tuning or device-specific budget is
part of this change.

## Session lifecycle

ShaGameViewModel owns the seats, difficulty, starter, immutable state and
session generation. The page calls it on the UI context. Each game gets
one opponent. While it is current the board ignores human taps, including
placement and capture. A localized status identifies the phase and level.
Fast actions can finish before a thinking message paints. There is no delay.

1. Check completion, diagnostics, active seat, pause and failure status.
   Reserve one selection loop. Capture the current state and generation.
2. Run one synchronous selection on a worker. A semaphore serializes calls
   even when a previous Basic or Strategic call is finishing. Advanced
   receives the cancellation token directly.
3. Resume on the UI context. Check cancellation, generation, snapshot
   identity, current seat and proposed actor. Submit only placement,
   movement, capture or opening request through the production engine.
4. Update bindings from a successful result, clear selection and check the
   next seat again. Initial captures, formations and opening captures can
   require consecutive actions. A missing, rejected or failed proposal
   preserves the state. Retry explicitly or use New Game. A diagnostic
   keeps its own prompt. No automatic loss, pass, draw or retry occurs.

Restart and concession prompts pause work. Cancellation resumes the same
position. New Game confirmation abandons without a result. Session changes,
navigation away and disposal invalidate pending proposals. An old result,
including a cancelled Advanced fallback, cannot enter the replacement game.
Settings keeps the session live, so a turn may finish while viewing Settings.
Returning refreshes localized strings without restarting the game or repeating
a submitted move. The game lives in memory only.

## Blocked seats and completion

A blocked computer requests through its policy. The human sees the request
and makes one legal opening turn, including any capture. A blocked human
can request or concede. The computer can then move and capture. Follow
the resulting state even when another request is needed. Legal captures
remain unrestricted by any successful-opening preference.

Concede in computer mode always asks about the human seat. Confirmation
awards the computer the win. Both ordinary loss conditions and concession
retain final counts and board. Play Again keeps seats, level and mode,
creates an empty board with 12 pieces each and starts the winner. A computer
winner can place immediately, so the first visible count may already be one.

## Device checklist

On Windows and Android record OS, build, language, level, starter, seat,
positions, observed selection latency and any input stalls. Repeat offline
and on narrow portrait screens. Check wrapping and the bottom controls.

- Play both colors and both starters at all levels. Try rapid taps during
  selection. Check only one computer placement per ordinary turn.
- Complete placement, initial captures, movement and earned captures.
  Check both Jare Oodan directions, opening captures and repeated requests.
  Record the actual moves. The [local replay](19-Sha-Jare-Oodan-Mobile-Integration.md)
  gives a comparison position. Live policies need not reproduce it.
- Switch languages during human placement, search, pending capture, a
  blocked turn, opening capture and completion. Verify labels, counts, seats,
  level and exactly one application of any pending action.
- During search try cancelling New Game, confirming New Game and leaving
  the page. Start a different game. Watch for old moves or stale feedback.
- Cancel then confirm concession. Check both ordinary outcomes and both
  rematch starters. Confirm local two-player still offers either seat.

## Runtime evidence

Windows Debug showed local and computer choices, all three levels and
disabled Start until a starter was selected. In English, Advanced as red
started with one placement, leaving 11 unplaced and ivory to act. The
first refreshed view already showed that move. No precise search time
was measured. Subsequent user play showed 7 and 11 placements, then an
ivory capture prompt with 11 ivory and 12 red. Later normal movement showed
10 ivory and 11 red, with losses of two and one respectively. The session
was left under user control. This establishes capture progression, without
a trace of every intermediate action.

Beginner and Intermediate play, human first, blocked turns, concession,
rematch, interruption and language changes during search, portrait behavior
and disconnected operation still need native checks. ADB listed no Android
device. Automated ViewModel tests cover all three real policies for opening
placements and controlled opponents for deterministic lifecycle and Jare
scenarios. They do not measure native rendering or phone performance.
Somali terminology awaits native review.

## Future server authority

A later host could send a proposed action with a game ID and expected
revision. The server would authenticate the seat, serialize requests,
reject duplicates and validate with the same engine. The client would
display accepted snapshots and discard stale replies. Local generation
checks alone provide no remote authority. No transport is implemented.

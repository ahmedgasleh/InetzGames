# Sha Jare Oodan and voluntary concession

## Authority and scope

Step 07C-2 implements the product owner's **Option A**. Continue unless
the blocked player voluntarily concedes. An opening request must be granted.
The label supersedes the lettered alternatives in the [historical
study](15-Sha-Blocked-Game-Analysis.md), where Model A meant stop unresolved.
These are approved digital decisions. Phase 06 validation of traditional
practice remains pending.

| ID | Digital behavior |
| --- | --- |
| J01 | At a normal movement boundary, more than three pieces and no move puts that seat in Jare Oodan. |
| J02 | Keep the decision with the blocked player. They may request help or concede. |
| J03 | A suggestion is social only. There is no forced surrender or suggestion action. |
| J04 | A valid request immediately grants the opponent exactly one opening movement. No acceptance or refusal step exists. |
| J05 | A newly completed or restored line earns the same capture as ordinary movement. |
| J06 | After the move and any owed capture, evaluate the original player's turn. Resume when mobile. |
| J07 | If still blocked above three, return to the decision. Each additional opening requires a new request. |
| J08 | Voluntary post-placement concession awards the opposite seat a confirmed victory. |
| J09 | The confirmed winner starts a fresh rematch, including after concession. |
| J10 | Fewer than three pieces or three without a move still lose automatically. These checks take precedence. |

## Turn transitions

~~~text
Last initial capture / quiet move / completed pending capture
                         |
                         v
              Normal movement boundary
                 |-- below three ------------------> Completed
                 |-- three with zero moves --------> Completed
                 |-- above three with zero moves --> AwaitingDecision
                 +-- otherwise --------------------> normal play
~~~

~~~text
AwaitingDecision (blocked seat)
    |-- voluntary concession --> Completed (opponent wins)
    +-- RequestOpening --> OpeningMovement (other seat)
                            |-- quiet move -----------+
                            +-- new/restored line     |
                                  |                   |
                                  v                   |
                            OpeningCapture            |
                            (same helper)             |
                                  | CapturePiece      |
                                  v                   v
                          Original seat's movement boundary
                          --> resume / new decision / confirmed loss
~~~

No request is implicit. Placement, an unfinished initial capture sequence
and a pending capture cannot enter a decision. A turn that earns a capture
keeps the helper current. A second move before that capture is rejected.
The return seat is the helper's opponent in this two-seat game. No board
edits, jumps, diagonal movement or extra capture rights accompany a request.

## Public contract

All operations return ShaActionResult. On rejection the result retains the
original state. Use stable error identifiers in localized host resources.

| API | Meaning |
| --- | --- |
| ShaGameState.JareOodan | Immutable ShaJareOodanStatus, separate from the established phase. |
| BlockedPlayer / OpeningPlayer | Nullable seat IDs, derived from status and current player. Both absent outside the interaction. |
| ShaRequestOpeningAction(actingPlayer) | A request from the blocked seat only. Submit via ShaGameEngine.RequestOpening(state, action). |
| ShaConcedeAction(actingPlayer) | The actor surrenders their own seat. Submit via ShaGameEngine.Concede(state, action). |
| ShaGameOutcomeReason.Concession | Stable reason 3. Winner is opposite the conceding seat. |
| MovePiece / CapturePiece | Existing legal queries and operations handle the entire opening. |

| Status | Phase | Current seat | Pending capture |
| --- | --- | --- | --- |
| None | Any ordinary phase or Completed | As defined by phase | Only in ordinary PendingCapture |
| AwaitingDecision | NormalMovement | Blocked | None |
| OpeningMovement | NormalMovement | Helper | None |
| OpeningCapture | PendingCapture | Helper | Helper |

The snapshot derives a decision from the engine's existing legal destinations.
Only engine transitions mark an opening. Keep the returned state intact.
Reconstructing just board and phase would lose opening context. An invalid
request returns IncorrectGamePhase outside a decision, WrongPlayer for the
other seat during a decision, or GameCompleted after a result. A pending
move attempt returns CapturePending. The old BlockedMovementRuleUnresolved
enum value remains for source compatibility and is no longer emitted.
PendingCaptureTargetsUnavailable remains unresolved.

### Concession and rematch

The implementation interprets voluntary post-placement concession as either
seat withdrawing itself, including off-turn, during initial capture, ordinary
play, a pending capture or any opening status. A caller cannot nominate a
different loser in the action. The host must verify who owns the acting seat.
Placement rejects concession with IncorrectGamePhase. A completed game rejects
all gameplay actions with GameCompleted.

The completed state keeps the same board, both player allocations, starter
and initial entitlement history. The loser is current, the pending capture
and opening context clear, and the opponent wins. No piece disappears.
Use ShaGameState.CreateNew with the accepted Outcome.Winner, just as the
existing winner-first rematch does. Restart, New Game, abandonment, exit,
silence, disconnect and timeout never submit concession.

## Opening quality and decision still required

The proposed mandatory filter would keep only complete continuations that
restore mobility or produce a confirmed outcome when at least one exists.
For a movement that earns a capture, assess each permissible target before
judging success. If no branch succeeds, another request may be needed.

**The filter is not enforced.** In the seed 1 case with PlayerOne starting
and playing Strategic against Basic, action 27 leaves PlayerTwo blocked.
After the request, A1 to D1 earns a capture. Taking B2 restores play.
Taking A4 is also legal and leaves PlayerTwo blocked again. Forbidding A4
would narrow the approved capture rule. Option A requires an opening turn
and expressly permits another request. Separate owner approval is required
before restricting either movements or targets. In the historical 90 cases,
all complete choices restored mobility in 72, leaving 18 with mixed results.

Basic samples restoring branches first, falling back to ordinary legal
choices if none succeed. Strategic retains its existing weights and low
nonterminal score for a further block. It evaluates earned capture
continuations and still returns one action per call. Both request help
when blocked and neither chooses concession. This preference does not
bind human play or guarantee termination. The synthetic four-empty-corner
position still needs two requests. Its full-game reachability is unknown.

## Production replay

Use the [12-round owner placement](15-Sha-Blocked-Game-Analysis.md#owner-replay).
Red is PlayerTwo and starts. Red captures E4, White captures F4. Both have
11 pieces. Red has zero moves. White moving before the request fails with
WrongPlayer. Red requests help and White now has five legal moves. The board
and counts have not changed.

1. White E5 to E4 opens E5. Red resumes and moves D5 to E5.
2. White G4 to F4 forms F2-F4-F6 and captures C3. Red has ten pieces,
   White eleven. This is an ordinary capture after the opening ended.
3. Red C5 to D5 permits White G1 to G4, forming E4-F4-G4. White captures
   B6. Red D5 to C5 permits White G4 to G1, restoring A1-D1-G1 and earning
   another capture.
4. Alternatively Red G7 to G4 immediately after losing C3 denies that route.
   No checkmate is inferred.

JareScenarioTests uses production actions from an empty board, checks every
cell and player counts, preserves prior snapshots and verifies turn ownership.
No seat swapping is used for this replay.

## Regression changes

- ShaGameOutcomeEvaluatorTests now expects an ongoing decision and a null
  diagnostic above three. Existing automatic-loss and missing-target tests remain.
- ShaGameplaySimulation and ShaGameIntegrationTests classify seed 31 at
  action 26 as JareOodanDecision. The historical runner stops there to preserve
  its replay. ShaComputerOpponentTests now expects a legal request there.
- StrategicShaComputerOpponentTests retains the playable alternative preference
  but expects a request on the blocked branch. ShaStateInvariantAssertions
  includes opening context in snapshot comparisons.
- ShaOpponentBenchmarkTests and JareBenchmarkTests retain the historical
  first-block cutoff. JareAnalysis uses the decision marker for classification
  and a real request for probes. Its separate seat view is only for comparative
  mobility queries. JareScenarioTests replaces hypothetical permission with
  mandatory grants, including the synthetic two-request case.
- OpeningAndConcessionTests covers rejection, both seats, immutability,
  voluntary completion, winner-first restart, and restoring versus repeating
  capture branches. OpeningBenchmarkTests continues through every decision
  without imposing historical result counts.

## Post-approval benchmark

~~~powershell
dotnet test tests/INetz.Games.Sha.Tests/INetz.Games.Sha.Tests.csproj --configuration Debug --filter FullyQualifiedName~OpeningBenchmarkTests --logger "console;verbosity=detailed"
~~~

Cross seeds 1–25 with both starters and both left-seat assignments. Basic on
the left uses seed + 1000, Basic on the right uses the seed. Strategic is
deterministic. Repeated seeds in self-play and mirrored assignments are not
independent observations. Count every request, placement, movement and capture
towards the 500-action **test-only** cap. A cap confers no game result.

Each row represents 100 starts. Historical results are the Step 07C-1
first-block runs, including the Step 07B Strategic vs Basic comparison.
Win pairs are left/right. All three new rows had 50 PlayerOne and 50
PlayerTwo wins, zero concessions, zero limits and zero unresolved diagnostics.

| Match | Historical completed / blocked | New completed | Below three wins | Three blocked wins | Actions / mean | Captures |
| --- | --- | ---: | --- | --- | --- | ---: |
| Basic vs Basic | 68 / 32 | 100 | 52/48 | 0/0 | 17178 / 171.78 | 1298 |
| Strategic vs Basic | 10 / 90 | 100 | 64/0 | 36/0 | 6234 / 62.34 | 996 |
| Strategic vs Strategic | 100 / 0 | 100 | 50/50 | 0/0 | 6700 / 67.00 | 1600 |

| Match | Games affected | Decisions | Requests | Opening moves | Opening captures | Restored | Immediate repeat requests |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Basic vs Basic | 32 | 74 | 74 | 74 | 18 | 74 | 0 |
| Strategic vs Basic | 90 | 140 | 140 | 140 | 40 | 140 | 0 |
| Strategic vs Strategic | 0 | 0 | 0 | 0 | 0 | 0 | 0 |

Of 214 decisions, six followed initial captures, 202 followed movements and
six followed pending captures. All 214 restored mobility. The 92 requests
beyond the first in each affected game were separate later blocks. None
immediately followed a failed opening. The branch tests exercise that case.

Windows .NET 10.0.16 Debug, one run. Stopwatch measures selection only,
including hypothetical transitions, excluding actual submission and invariant
checks. Times in milliseconds vary with workload. No device timing is implied.

| Match | Left mean / p95 / maximum | Right mean / p95 / maximum |
| --- | --- | --- |
| Basic vs Basic | 0.0095 / 0.0186 / 0.8459 | 0.0098 / 0.0184 / 0.5995 |
| Strategic vs Basic | 0.7732 / 3.1668 / 10.5288 | 0.0096 / 0.0231 / 1.3048 |
| Strategic vs Strategic | 0.3764 / 1.0040 / 26.1205 | 0.3504 / 0.8303 / 4.2949 |

## Host boundaries and remaining questions

The [Step 07C-3B search](18-Sha-Advanced-Search-and-Difficulty.md) spends
nodes on requests and earned captures. Each opening movement and any capture
cost one turn together. A repeated block after an opening carries a finite
search preference against the helper. All opening movements and capture
targets remain legal. The engine alone decides whether the next position
requires another request, resumes play or confirms a loss.

Step 07C-3A adds [CornerAware](14-Sha-Computer-Opponent.md#step-07c-3a-corner-aware-policy)
under the same Option A transitions. It requests help, evaluates opening
captures and retains all legal targets. There is no automatic concession.
The benchmark above remains the original no-prefix comparison.

**Before external testing of updated gameplay**, gate decision-state taps,
provide Request a Move, explain opening movements and captures, and support
concession formatting. Step 07C-3A does not change MAUI or verify devices.

MAUI retains its existing two-human flow. CanInteractWithBoard currently
checks completion and diagnostics, so the board can still accept taps at
AwaitingDecision. Ordinary movement cannot progress there. A future UI must
gate board input, localize the decision and Request a Move, confirm voluntary
Concede with cancel, identify the helper and capture obligation, and show
retry and resumption. The outcome formatter currently lacks Concession and
would throw if supplied that result. Update it before exposing the action.
The existing rematch uses Outcome.Winner. Verify both languages and both
seats on Windows and Android. **Mobile runtime verification is pending.**

A future authoritative server must bind actor to authenticated seat,
serialize requests against a game revision, reject stale or duplicate
actions and retain the opening context across reconnects. Never infer a
concession from a suggestion, disconnect or cultural response. No networking
or persistence is included. See the [cultural boundary](16-Sha-Traditional-Poetry-and-Cultural-Features.md).

Traditional draws, repetition, prolonged play without captures, first-game
starter selection and undocumented exceptions remain open. Seek experienced
player feedback on repeated assistance, capture freedom and regional practice
without changing approved digital behavior.

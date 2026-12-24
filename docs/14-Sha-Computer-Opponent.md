# Sha Computer Opponent

Step 07A introduces engine-only action selection. Phase 06
[experienced-player evaluation](13-Sha-Experienced-Player-Testing.md)
remains pending. The MAUI prototype still supports two local human players.

## Selection contract

In `INetz.Games.Sha.ComputerOpponent`, `BasicShaComputerOpponent(int seed)`
implements `IShaComputerOpponent.TrySelectAction(state, computerPlayer, out action)`.
The caller supplies the assigned seat. A successful call returns one immutable
proposal. Only the [engine](09-Sha-Engine-Integration.md) can apply it.

| Phase | Query | Proposal |
| --- | --- | --- |
| Placement | GetLegalPlacementPositions | ShaPlacementAction at a listed position |
| InitialCapture | GetLegalCapturePositions | ShaCaptureAction against a listed opponent piece |
| NormalMovement | GetLegalMovementActions | One listed ShaMovementAction |
| PendingCapture | GetLegalCapturePositions | ShaCaptureAction before any further move |

Step 07C-2 adds one decision before the phase queries. Both selectors
propose ShaRequestOpeningAction for the blocked seat at AwaitingDecision.
Neither volunteers concession. Basic prefers restoring opening moves and
targets using seeded choice. Strategic retains its existing preference for
playable outcomes and evaluates capture continuations. All engine-legal
choices remain available if none restore play. A wrong seat, completed game
or targetless pending capture returns false with no proposal. See the
[post-approval benchmarks](17-Sha-Jare-Oodan-and-Concession.md).

Repetition, long games without captures and other unconfirmed traditional
exceptions remain open for product-owner review.

## Baseline reproduction

Create one selector at the start of each simulation. The test driver calls
it serially for both seats, taking one seeded System.Random index per
successful selection. Record the seed, starter, runtime, engine revision and
action limit. Replay with the same query ordering and call sequence. Repeated
successful calls on one snapshot can differ. Keep the proposal until submission
and avoid sharing the stream across concurrent games. Runtime or ordering
changes can alter seeded results, so retain action logs for durable replays.

## Simulation results

Historical runs below stop at the first block. Seed 31 now permits a request.

Step 07A Debug tests on .NET 10 start from an empty board and count each
placement, move and capture separately.

| Seed | Starter | Limit | Actions | Stop |
| --- | --- | ---: | ---: | --- |
| 17 | PlayerOne | 2000 | 222 | Fewer than three pieces |
| 59 | PlayerTwo | 2000 | 160 | Three pieces and no legal move |
| 31 | PlayerTwo | 2000 | 26 | PlayerTwo blocked with 11 pieces, unresolved |
| 17 | PlayerOne | 30 | 30 | Test limit only, legal play still available |

The first three runs match the existing engine simulation records.
[Seed 31](09-Sha-Engine-Integration.md#reproduced-unresolved-blocked-state)
stops after the initial captures. The limit belongs solely to the test loop.
Neither of the last two runs produces a Sha draw.

## Step 07B strategic evaluation

`StrategicShaComputerOpponent(ShaHeuristicWeights? weights = null)` implements
the same interface. Equal scores keep the first engine-listed action. For
each legal candidate the selector executes an engine transition on the input
snapshot and evaluates the returned snapshot. A move entering PendingCapture
gets the best score across all legal capture results. Only the move is
proposed. After acceptance the caller requests a fresh capture. Placement
never executes an initial capture. The baseline remains unchanged.

### Preferences and limitations

These are strategy preferences. Only engine outcomes establish wins or
losses. The internal ShaPositionEvaluator subtracts opposing strength from
own strength. A fixed feature in every candidate cancels out. Higher scores
are preferred. Defaults below are configurable through ShaHeuristicWeights.

| Feature | Points | Purpose and limits |
| --- | ---: | --- |
| InitialEntitlement | 150 | Value an unused engine grant once per player, including fallback. Extra lines cannot multiply it. |
| FirstFormation | 50 | Value capture priority while the first former still holds the grant. This cannot predict the target. |
| EarnedCapture | 120 | Add once for a movement with a successful playable capture continuation. No bonus for merely holding a line. |
| CompletedLine | 14 | Reward each line retained or completed. Breaking a line costs its value even if the break might pay off later. |
| OpenPair | 10 | Value two pieces and a gap in a catalogued line. Access to that gap is uncertain. |
| PlacementThreat | 35 | Value each open pair for the next placer without a grant, encouraging blocks. Overlapping threats may share a gap. |
| Mobility | 3 | Count each adjacent empty exit. This estimates potential space for both sides, including during placement. |
| TrappedPiece | -4 | Subtract the configured positive cost per piece without exits. A later capture can free it. |
| ReadyLine | 32 | After placement reward a gap with an adjacent friendly source outside the pair. This estimates a threat without changing turns. |
| RecurringLine | 65 | Reward a ready source in a completed line once per destination line. A return might become impossible. |
| DisruptionRisk | -55 | Subtract the configured cost once if the next player can interrupt that pattern. Only the first matching source and origin are examined. |

For C5-D5-E5 and B6-F6, D5 can fill D6 and leave a return gap on D5.
The evaluator recognizes this from engine formations and connectivity.
It checks whether an opposing legal placement or movement fills the gap,
an available capture targets a support, or a legal movement earns such a
capture. This bounded check never searches further replies. Removing an
opponent's supporting piece weakens the opposing score, even when that
piece belongs to a completed formation. No pattern guarantees victory.

### Uncertainty

Engine-confirmed wins and losses use the highest and lowest long values.
The existing low, nonterminal ordering value applies to a new opening
decision and to a missing capture target. The former permits a request,
the latter has no supported action. Neither scores as a defeat or draw.
Repetition and long capture-free runs have no special score or outcome.

## Step 07B benchmark

Historical first-block comparison. Current full games continue through requests.

Run from the repository root with .NET 10. Detailed xUnit output includes
the seed, starter, strategic seat and action count for each unfinished game.

```powershell
dotnet test tests/INetz.Games.Sha.Tests/INetz.Games.Sha.Tests.csproj --configuration Debug --filter FullyQualifiedName~ShaOpponentBenchmarkTests --logger "console;verbosity=detailed"
```

Use fresh opponents for each game. Cross Basic seeds 1 through 25 with
both starting players and both assignments of the strategic seat. The
500-action test cap counts each placement, move and capture separately.
Seat swaps can mirror games, so these 100 runs are paired observations.

| Stop | Initial positional scoring | Final uncertainty policy |
| --- | ---: | ---: |
| Strategic win, fewer than three pieces | 2 | 8 |
| Strategic win, three blocked pieces | 0 | 2 |
| Basic win, either reason | 0 | 0 |
| BlockedMovementRuleUnresolved | 98 | 90 |
| PendingCaptureTargetsUnavailable | 0 | 0 |
| Action cap | 0 | 0 |
| Captures including initial | 128 | 198 |
| Total actions | 2634 | 3162 |
| Mean actions across all games | 26.34 | 31.62 |

The initial mobility score could reward complete immobilization even when
the result was unknown. The final policy ranks such branches separately.
The seeds, cap and feature weights stayed fixed. In the final run Strategic
won 10/10 decided games and Basic 0/10. Only 10% of starts produced a
confirmed result. The 90 unresolved games are excluded from those rates.
Neither a diagnostic nor the cap is a draw. These data provide little
evidence of general playing strength or performance against human players.

### Selection cost

One Windows Debug run on .NET 10.0.16 timed TrySelectAction with Stopwatch,
including cold calls and excluding submission by the driver. Times in ms.

| Phase | Strategic calls | Mean | p95 | Max | Basic calls | Mean | p95 | Max |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Placement | 1200 | 0.6030 | 1.2335 | 33.0058 | 1200 | 0.0037 | 0.0055 | 0.5083 |
| Initial capture | 100 | 0.8330 | 1.5195 | 6.0617 | 6 | 0.0385 | 0.0565 | 0.0565 |
| Movement | 258 | 1.8425 | 7.4655 | 17.4480 | 306 | 0.0174 | 0.0265 | 0.2386 |
| Pending capture | 88 | 1.4374 | 3.4590 | 5.9489 | 4 | 0.0351 | 0.0388 | 0.0388 |

Movement had the highest mean cost. A formation-producing move can require
one engine transition per capture target plus reply checks for recurring
patterns. Placement had the largest individual sample. Timings depend on
hardware and process warm-up. Basic capture samples are sparse. Measure on
target mobile devices before choosing a UI scheduling policy.

## Step 07C-1 policy experiments

The [blocked-game study](15-Sha-Blocked-Game-Analysis.md) retains the
Step 07B schedule and weights. Separate test policies replace only placement
or only initial capture selection. Neither is available to production
callers. Their results are hypotheses for pending Phase 06 evaluation.

## Future options requiring separate approval

- Beginner could reuse seeded selection as a baseline.
- Intermediate could expose the strategic policy after player evaluation.
- Advanced could explore bounded replies through engine transitions on
  immutable snapshots, leaving unresolved states without an invented result.
- A human-versus-computer session could assign a seat, accept human input
  and request one proposal each time the engine returns control to that seat.
- A computer-versus-computer runner could compare policies across paired
  starters and log actions, diagnostics and test limits separately.
- A local session could own the snapshot on device. An online session would
  keep it on the authoritative server and revalidate every submitted action.
  Both could use the same selector contract without exposing transport or
  persistence to the engine.

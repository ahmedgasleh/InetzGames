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

## Step 07C-3A corner-aware policy

CornerAware is a separate production policy. Strategic remained stronger
in their direct comparison, winning 68 games to 28 with four capped.
No difficulty ranking has been assigned. Phase 06 remains pending.

### Configuration and bounded evaluation

`CornerAwareShaComputerOpponent(ShaCornerWeights? weights = null, ShaHeuristicWeights? tacticalWeights = null)`
implements IShaComputerOpponent. Both records are immutable. Pass an
override with a record copy to isolate a feature. For example:

~~~csharp
var options = new ShaCornerWeights(InitialCaptureLookahead: false);
IShaComputerOpponent opponent = new CornerAwareShaComputerOpponent(options);
~~~

Strategic and CornerAware use the same internal ShaTurnSelector and
ShaPositionEvaluator. Strategic supplies no positional overrides. Basic
retains seeded selection. Score both sides of each engine-approved successor
and subtract opposing strength. Equal scores retain engine ordering. The
existing tactical weights above still apply, including the single unused
grant, first formation, completed lines, ready lines and disruption checks.

The [07C-1 experiment](15-Sha-Blocked-Game-Analysis.md) inspired these
preferences. This version retains Strategic's tactical framework instead
of replacing it with the experimental placement formula. Strategic's open
pair value 10 plus 8 reproduces 18. It retains the original Strategic
recurrence and threat values. The following additions are tunable strategy
choices. They never affect legal actions, captures or results.

| ShaCornerWeights property | Default | Intended effect and limitation |
| --- | ---: | --- |
| EarlyCorner | 30 | Favor each owned corner through the early placement window. A first grant and tactical threat can outweigh this. |
| LateCorner | 8 | Reduce corner influence during later placement. |
| EarlyThroughPlacement | 12 | Count total placements including the candidate. |
| SideImbalance | 5 | Deduct per absolute left/right and top/bottom difference, excluding points on the corresponding axis. |
| RingSpread | 4 | Deduct per piece of difference between fullest and emptiest square. Only these two balance terms are limited to placement. |
| RetainedCorner | 6 | Value each surviving corner after placement. Removing one can still open an opposing exit. |
| PairBonus | 8 | Reward each two-piece line with a gap, including denial of the other side's pairs. |
| IndependentPairs | 20 | Award once for two pairs with no cells in common. One initial removal cannot break both. |
| SharedSupport | 7 | Reward a piece participating in two open pairs. Losing this one support can weaken both. |
| MultipleExits | 5 | Reward each piece with more than one adjacent vacancy. This estimates options even off turn. |
| Isolated | 3 | Deduct for no adjacent friendly piece. A useful distant defender may be undervalued. |
| SingleSource | 15 | After placement penalize reliance on exactly one movable piece. |
| InitialCaptureLookahead | true | If a first capture leaves a second grant, evaluate every legal opposing capture and maximize the worst resulting score. |

The engine's 24 playable cells give three squares by distance from D4.
Equal absolute row and column offsets identify A1 G1 A7 G7, B2 F2 B6 F6,
C3 E3 C5 E5. The evaluator uses three ring counts and 49-cell bit masks
on the stack to check overlapping supports. The last placement is forced
and its successor already uses post-placement scoring.

The evaluator recognizes the D5–D6 and G1–G4 shuttles from the formation
catalogue. It discounts a line when the opponent can occupy its gap or
legally capture support, including after a formation-producing reply.
These checks cover immediate disruption only. A confirmed engine win
outranks any pattern. All opposing pieces offered by the engine remain
eligible. No hypothetical capture is committed to a live game.

Initial reply analysis uses at most 12 first targets by 12 responses. A
single grant needs no reply search. Earned movement captures use the
existing best-continuation evaluation. There is no recursive search.
During Jare Oodan the policy requests an opening, favors restoration when
helping and never concedes. There is no mandatory restoration filter.

### Paired comparison methodology

~~~powershell
dotnet test tests/INetz.Games.Sha.Tests/INetz.Games.Sha.Tests.csproj --configuration Debug --filter FullyQualifiedName~CornerCompetition --logger "console;verbosity=detailed"
~~~

Each row contains 100 starts. For each seed 1–25, System.Random selects
four successive legal placement indices on a fresh board. These four moves
are shared across policies and count toward game length, not selection
timings. The policies choose from placement five onward. Cross both starters
with both left-seat assignments. Basic uses its own fresh seed stream.
The 500-action test cap includes requests, moves and all captures.
A limit leaves the game unfinished. No draws are assigned.

The 25 distinct starting sequences are reused across comparisons. Each
gives two policy orders, each mirrored by seat exchange. Traces count
different action sequences after dropping seat names. They are not
independent samples. Self-play yields only 25 traces and the lookahead
comparison yields 31 because many games follow identical choices.
Early corner counts include the two forced placements per side.

| Code | Configuration |
| --- | --- |
| A | Unchanged Strategic |
| B | A plus early and late placement corners only |
| C | B plus side and ring balance |
| D | C plus initial reply planning |
| E0 | All positional terms, reply planning disabled |
| E | Default CornerAware, all terms and reply planning |

### Outcomes and costs

Wins and reasons are left/right. Below three and blocked three refer only
to confirmed losses. Captures include initial and opening captures.
Mean and maximum length include unfinished runs.

| Pair | Traces | Completed | Wins | Below three | Blocked three | Limits | Captures | Mean / max actions |
| --- | ---: | ---: | --- | --- | --- | ---: | ---: | --- |
| A/A | 25 | 96 | 48/48 | 40/40 | 8/8 | 4 | 1216 | 85.48 / 500 |
| B/A | 50 | 98 | 20/78 | 10/48 | 10/30 | 2 | 1158 | 71.42 / 500 |
| C/A | 50 | 100 | 28/72 | 20/50 | 8/22 | 0 | 1216 | 65.48 / 86 |
| D/A | 50 | 100 | 26/74 | 18/48 | 8/26 | 0 | 1186 | 64.48 / 86 |
| E0/A | 50 | 94 | 26/68 | 20/54 | 6/14 | 6 | 1204 | 90.02 / 500 |
| E/A | 50 | 96 | 28/68 | 22/48 | 6/20 | 4 | 1200 | 81.14 / 500 |
| E/Basic | 50 | 100 | 100/0 | 72/0 | 28/0 | 0 | 1026 | 60.62 / 82 |
| E/E | 25 | 92 | 46/46 | 36/36 | 10/10 | 8 | 1188 | 99.16 / 500 |
| E/E0 | 31 | 92 | 50/42 | 40/32 | 10/10 | 8 | 1188 | 98.88 / 500 |

| Pair | Games with blocks | Requests | Opening captures | Restored | Corners at 12 L/R | Side imbalance L/R | Ring spread L/R |
| --- | ---: | ---: | ---: | ---: | --- | --- | --- |
| A/A | 16 | 36 | 0 | 36 | 2.42/2.42 | 2.24/2.24 | 1.68/1.68 |
| B/A | 24 | 26 | 10 | 26 | 4.00/2.04 | 2.30/2.30 | 1.42/1.42 |
| C/A | 30 | 34 | 8 | 34 | 3.94/1.96 | 1.52/1.52 | 1.50/1.50 |
| D/A | 30 | 34 | 8 | 34 | 3.94/1.96 | 1.52/1.52 | 1.50/1.50 |
| E0/A | 18 | 20 | 8 | 20 | 3.84/2.12 | 1.46/1.46 | 1.60/1.60 |
| E/A | 18 | 20 | 8 | 20 | 3.84/2.12 | 1.46/1.46 | 1.60/1.60 |
| E/Basic | 66 | 90 | 28 | 90 | 3.56/2.92 | 2.18/2.18 | 1.90/1.90 |
| E/E | 12 | 12 | 12 | 12 | 3.44/3.44 | 1.84/1.84 | 1.52/1.52 |
| E/E0 | 12 | 12 | 12 | 12 | 3.44/3.44 | 1.84/1.84 | 1.52/1.52 |

There were 284 requests in 226 games, all restored after one opening turn.
The 58 additional requests occurred after play resumed. No immediate retry,
concession or unresolved diagnostic occurred. All 32 capped games reached
500 actions. Scores for side imbalance and ring spread are means at placement
24. They match across seats because the two sides partition a full symmetric
board. Smaller values indicate a more even distribution.

Windows .NET 10.0.16 Debug, one full Sha test run. Stopwatch covers selection
including hypothetical transitions, excluding submission and assertions.
Nearest-rank p95 and maxima include cold calls. Values vary by load and phase
mix. They do not establish mobile responsiveness.

| Pair | Left mean / p95 / max ms | Right mean / p95 / max ms |
| --- | --- | --- |
| A/A | 0.3258 / 1.0490 / 11.4493 | 0.3216 / 1.0561 / 15.7698 |
| B/A | 0.2354 / 0.7929 / 4.0971 | 0.4237 / 1.6108 / 6.3954 |
| C/A | 0.3090 / 1.0077 / 6.7176 | 0.4255 / 1.4067 / 15.2294 |
| D/A | 0.3200 / 0.9978 / 5.4372 | 0.4372 / 1.4533 / 8.0950 |
| E0/A | 0.2606 / 0.7134 / 9.4643 | 0.3688 / 1.3076 / 6.0750 |
| E/A | 0.2891 / 0.7949 / 8.7581 | 0.3667 / 1.2586 / 5.4808 |
| E/Basic | 0.7701 / 2.8642 / 10.9412 | 0.0079 / 0.0180 / 0.3176 |
| E/E | 0.2823 / 0.9537 / 7.5874 | 0.2818 / 0.9451 / 7.7270 |
| E/E0 | 0.2871 / 1.0115 / 7.5879 | 0.2499 / 0.8013 / 7.1319 |

### Interpretation

- Against Strategic, B increased early corner occupancy but won only 20/98
  decisions. Adding balance increased wins to 28/100 and lowered side
  imbalance from 2.30 to 1.52. Ring spread rose from 1.42 to 1.50.
- Adding reply planning to C reduced wins to 26/100. With all positional
  features, planning moved E0's 26 wins and six limits to E's 28 wins and
  four limits. Losses stayed at 68. In direct E/E0 games E won 50 to 42
  with eight limits. E had a legal opposing initial reply to evaluate on
  only 40 of those starts. The mixed results do not establish a general
  benefit. Reply planning can increase cost significantly on two-grant boards.
- E won 28/96 decided games against A (29.2%). Its 100 wins against Basic
  do not demonstrate improvement over Strategic. The paired suite tests
  adaptation after partial openings and does not measure human strength.
- The separate [07C-2 schedule](17-Sha-Jare-Oodan-and-Concession.md)
  still starts empty. It reproduced all 300 completions and 214 successful
  openings. These are distinct controls, excluded from the 900 games above.

### Difficulty boundaries

A future session could map approved difficulty options to factories for
IShaComputerOpponent with immutable settings. Keep Basic, Strategic and
CornerAware selectable independently until player evaluation supports a
ranking. Step 07C-3B search requires separate approval. Resolve decision-state
taps, concession formatting, Request a Move and opening instructions before
external testing. No mobile interface or runtime verification is included.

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

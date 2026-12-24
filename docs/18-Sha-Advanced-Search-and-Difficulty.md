# Advanced Sha search and provisional difficulty

Step 07C-3B adds a bounded offline policy to INetz.Games.Sha. The existing
[opponents and weights](14-Sha-Computer-Opponent.md) remain available.
**Recommended starting configuration** is Standard with Strategic evaluation.
It won 74 of 100 held-out starts against Strategic, lost 22 and reached the
test cap four times. These simulations measure software policies on specific
openings. Phase 06 human evaluation and device measurements remain pending.

## Public contract and difficulty

| ShaDifficulty | ShaOpponentFactory.Create result | Configuration |
| --- | --- | --- |
| Beginner | BasicShaComputerOpponent | Seeded stream, seed defaults to 0 |
| Intermediate | StrategicShaComputerOpponent | Existing defaults |
| Advanced | AdvancedShaComputerOpponent | Optional ShaSearchOptions, Standard by default |

This mapping is provisional. CornerAwareShaComputerOpponent remains directly
constructible as a positional alternative. No mobile difficulty selection
has been added. Existing consumers can continue to use IShaComputerOpponent.

~~~csharp
IShaComputerOpponent policy = ShaOpponentFactory.Create(
    ShaDifficulty.Advanced, search: ShaSearchOptions.Standard);

var options = ShaSearchOptions.Small with { TimeBudget = TimeSpan.FromMilliseconds(30) };
var advanced = new AdvancedShaComputerOpponent(options);
bool proposed = advanced.TrySelectAction(snapshot, computerSeat,
    out var action, out var statistics, cancellationToken);
~~~

The example time limit illustrates configuration only. A successful call
returns one proposal. Use the [engine dispatcher](09-Sha-Engine-Integration.md)
to revalidate against the authoritative state. A wrong seat, completed game
or empty legal set returns false and NoAction. The selector never proposes
concession. It cannot submit a hypothetical outcome to the game.

## Search contract

ShaSearchEngine is internal and scoped to a single call. Iterative deepening
starts at one turn. At each node use the reported CurrentPlayer to maximize
for the root seat or minimize for the other. Alpha tracks the lower bound,
beta the upper bound. Stop exploring remaining alternatives when alpha reaches
beta. Engine order breaks ties except that the prior completed best action
is tried first at the root. Only a fully completed iteration replaces the
published choice. A forced extreme score ends deepening early.

| Action | Depth cost |
| --- | --- |
| Placement | One. If the final placement crosses the horizon, still finish initial captures. |
| Initial capture sequence | One for the whole remaining sequence. The engine decides who captures next, including fallback and sole entitlement. |
| Quiet movement | One |
| Movement earning a capture | Zero until the pending capture, then one. The same rule applies when starting in PendingCapture. |
| Opening request | Zero. The helper becomes current, so the maximizing role can change without spending depth. |
| Opening movement and earned capture | One in total. Return control through the engine and allow another decision if still blocked. |

All placements, moves, captures and requests use engine queries or the
AwaitingDecision status and are applied via ShaGameEngine. An iteration
never treats an available pending capture as a static horizon. An interrupted
branch has no score. An unavailable capture target remains diagnostic. A
horizon at a temporary block uses a positional estimate. Deeper searches
can follow the request, helper movement, capture and renewed request.

### Budgets and interruption

| Preset | MaxDepth | MaxNodes | Intended measurement target |
| --- | ---: | ---: | --- |
| Small | 2 | 64 | Low-powered device |
| Standard | 3 | 192 | Ordinary offline play |
| Large | 4 | 768 | Larger search allowance |

- MaxDepth accepts 1–12. MaxNodes is nonnegative and shared by all iterations.
  One node counts one engine-applied candidate edge, including forced actions,
  re-exploration and partial iterations. Root enumeration, a final fallback
  validation and tactical probes internal to the static evaluator are outside
  this counter. Each of those operations is bounded by the fixed board.
- TimeBudget defaults to null. Fixed node budgets and tie order make decisions
  reproducible. An optional nonnegative duration uses a monotonic stopwatch.
  The CancellationToken and deadline are polled between expansions and before
  publishing an iteration. A legal query, transition or static evaluation
  already in progress can finish. The deadline is cooperative.
- On interruption use the deepest completed choice. With none, validate the
  first listed action against the engine. A zero budget or already cancelled
  call can still return that fallback. The caller decides whether to use it.
- ShaSearchStatistics reports Nodes, CompletedDepth, Prunings, Repetitions,
  Score, Stop, UsedFallback and Elapsed. Score is null without a completed
  iteration. Stops include NodeLimit, TimeLimit, Cancelled, DepthLimit,
  NoAction and ProvenOutcome. The last label describes a terminal search
  bound within the modeled choices, never an actual match result.

### Memory and cycles

There is no transposition cache. A per-call set tracks active normal movement
ancestors using two exact 49-cell occupancy masks, current seat and Jare Oodan
status. At this phase no capture is pending, the blocked seat follows from
status and current seat, and the starter, reserves and initial history are
constant along a movement path. Identical occupancy therefore also implies
identical piece counts. Placement and capture nodes cannot recur along a path.
The set removes entries on branch exit, including interruption. It is not safe
to reuse this reduced key for an inter-game cache.

A repeated ancestor receives an ordinary static estimate. It cannot create
a draw, loss or repetition counter in the actual game. The live stack retains
the active branch and its local action lists. Candidate boards are produced
on demand. A turn can include a request, move and capture, so recursion is
bounded by the depth cap plus the forced initial sequence. Node and time
limits independently bound work. There is no retained tree or shared mutable
search session. Allocation and garbage collection on mobile remain unmeasured.

## Evaluation

Engine-confirmed winners and losers receive long.MaxValue and long.MinValue
from the searching seat's perspective. All other scores are finite. Reuse
ShaPositionEvaluator.PositionalScore (own strength minus opposing strength)
plus EarnedCapture times the difference between enemy and own captured counts.
This material term values actual simulated removals once, including when
planning through multiple replies. There is no separate bonus for a pending
capture. A move or opening that leaves the original blocked seat awaiting
another request subtracts RepeatOpeningCost from the helper's perspective
at nonterminal leaves. Costs accumulate along the path. The default is 240,
twice the material unit. All approved choices remain available, including
a repeated request when no immediate restoration is possible.

| Shared tactical term | Value |
| --- | ---: |
| InitialEntitlement / FirstFormation | 150 / 50 |
| EarnedCapture material | 120 |
| CompletedLine / OpenPair / PlacementThreat | 14 / 10 / 35 |
| Mobility / TrappedPiece penalty | 3 / 4 |
| ReadyLine / RecurringLine / DisruptionRisk penalty | 32 / 65 / 55 |

ShaSearchEvaluation.Strategic uses these terms alone plus the shared opening
cost. CornerAware and Combined add the following positional terms. Override
TacticalWeights or PositionalWeights on ShaSearchOptions for experiments.
The positional options apply only in CornerAware and Combined modes.

| Term | CornerAware | Combined |
| --- | ---: | ---: |
| EarlyCorner / LateCorner / EarlyThroughPlacement | 30 / 8 / 12 | 15 / 4 / 12 |
| SideImbalance / RingSpread penalties | 5 / 4 | 3 / 2 |
| RetainedCorner / PairBonus | 6 / 8 | 3 / 4 |
| IndependentPairs / SharedSupport | 20 / 7 | 10 / 4 |
| MultipleExits / Isolated penalty / SingleSource penalty | 5 / 3 / 15 | 3 / 2 / 8 |

InitialCaptureLookahead controls the original one-turn CornerAware selector.
Advanced always resolves the engine-granted initial sequence, so this flag
does not disable its search. Recurrence and immediate disruption are estimated
as in Step 07C-3A. The D5–D6 and G1–G4 patterns do not establish victory.

## Reproduction

The ordinary test suite keeps the existing historical benchmarks and omits
three long competition tests. Run the following in a fresh PowerShell session
for the opt-in tests. The flag applies only to that process and its children.

~~~powershell
$env:SHA_COMPETITION = '1'
dotnet test tests/INetz.Games.Sha.Tests/INetz.Games.Sha.Tests.csproj --configuration Debug --filter FullyQualifiedName~AdvancedBenchmarkTests --logger "console;verbosity=detailed"
Remove-Item Env:SHA_COMPETITION
~~~

Use EvaluationPilot, OpeningCostStudy or HeldOutCompetition as the filter
substring to run one group. No wall deadline is used in competitions.
For each seed, use a fresh System.Random(seed) and choose four successive
indices into GetLegalPlacementPositions. Apply each to a new game. Cross
both starters and both left-seat assignments. The four placements count
toward the 300-action execution cap but not timing. Every subsequent proposal,
including requests and captures, counts once. Basic uses a separate seeded
stream. No game state is transferred between runs. The earlier
[07C-2](17-Sha-Jare-Oodan-and-Concession.md) and [07C-3A](14-Sha-Computer-Opponent.md)
benchmarks retain their original schedules and 500-action caps.

### Calibration and held-out design

1. Pilot seeds 201–203 compare Advanced's three evaluators to the existing
   Strategic opponent. An initial run without the opening cost gave Strategic
   8 wins, 2 losses, 2 caps, CornerAware 4/6/2 and Combined 6/4/2.
2. The original seeds 301–325 exposed repeated unsuccessful openings. They
   became development data. RepeatCost0 and RepeatCost240 replay the exact
   same schedule with the Strategic evaluator. A finite penalty cut failed
   restorations from 710 to 14. This comparison motivated the default. It
   is not independent validation.
3. With the penalty, Strategic and Combined each won eight pilot games.
   Strategic lost two versus four and had lower mean selection cost. Combined
   completed every game. Strategic was selected before testing fresh seeds.
4. The primary held-out set comprises seeds 401–425. Secondary opponents
   use 401–403 except Large, which uses 401–402. They overlap the primary
   set. There are 25 distinct primary opening sequences and two policy
   orders per opening. Seat mirrors are repeated observations. Do not
   interpret 100 games as 100 independent openings or generalize to humans.

### Outcomes

Left is Advanced Standard throughout. Pilot rows vary its evaluator. The
cost study and final rows use Strategic evaluation. In the pilot and cost
study the right opponent is Strategic. Corner means CornerAware. Reasons
record wins by the side inflicting the loss. The last two columns use all
starts and confirmed completions respectively as denominators.

| Match | Starts | Finished | Wins L/R | Below three L/R | Three blocked L/R | Cap | Left/all | Left/finished |
| --- | ---: | ---: | --- | --- | --- | ---: | ---: | ---: |
| Pilot Strategic | 12 | 10 | 8/2 | 6/2 | 2/0 | 2 | 66.7% | 80.0% |
| Pilot CornerAware | 12 | 12 | 6/6 | 2/6 | 4/0 | 0 | 50.0% | 50.0% |
| Pilot Combined | 12 | 12 | 8/4 | 2/4 | 6/0 | 0 | 66.7% | 66.7% |
| RepeatCost0 | 100 | 96 | 72/24 | 32/18 | 40/6 | 4 | 72.0% | 75.0% |
| RepeatCost240 | 100 | 100 | 76/24 | 38/18 | 38/6 | 0 | 76.0% | 76.0% |
| vs Strategic | 100 | 96 | 74/22 | 42/20 | 32/2 | 4 | 74.0% | 77.1% |
| vs Basic | 12 | 12 | 12/0 | 8/0 | 4/0 | 0 | 100.0% | 100.0% |
| vs Corner | 12 | 12 | 12/0 | 8/0 | 4/0 | 0 | 100.0% | 100.0% |
| vs Small | 12 | 12 | 6/6 | 4/6 | 2/0 | 0 | 50.0% | 50.0% |
| vs Large | 8 | 8 | 4/4 | 0/2 | 4/2 | 0 | 50.0% | 50.0% |

The primary capped runs were seeds 416 and 423 with Advanced starting,
including their seat mirrors. No cap counts as a draw. The Small and Large
head-to-head samples tied. Extra nodes did not establish a stronger policy.
The 12-game Basic and CornerAware results cover only three opening sequences
each. No unresolved diagnostic or concession ended a benchmark game.

### Jare Oodan and length

Affected counts games. Blocks count decision states. Requests can be fewer
when a cap stops on a decision. Restored, repeated decision and opening win
classify finished helper turns. Captures include initial and opening captures.
Mean and maximum lengths include unfinished games.

| Match | Affected | Blocks | Requests | Restored | Repeat | Opening win | Captures | Mean actions | Max |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Pilot Strategic | 6 | 14 | 14 | 10 | 2 | 2 | 126 | 103.00 | 300 |
| Pilot CornerAware | 6 | 14 | 14 | 12 | 0 | 2 | 136 | 59.67 | 78 |
| Pilot Combined | 6 | 22 | 22 | 18 | 0 | 4 | 132 | 57.67 | 73 |
| RepeatCost0 | 72 | 836 | 834 | 106 | 710 | 16 | 1044 | 68.74 | 300 |
| RepeatCost240 | 70 | 162 | 162 | 128 | 14 | 20 | 1080 | 58.32 | 87 |
| vs Strategic | 56 | 122 | 122 | 88 | 10 | 24 | 1108 | 70.90 | 300 |
| vs Basic | 12 | 30 | 30 | 22 | 4 | 4 | 120 | 56.67 | 63 |
| vs Corner | 6 | 12 | 12 | 10 | 0 | 2 | 128 | 56.33 | 61 |
| vs Small | 6 | 10 | 10 | 8 | 0 | 2 | 134 | 56.50 | 70 |
| vs Large | 6 | 18 | 18 | 10 | 4 | 4 | 92 | 62.25 | 80 |

### Search work

Depth histogram entries count selections completing depths zero through four.
Node stops show budget exhaustion even when a shallower iteration succeeded.
Cuts count alpha-beta cutoffs with remaining siblings. Repeats count movement
ancestors cut on the search path, distinct from repeated opening requests.
The two rival rows report the right-hand search policy in the budget matches.

| Match | Calls | Nodes | Depth 0/1/2/3/4 | Node stops | Fallback | Cuts | Repeats |
| --- | ---: | ---: | --- | ---: | ---: | ---: | ---: |
| Pilot Strategic | 616 | 86272 | 0/36/208/372/0 | 222 (36.0%) | 0 | 7428 | 0 |
| Pilot CornerAware | 338 | 55858 | 0/28/236/74/0 | 242 (71.6%) | 0 | 6404 | 0 |
| Pilot Combined | 340 | 53812 | 0/22/234/84/0 | 228 (67.1%) | 0 | 5998 | 0 |
| RepeatCost0 | 3460 | 561224 | 0/398/2320/742/0 | 2530 (73.1%) | 0 | 59978 | 278 |
| RepeatCost240 | 2954 | 459202 | 0/328/1856/770/0 | 1972 (66.8%) | 0 | 50722 | 0 |
| vs Strategic | 3572 | 492878 | 0/282/1956/1334/0 | 2022 (56.6%) | 0 | 56342 | 0 |
| vs Basic | 372 | 57060 | 0/34/230/108/0 | 234 (62.9%) | 0 | 5800 | 2 |
| vs Corner | 370 | 59094 | 0/40/246/84/0 | 258 (69.7%) | 0 | 6252 | 0 |
| vs Small | 316 | 48362 | 0/30/192/94/0 | 200 (63.3%) | 0 | 6172 | 0 |
| Small rival | 314 | 14302 | 12/136/166/0/0 | 134 (42.7%) | 12 | 1602 | 0 |
| vs Large | 236 | 36692 | 0/28/130/78/0 | 138 (58.5%) | 0 | 4140 | 0 |
| Large rival | 230 | 135216 | 0/12/52/104/62 | 146 (63.5%) | 0 | 16326 | 6 |

### Performance

Windows .NET 10 Debug. Stopwatch wraps selection only, including creation of
per-call search state. Reported milliseconds include cold calls and nearest
rank p95. No timing threshold influences a move or automated pass condition.

| Match | Left mean / p95 / max ms | Right mean / p95 / max ms |
| --- | --- | --- |
| Pilot Strategic | 4.4259 / 10.1645 / 25.0432 | 0.2209 / 0.7377 / 2.619 |
| Pilot CornerAware | 5.0897 / 11.5265 / 19.1919 | 0.3269 / 1.226 / 3.0255 |
| Pilot Combined | 4.9134 / 9.5199 / 24.4505 | 0.2706 / 1.0366 / 2.8229 |
| RepeatCost0 | 5.3912 / 11.9173 / 70.6468 | 0.2109 / 0.7313 / 5.3319 |
| RepeatCost240 | 4.8554 / 10.9317 / 22.5384 | 0.2315 / 0.7508 / 2.4831 |
| vs Strategic | 4.5865 / 11.2585 / 42.3444 | 0.2215 / 0.6122 / 5.1903 |
| vs Basic | 5.1273 / 11.4801 / 17.1965 | 0.0082 / 0.0119 / 0.6233 |
| vs Corner | 5.2103 / 10.8646 / 19.5854 | 0.2293 / 0.5279 / 4.5036 |
| vs Small | 4.9106 / 11.6446 / 17.211 | 1.4903 / 3.7383 / 8.0441 |
| vs Large | 4.265 / 8.3621 / 13.188 | 17.1668 / 39.1548 / 62.3124 |

Standard finished at least one iteration on every primary call. Small needed
fallback on 12 of 314 calls as the right-hand rival. Large cost substantially
more time without winning the budget comparison. These workload samples
do not predict Android or iOS performance. Static formation-disruption probes
and forced capture fan-out can make equal node counts cost different times.

## Verification and future integration

AdvancedOpponentTests exercises deterministic replay, zero time, node limits,
pre-cancellation, complete-iteration retention, terminal rejection, targetless
captures, recurrence, tactical defense and openings. ShaReferenceSearchTests
independently enumerates legal branches without alpha-beta on small placement,
initial-capture and Jare Oodan positions. With mobility and material weights
isolated it checks both the optimal value and the selected branch. The
placement and initial cases assert actual pruning and fewer visited edges.

A future MAUI host should capture an immutable snapshot and session revision,
schedule synchronous selection on a worker and cancel obsolete work. On the
UI thread, discard results if cancellation was requested, the game changed
or the seat is stale. Submit the single action through the engine and refresh
from the accepted state. Recheck the seat for every pending capture. Never
let a worker mutate the ViewModel. Do not equate cancellation with concession.
Resolve decision-state taps, request controls, opening instructions and
concession formatting before external play. No MAUI or device verification
is part of this milestone. Draw, repetition and prolonged-game rules remain
open.

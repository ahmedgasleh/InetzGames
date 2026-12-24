# Sha blocked-game analysis and Jare Oodan

**Historical Step 07C-1 baseline.** The owner's subsequent [Option A](17-Sha-Jare-Oodan-and-Concession.md)
supersedes the model recommendations below. The newer label Option A
means mandatory help on request, distinct from this study's Model A.
Current opening probes and owner regression use production RequestOpening.
The original benchmark still stops at the first decision for comparison.

Step 07C-1 is a test-only study. Phase 06 experienced-player evaluation is
pending. [Approved prototype rules](06-Sha-Game-Rules.md) still control all
scored games. No opening, pass, concession or new loss is enabled.

## Main findings

The later [Step 07C-3A comparison](14-Sha-Computer-Opponent.md#step-07c-3a-corner-aware-policy)
adapts corner and balance scoring to production and tests initial replies
separately. It continues through Jare Oodan and uses varied legal openings.
The first-block totals below remain historical. A lower block count alone
does not predict victories under the approved rules.

The [Step 07B](14-Sha-Computer-Opponent.md#step-07b-benchmark) result
reproduced exactly. Strategic won eight games by reducing Basic below three
pieces and two by blocking three. The other 90 stopped in NormalMovement
with more than three blocked pieces. All 90 had an opening available if
the other player agreed to help. No such agreement was assumed in scoring.

**Timing and cause differ.** All 90 stops followed a move, never an initial
capture. Both seats had mobility after the single initial capture by Strategic.
That left just one hole. The last mover had a different legal continuation
leaving the next turn playable in only six cases, even including earned
captures. In 84 cases the immediate trap was already forced at that turn.
Every affected placement had at least one capture yielding mobility for both
sides (2–11 of 12 targets). That is a one-turn check, not a guarantee of
continued play. Sixteen blocks came on action 26, the first ordinary move.
All occurred by action 33.

Changing initial capture selection alone reduced blocks from 90 to 88.
Changing placement reduced them to 26. This points to placement structure
and the subsequent movement options as the stronger influence in these
matchups. The placement experiment changes several features together, so
the effect of corners alone is unknown. Deterministic self-play and mirrored
games reduce variety. These samples cannot establish traditional rules,
optimal strategy or human playing strength.

## Reproduction and measurements

From the repository root, run the full test suite or request the detailed log.

~~~powershell
dotnet test tests/INetz.Games.Sha.Tests/INetz.Games.Sha.Tests.csproj --configuration Debug --filter FullyQualifiedName~JareBenchmarkTests --logger "console;verbosity=detailed"
~~~

For each comparison run seeds 1–25 with each starter and each assignment
of the left policy to PlayerOne or PlayerTwo. Start fresh for every game.
Right Basic uses the seed. Left Basic uses seed + 1000 for a separate stream.
Strategic uses the unchanged production defaults and engine ordering.
Strategic self-play repeats deterministic games across seeds. Each run
stops on an engine outcome, diagnostic or 500 actions, counting every
placement, movement and capture separately. No limits are Sha draws.

Each row covers 100 games. Win pairs are left/right. Initial blocks are
included in total blocks. Means include unfinished games and all captures.

| Left vs right | Below three | Three blocked | Total temporary blocks | Initial blocks | Other unresolved | Limit | Mean actions | Captures total / mean |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | --- |
| Basic vs Basic | 38/30 | 0/0 | 32 | 6 | 0 | 0 | 131.36 | 968 / 9.68 |
| Strategic vs Basic | 8/0 | 2/0 | 90 | 0 | 0 | 0 | 31.62 | 198 / 1.98 |
| Strategic vs Strategic | 50/50 | 0/0 | 0 | 0 | 0 | 0 | 67.00 | 1600 / 16.00 |
| Corners vs Basic | 70/0 | 4/0 | 26 | 0 | 0 | 0 | 49.28 | 850 / 8.50 |
| Lookahead vs Basic | 10/0 | 2/0 | 88 | 0 | 0 | 0 | 32.24 | 218 / 2.18 |

Left wins among decided games were 38/68, 10/10, 50/100, 74/74 and
12/12 respectively. Across the 500 starts there were 264 confirmed results
and 236 temporary blocks. The original Step 07B test remains independent.

### Selection costs

Windows, .NET 10.0.16 Debug, one detailed run. Stopwatch covers policy
selection and its hypothetical transitions, excluding subsequent submission,
snapshot checks and classification. Each pair is mean / nearest-rank p95
in milliseconds. Cold starts, machine load and phase mix affect comparisons.
No mobile timing claim is implied.

| Pair | Left ms | Right ms |
| --- | --- | --- |
| Basic / Basic | 0.0082 / 0.0165 | 0.0078 / 0.0158 |
| Strategic / Basic | 0.3513 / 1.0429 | 0.0029 / 0.0104 |
| Strategic / Strategic | 0.4161 / 1.0709 | 0.4041 / 1.0101 |
| Corners / Basic | 1.0242 / 3.0942 | 0.0076 / 0.0196 |
| Lookahead / Basic | 0.5871 / 2.0362 | 0.0044 / 0.0184 |

Corners had the highest observed mean and peak (29.90 ms). It evaluates
both sides of each placement candidate and reaches more movement turns.
Lookahead can evaluate 12 by 12 capture outcomes when both qualify.
The baseline's 90 blocks all involved only one initial capture, so these
cases do not exercise the full cost of an opposing response.

## Experimental strategies

The owner reports competition for corners, avoidance of one-sided placement
and possible agreed concession after placement. These observations inform
questions for players. The following weights are experimental choices only.

**Corners** replaces left placement only. The 12 corners are A1 G1 A7 G7,
B2 F2 B6 F6 and C3 E3 C5 E5. Score the engine result for each side and
subtract opposing strength. Award 150 per granted entitlement and 50 for
first formation. Count 30 per corner through total placement 12, then 8.
Subtract five times the sum of absolute left/right and top/bottom count
differences, ignoring each corresponding centre axis. Add 18 per unopposed
pair, 20 once for two disjoint pairs (one removal cannot break both),
three per adjacent empty exit and 25 per recurring arrangement. Subtraction
also rewards blocking threats. Disjoint pairs are a proxy for resilience.
No capture occurs during placement. Engine order breaks ties.

Mean left corners after six placements each rose from 1.22 for Strategic
to 4.86 for Corners. Final mean imbalance fell from 2.56 to 2.02. Basic in
self-play averaged 2.96 corners and 3.26 imbalance. In six Corners games
the off-turn player lacked an exit after initial captures, but none of those
six ended with a blocked diagnostic. Only the active seat can trigger it.

**Lookahead** replaces left initial capture only. Execute each target through
the engine. If the result still requests initial capture, evaluate every
permitted reply. Take the candidate with the highest worst reply score,
breaking ties by engine order. This two-capture bound comes from the
initial phase. No subsequent movement search is performed.

Use actual remaining occupancy and query both seats on separate normal
movement copies. Score five per own move, minus two per opposing move,
plus ten per distinct own source. Deduct 30 for only one movable piece,
100 for zero and 1000 for an unresolved active turn. Add 25 times the
difference in recurring arrangements. Both experiments count a pair with
a gap reachable from a neighboring completed line using a piece outside
the pair. A reply can still disrupt it. These estimates never award
entitlements, wins or extra turns.

## Owner replay

Red is PlayerTwo and starts. White is PlayerOne. Read alternating columns
top to bottom by round.

| Round | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Red | A7 | G7 | C5 | C3 | B2 | B6 | D5 | A4 | C4 | D7 | F4 | B4 |
| White | G1 | A1 | E5 | F6 | F2 | E3 | G4 | D6 | D3 | E4 | D1 | D2 |

Red first completes C3-C4-C5 in round 9. White completes E3-E4-E5 in
round 10. Red takes E4 and White retains its entitlement and takes F4.
Both have 11 pieces. Red has zero moves and BlockedMovementRuleUnresolved.
On a White-to-move copy the five options are E3-E4, E5-E4, F2-F4,
F6-F4 and G4-F4.

The sole turn discrepancy is the proposed opening. Production correctly
rejects White E5-E4 as WrongPlayer. The test preserves that snapshot and
changes only the current seat in a diagnostic copy to model agreement.
Every subsequent step uses the engine's returned player and phase.

1. White E5-E4 opens E5. Red D5-E5 is connected and legal.
2. White G4-F4 completes F2-F4-F6. White captures C3 legally.
3. Red has ten pieces, White eleven. Red has legal movement. There is no
   confirmed win or forced checkmate.
4. One tested branch is Red C5-D5, White G1-G4 forming E4-F4-G4,
   White takes B6, Red D5-C5, White G4-G1 restoring A1-D1-G1 and earning
   another capture. Instead, Red can immediately occupy G4 from G7 after
   the C3 capture, denying that route.

## Classification of blocked positions

- **A. Three blocked pieces.** Confirmed loss at the applicable engine turn
  boundary. Exclude from all temporary opening probes.
- **B. One opening turn possible.** All 90 baseline blocks permit at least
  one such turn. 72 permit a quiet opening.
- **C. Multiple helper turns needed.** None observed in the 90. A synthetic
  board leaves A1 G1 A7 G7 empty with White at D1 A4 G4 D7 D2 B4 F4 D6
  and Red on the remaining 12 cells. White has four captured pieces.
  No single helper turn opens Red. White D1-A1 followed, with renewed
  hypothetical permission, by D2-D1 opens B2-D2. This proves the geometry,
  not reachability from a legal start. Full-game reachability remains open.
- **D. Opening with a formation and capture.** 30 of the 90 allow a capture
  that restores mobility. Twelve also permit a quiet opening. Eighteen
  require a capture to open within one turn. Check the final board after
  capture because removing the only movable piece can defeat the opening.
- **E. Neither player can move.** Impossible for geometric movement with
  a nonempty occupied set and at least one vacancy. The test traverses all
  24 vertices. Any path from occupied to empty crosses an occupied-empty
  edge. Its occupant has an exit when queried for its seat. This argument
  excludes the full placement board, pending actions and completed games.

## Experimental digital models

These are proposals for discussion. B and C probe one helper turn only.
The model letters below are separate from the position classes above.

| Model | Owner fit and effect | Fairness and repetition | Clarity and complexity | Online implications |
| --- | --- | --- | --- | --- |
| A. Keep unresolved | Preserves uncertainty but cannot express an agreed opening. All 90 stop. | No invented advantage. A match can stall indefinitely. | Simple engine, confusing dead end without explanation. | Preserve board and explain pending ruling. Avoid awarding results on disconnect. |
| B. Request and agree | Closest to the reported request. All 90 have a successful branch if agreed and selected. | Helper may earn a capture. Refusal and repeat requests can stall play. | Explain who acts next. Medium complexity for consent and validating the opening. | Authoritative request ID, snapshot version, acceptance and reconnect state. |
| C. Automatic pass | Removes consent. First engine move and first target restore 82/90. Every tested choice works in 72/90. | Extra tactical turns and repeated passes can be exploited. | Simple trigger, harder to explain unsuccessful openings. | Server must serialize passes, captures and clocks. |
| D. Any block loses | Conflicts with reported temporary relief. Would assign the 90 cases to 36 Strategic and 54 Basic hypothetical wins. | Rewards engineered traps. Ends blocks immediately but cannot prevent other cycles. | Easy to explain and implement, major traditional change. | Server adjudication would need explicit ruleset versioning. |
| E. Negotiate or concede | Fits reported post-placement concession and agreed openings. No consent probabilities assumed. | Coercion, stalling and repeated offers are risks. | More choices and confirmation steps. Highest workflow complexity. | Authenticate both decisions, prevent duplicate acceptance and define timeout policy. |

### Recommendation for owner review

Retain A in production. Take B with a separate optional E concession to
experienced players. Ask whether the helper must choose a successful opening
when one exists, whether a formation must be captured, what happens after
an unsuccessful capture, whether repeated help needs renewed consent and
what to do if no immediate opening exists. Confirm refusal, timeout,
disconnect, concession scoring and rematch starter separately. No answer
is inferred from a poem, silence or a simulation limit.

## Baseline case index

Of 90 blocks, 45 affected each player ID. Strategic was blocked 54 times
with 12 pieces against 11. Basic was blocked 36 times with 11 against 12.
The helper had two legal moves in 72 cases, three in 16 and four in two.

Each row below represents the PlayerOne starter and its matching
PlayerTwo-start mirror with player IDs exchanged. S is the Strategic seat,
N the action count, B the blocked seat. All are NormalMovement with zero
moves for B. Counts list B first. Last is the helper's previous movement.
Placement lists B's original cells. The other 12 are the complement.
C/I gives corner count and imbalance. Initial lists capturer ID and target.
Helper moves are diagnostic only. Open lists restoring moves and xN counts
successful capture targets for that move. The detailed CASE log prints every
target, alternative initial mobility counts and both seat assignments.

| Seed | S | N | B | Counts | Last | Placement | C/I | Initial | Helper moves | Open |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 1 | 27 | 2 | 11/12 | D1-A1 | A1,B2,C3,E3,A4,F4,G4,C5,E5,B6,F6,G7 | 9/1 | 1xA4 | A1-D1,G1-D1,D2-D1 | A1-D1 x10, G1-D1 x11, D2-D1 x10 |
| 2 | 1 | 27 | 2 | 11/12 | A7-A4 | A1,G1,F2,C3,E3,A4,B4,C5,E5,B6,F6,G7 | 10/0 | 1xA1 | A4-A7,D7-A7 | A4-A7, D7-A7 |
| 3 | 1 | 26 | 1 | 12/11 | G1-G4 | A1,D2,C3,A4,B4,C4,E4,F4,D5,D6,D7,G7 | 3/3 | 1xG4 | D1-G1,G4-G1 | D1-G1, G4-G1 |
| 5 | 1 | 31 | 2 | 11/12 | C5-D5 | A1,G1,D3,E3,A4,B4,F4,D5,E5,F6,D7,G7 | 6/4 | 1xB4 | C4-C5,D5-C5 | C4-C5, D5-C5 x11 |
| 6 | 1 | 28 | 1 | 12/11 | F6-F4 | A1,D1,G1,D2,F2,C3,D3,B4,F4,E5,B6,D7 | 6/4 | 1xE3 | F4-F6,D6-F6 | F4-F6, D6-F6 |
| 7 | 1 | 26 | 1 | 12/11 | E5-E4 | A1,D1,D2,C3,D3,E3,B4,F4,G4,C5,B6,D7 | 5/5 | 1xE4 | E4-E5,D5-E5 | E4-E5, D5-E5 |
| 9 | 1 | 30 | 1 | 12/11 | B6-D6 | D1,B2,D2,F2,C3,D3,A4,G4,E5,D6,F6,A7 | 6/2 | 1xF4 | B4-B6,D6-B6 | B4-B6, D6-B6 |
| 10 | 1 | 26 | 1 | 12/11 | G7-G4 | A1,D1,G1,D2,D3,B4,C4,E4,F4,D5,D6,A7 | 3/3 | 1xG4 | G4-G7,D7-G7 | G4-G7, D7-G7 |
| 11 | 1 | 33 | 2 | 11/12 | G7-D7 | A1,G1,B2,F2,C3,E3,C4,F4,D5,B6,A7,D7 | 8/4 | 1xF4 | G4-G7,D7-G7 | G4-G7, D7-G7 |
| 12 | 1 | 31 | 2 | 11/12 | D7-G7 | A1,G1,B2,F2,E3,A4,C4,C5,E5,B6,F6,G7 | 10/0 | 1xA4 | D6-D7,A7-D7,G7-D7 | D6-D7 x11, A7-D7 x10, G7-D7 x10 |
| 13 | 1 | 26 | 1 | 12/11 | A7-A4 | A1,D1,D2,F2,D3,B4,C4,F4,E5,B6,D6,G7 | 5/1 | 1xA4 | A4-A7,D7-A7 | A4-A7, D7-A7 |
| 14 | 1 | 32 | 1 | 12/11 | C5-C4 | D1,G1,D2,F2,D3,A4,B4,C4,E4,E5,D6,G7 | 4/4 | 1xG4 | C4-C5,D5-C5 | C4-C5, D5-C5 |
| 16 | 1 | 27 | 2 | 11/12 | A4-A1 | A1,D1,B2,C3,E3,F4,G4,C5,B6,F6,D7,G7 | 8/0 | 1xD1 | A1-A4,B4-A4,A7-A4 | A1-A4 x10, B4-A4 x11, A7-A4 x11 |
| 17 | 1 | 30 | 1 | 12/11 | G7-D7 | D1,G1,D2,C3,D3,E3,A4,F4,C5,E5,B6,D7 | 6/2 | 1xC4 | G4-G7,D7-G7 | G4-G7 x12, D7-G7 |
| 18 | 1 | 27 | 2 | 11/12 | D3-E3 | G1,B2,F2,E3,A4,C4,E4,C5,D5,F6,A7,G7 | 8/2 | 1xE4 | D2-D3,C3-D3,E3-D3 | D2-D3 x11, C3-D3 x11, E3-D3 x10 |
| 19 | 1 | 26 | 1 | 12/11 | E5-E4 | D1,D2,C3,D3,E3,A4,F4,G4,C5,B6,D6,D7 | 4/2 | 1xE4 | E4-E5,D5-E5 | E4-E5, D5-E5 |
| 20 | 1 | 32 | 1 | 12/11 | D7-G7 | D1,G1,D2,D3,A4,C4,E4,F4,D5,B6,F6,G7 | 4/2 | 1xB4 | D6-D7,A7-D7,G7-D7 | D6-D7 x12, A7-D7, G7-D7 |
| 21 | 1 | 26 | 1 | 12/11 | F6-F4 | D1,D2,F2,D3,E3,A4,B4,E4,G4,C5,B6,D7 | 4/2 | 1xF4 | F4-F6,D6-F6 | F4-F6, D6-F6 |
| 22 | 1 | 30 | 1 | 12/11 | C3-D3 | A1,D1,D2,D3,B4,E4,F4,G4,C5,D6,D7,G7 | 3/1 | 1xD5 | D3-C3,C4-C3 | D3-C3, C4-C3 |
| 23 | 1 | 26 | 1 | 12/11 | C5-D5 | A1,D1,G1,D2,C3,D3,B4,E4,E5,D6,F6,D7 | 5/3 | 1xD5 | C4-C5,D5-C5 | C4-C5, D5-C5 |
| 24 | 1 | 31 | 2 | 11/12 | C3-D3 | A1,D1,B2,D3,E3,F4,G4,E5,B6,D6,A7,G7 | 7/1 | 1xF4 | D3-C3,C4-C3 | D3-C3 x11 |
| 25 | 1 | 28 | 1 | 12/11 | C3-D3 | A1,D1,D2,D3,A4,F4,G4,C5,D5,E5,B6,A7 | 5/3 | 1xE4 | D3-C3,C4-C3 | D3-C3, C4-C3 |
| 1 | 2 | 33 | 1 | 11/12 | A7-D7 | A1,G1,B2,F2,C3,B4,E4,G4,C5,E5,D6,D7 | 7/1 | 2xB4 | A4-A7,D7-A7 | A4-A7, D7-A7 |
| 3 | 2 | 30 | 2 | 12/11 | E5-D5 | A1,D1,D2,E3,A4,B4,C4,F4,D5,D6,D7,G7 | 3/1 | 2xD3 | E4-E5,D5-E5 | E4-E5, D5-E5 |
| 4 | 2 | 30 | 2 | 12/11 | E5-D5 | A1,D1,D2,F2,D3,E3,A4,G4,C5,D5,B6,A7 | 6/4 | 2xB2 | E4-E5,D5-E5 | E4-E5, D5-E5 |
| 5 | 2 | 30 | 2 | 12/11 | F6-D6 | G1,B2,D2,F2,C3,C4,E4,C5,D5,B6,D6,A7 | 7/3 | 2xB4 | F4-F6,D6-F6 | F4-F6, D6-F6 |
| 6 | 2 | 29 | 1 | 11/12 | F2-F4 | D3,E3,A4,C4,F4,G4,C5,D5,D6,F6,A7,G7 | 5/5 | 2xD3 | D2-F2,F4-F2 | D2-F2, F4-F2 x11 |
| 7 | 2 | 28 | 2 | 12/11 | E5-E4 | A1,G1,D2,F2,C3,B4,E4,F4,G4,C5,D6,G7 | 6/4 | 2xD3 | E4-E5,D5-E5 | E4-E5, D5-E5 |
| 8 | 2 | 29 | 1 | 11/12 | F2-F4 | B2,D3,E3,A4,C4,F4,G4,C5,B6,F6,A7,D7 | 6/4 | 2xD3 | D2-F2,F4-F2 | D2-F2, F4-F2 |
| 9 | 2 | 30 | 2 | 12/11 | G1-D1 | D1,B2,D2,C3,D3,A4,F4,C5,E5,D6,F6,G7 | 6/0 | 2xC4 | D1-G1,G4-G1 | D1-G1, G4-G1 |
| 10 | 2 | 30 | 2 | 12/11 | G4-G7 | D1,B2,D2,F2,D3,A4,C4,E4,D5,D6,F6,G7 | 4/2 | 2xB4 | G1-G4,F4-G4,G7-G4 | G1-G4, F4-G4 x12, G7-G4 |
| 11 | 2 | 27 | 1 | 11/12 | G7-D7 | A1,G1,B2,F2,C3,E3,B4,C4,F4,D6,A7,D7 | 7/5 | 2xD6 | G4-G7,D7-G7 | G4-G7, D7-G7 |
| 12 | 2 | 30 | 2 | 12/11 | E3-D3 | D1,G1,D2,D3,A4,B4,C4,F4,E5,B6,D6,D7 | 3/1 | 2xD5 | D3-E3,E4-E3 | D3-E3, E4-E3 |
| 13 | 2 | 32 | 2 | 12/11 | F6-F4 | D1,B2,D2,F2,D3,A4,C4,F4,G4,E5,D6,G7 | 4/4 | 2xB4 | F4-F6,D6-F6 | F4-F6, D6-F6 |
| 14 | 2 | 29 | 1 | 11/12 | B2-B4 | A1,G1,C3,A4,B4,F4,G4,C5,D5,B6,F6,D7 | 6/4 | 2xD5 | D2-B2,B4-B2 | B4-B2 x11 |
| 15 | 2 | 27 | 1 | 11/12 | C5-C4 | D1,G1,F2,C3,D3,B4,C4,E4,F4,E5,D7,G7 | 5/5 | 2xB4 | C4-C5,D5-C5 | C4-C5, D5-C5 |
| 16 | 2 | 29 | 1 | 11/12 | F2-F4 | A1,G1,C3,E3,B4,C4,E4,F4,B6,F6,D7,G7 | 7/1 | 2xD7 | D2-F2,F4-F2 | F4-F2 x11 |
| 18 | 2 | 31 | 1 | 11/12 | F6-F4 | G1,B2,F2,A4,C4,E4,F4,C5,E5,B6,A7,G7 | 8/2 | 2xA4 | F4-F6,D6-F6 | F4-F6, D6-F6 |
| 19 | 2 | 27 | 1 | 11/12 | D7-G7 | A1,B2,F2,E3,A4,C4,G4,C5,E5,B6,F6,G7 | 9/1 | 2xG4 | D6-D7,A7-D7,G7-D7 | D6-D7 x11, A7-D7 x11, G7-D7 x10 |
| 20 | 2 | 32 | 2 | 12/11 | G4-G7 | D1,F2,D3,E3,A4,B4,C4,E4,C5,D6,A7,G7 | 5/1 | 2xD2 | G1-G4,F4-G4,G7-G4 | G1-G4, F4-G4 x12, G7-G4 |
| 21 | 2 | 26 | 2 | 12/11 | F6-F4 | D1,B2,D2,F2,D3,E3,A4,E4,G4,C5,B6,D7 | 5/3 | 2xF4 | F4-F6,D6-F6 | F4-F6, D6-F6 |
| 22 | 2 | 28 | 2 | 12/11 | E5-E4 | A1,D1,D2,C3,A4,B4,E4,F4,G4,C5,D6,D7 | 3/3 | 2xD3 | E4-E5,D5-E5 | E4-E5, D5-E5 |
| 23 | 2 | 28 | 2 | 12/11 | E5-D5 | D1,D2,F2,C3,D3,E3,A4,B4,G4,D5,D6,D7 | 3/3 | 2xC4 | E4-E5,D5-E5 | E4-E5, D5-E5 |
| 24 | 2 | 27 | 1 | 11/12 | D2-B2 | A1,B2,C3,E3,B4,F4,G4,D5,E5,F6,D7,G7 | 7/3 | 2xB4 | D1-D2,B2-D2,F2-D2,D3-D2 | D1-D2 x10, B2-D2 x10, F2-D2 x11, D3-D2 x11 |
| 25 | 2 | 28 | 2 | 12/11 | C3-D3 | D1,D2,F2,D3,B4,F4,G4,C5,E5,D6,F6,A7 | 5/3 | 2xE4 | D3-C3,C4-C3 | D3-C3, C4-C3 |

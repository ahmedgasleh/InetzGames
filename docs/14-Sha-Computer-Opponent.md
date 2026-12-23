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

A wrong seat, completed game or empty list returns false with a null action
and consumes no random choice. The two current unresolved diagnostics have
empty legal lists. Preserve the current player and inspect the engine outcome
and diagnostic. Never infer a pass, draw or winner from selection failure.
Repetition, long games without captures and other unconfirmed traditional
exceptions remain open for product-owner review.

## Reproduction

Create one selector at the start of each simulation. The test driver calls
it serially for both seats, taking one seeded System.Random index per
successful selection. Record the seed, starter, runtime, engine revision and
action limit. Replay with the same query ordering and call sequence. Repeated
successful calls on one snapshot can differ. Keep the proposal until submission
and avoid sharing the stream across concurrent games. Runtime or ordering
changes can alter seeded results, so retain action logs for durable replays.

## Simulation results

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

## Future options requiring separate approval

- Beginner could reuse seeded selection as a baseline.
- Intermediate could rank legal proposals by immediate formations or threats.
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

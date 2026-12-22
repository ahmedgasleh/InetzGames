# Sha Board Definition

## Board dimensions and coordinates

The board is a 7 by 7 grid. Columns are A through G, left to right; rows are
1 through 7, top to bottom. A coordinate is written column-first, then row
(for example, `D4`).

There are 24 playable dark squares and 25 non-playable light squares. The
centre `D4` is not playable. In the mask below, `1` means playable and `0`
means non-playable:

```text
       A B C D E F G
Row 1: 1 0 0 1 0 0 1
Row 2: 0 1 0 1 0 1 0
Row 3: 0 0 1 1 1 0 0
Row 4: 1 1 1 0 1 1 1
Row 5: 0 0 1 1 1 0 0
Row 6: 0 1 0 1 0 1 0
Row 7: 1 0 0 1 0 0 1
```

Equivalent row masks:

```text
1001001
0101010
0011100
1110111
0011100
0101010
1001001
```

## Movement topology

The board has 32 unique, bidirectional connections. Consecutive positions in
each listed ring are connected, including the final position back to the
first. There are 24 ring connections and 8 additional inter-ring
connections. No other connections are permitted.

### Ring connections

**Outer ring** (8 connections):

```text
A1-D1, D1-G1, G1-G4, G4-G7,
G7-D7, D7-A7, A7-A4, A4-A1
```

**Middle ring** (8 connections):

```text
B2-D2, D2-F2, F2-F4, F4-F6,
F6-D6, D6-B6, B6-B4, B4-B2
```

**Inner ring** (8 connections):

```text
C3-D3, D3-E3, E3-E4, E4-E5,
E5-D5, D5-C5, C5-C4, C4-C3
```

### Additional inter-ring connections

```text
D1-D2
D2-D3
A4-B4
B4-C4
E4-F4
F4-G4
D5-D6
D6-D7
```

Each connection works in both directions. The list contains no diagonal
connections and does not pass through `D4`. A legal move follows exactly one
listed connection to an empty destination; pieces cannot jump over another
position.

## Valid three-piece formations

There are 16 specified formations. A formation is complete only when all
three positions are occupied by the same player's pieces.

**Outer ring:**

```text
A1, D1, G1
A7, D7, G7
A1, A4, A7
G1, G4, G7
```

**Middle ring:**

```text
B2, D2, F2
B6, D6, F6
B2, B4, B6
F2, F4, F6
```

**Inner ring:**

```text
C3, D3, E3
C5, D5, E5
C3, C4, C5
E3, E4, E5
```

**Inter-ring:**

```text
D1, D2, D3
D5, D6, D7
A4, B4, C4
E4, F4, G4
```

## Presentation constraints

The visible board retains its dark-and-light square pattern and does not show
the movement connections as lines. Board coordinates are optional outside
debugging or tutorial contexts. Colours, piece visuals, and movement
indicators are not specified here and remain UI decisions.

These are specification values and proposed automated-test expectations;
they have not been validated by an implemented engine. See
[Sha Test Scenarios](08-Sha-Test-Scenarios.md).

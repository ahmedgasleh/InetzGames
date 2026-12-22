# Project Overview

## Product

iNetz Games is a planned game platform for East Africa, with an initial focus
on Somali-speaking communities. The commercial name is **iNetz Games**;
the solution is `INetz.Games`, the root namespace is `INetz.Games`, and the
domain is `games.inetz.ca`.

The client framework is .NET MAUI and the backend framework is ASP.NET Core.
The development environment is Windows 11 with Visual Studio and Visual Studio
Code. The required product languages are Somali (`so`) and English (`en`).

## Initial game catalogue

| Game | Planned format | Status |
| --- | --- | --- |
| Sha | Two-player board game | First implementation priority; supplied rules are documented but not independently verified. Static topology, placement, movement, and pending-capture transitions are implemented; capture execution and outcome evaluation are not. |
| 4Deks | Four-player card game using four standard decks of 52 cards | Planned; no game module or gameplay is implemented. |
| Domino | Two-player game | Planned; no game module or gameplay is implemented. |

The supplied Sha rule specification is documented in
[Sha Game Rules](06-Sha-Game-Rules.md). It is not a claim of independent
traditional-rule verification. Unresolved rules remain documented and must
not be inferred during implementation.

## Current implementation status

The repository contains eight source projects and four test projects. The
mobile app and API are starter templates. The Sha library defines static board
geometry and immutable game-state data models, and implements placement,
movement validation and execution, formation detection, initial-capture
entitlement tracking, and pending-capture transitions. Capture execution,
later turn transitions, and outcome evaluation are not implemented. There is
no game board UI, authentication, multiplayer, wallet, payment flow, or
persistence layer. The other three test projects still contain one empty
template test each.

Refer to [System Architecture](02-System-Architecture.md),
[Development Roadmap](03-Development-Roadmap.md), and
[Baseline Verification](04-Baseline-Verification.md).

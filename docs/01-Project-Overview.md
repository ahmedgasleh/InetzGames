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
| Sha | Two-player board game | First implementation priority; rules are unresolved and no gameplay is implemented. |
| 4Deks | Four-player card game using four standard decks of 52 cards | Planned; no game module or gameplay is implemented. |
| Domino | Two-player game | Planned; no game module or gameplay is implemented. |

No Sha rules are specified or approved by this baseline. Rule definitions
remain a product requirement and must be documented and confirmed before
implementation.

## Current implementation status

The repository contains eight source projects and four test projects. The
mobile app and API are starter templates. The Sha library defines static board
geometry and immutable game-state data models, but has no gameplay
transitions or implemented rules. There is no game board UI, authentication,
multiplayer, wallet, payment flow, or persistence layer. The Sha test project
covers topology and data-model invariants; the other three test projects
still contain one empty template test each.

Refer to [System Architecture](02-System-Architecture.md),
[Development Roadmap](03-Development-Roadmap.md), and
[Baseline Verification](04-Baseline-Verification.md).

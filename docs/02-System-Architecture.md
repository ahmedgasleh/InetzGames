# System Architecture

## Existing solution layout

`INetz.Games.sln` currently contains twelve projects:

| Project | Current role/status |
| --- | --- |
| `src/INetz.Games.Mobile` | .NET MAUI single-project app; retains the template counter page and includes a presentation-only Sha board preview. Targets Android, iOS, Mac Catalyst, and Windows (conditional on OS). |
| `src/INetz.Games.Api` | ASP.NET Core Web API; currently a template Weather Forecast endpoint and OpenAPI setup. |
| `src/INetz.Games.Application` | Empty scaffold. |
| `src/INetz.Games.Contracts` | Empty scaffold. |
| `src/INetz.Games.Core` | Empty scaffold. |
| `src/INetz.Games.Infrastructure` | Empty scaffold. |
| `src/INetz.Games.Abstractions` | Empty scaffold for shared game abstractions. |
| `src/INetz.Games.Sha` | Pure .NET 10 library containing immutable Sha topology and state models, placement, movement, formation evaluation, initial-capture entitlement tracking and consumption, capture execution, legal-action queries, turn transitions, confirmed losing-condition evaluation, and unresolved-state diagnostics. |
| `tests/INetz.Games.Api.Tests` | xUnit project with one empty template test. |
| `tests/INetz.Games.Application.Tests` | xUnit project with one empty template test. |
| `tests/INetz.Games.Core.Tests` | xUnit project with one empty template test. |
| `tests/INetz.Games.Sha.Tests` | xUnit project referencing the Sha library and testing topology, immutable data models, placement, movement, capture, outcomes, full action workflows, invariants, and seeded simulations. |

The Sha test project and mobile application reference the Sha library. The
mobile reference is used only to render the approved board topology and
immutable occupancy in a development preview. The project names indicate
intended boundaries, not completed layering or integration.

## Intended boundaries

The intended modular design keeps game rules and state transitions in game
engines that are independent of MAUI, persistence, and networking. The Sha
project implements approved placement and normal movement transitions,
initial and normal capture execution, legal-action queries, and
pending-capture resolution. It evaluates the two confirmed losing conditions:
fewer than three pieces, and exactly three pieces with no legal move. Shared
game contracts or abstractions belong outside presentation and infrastructure
details. The MAUI app presents the game and invokes the engine; the ASP.NET Core
backend hosts server-side application capabilities and remains the authority
for multiplayer state. The current Sha board view is presentation-only and
does not initiate gameplay actions.

Mobile single-player and server-authoritative multiplayer should reuse the
same game engine. A game engine should not depend on the mobile UI, storage
technology, transport, or API host. These are development constraints for
future work; they are not yet represented by project references or runtime
behavior.

## Cross-cutting requirements

- Support Somali (`so`) and English (`en`) throughout user-facing experiences.
  Localized features must use resources rather than hardcoded user-facing
  strings.
- Keep wallet balances and payment verification server-authoritative if and
  when those capabilities are approved for implementation.
- Validate game logic with automated unit tests.
- Do not settle or encode unconfirmed Sha rules.

## Dependencies currently present

- API: `Microsoft.AspNetCore.OpenApi` 10.0.12.
- MAUI: `Microsoft.Maui.Controls` at the SDK-provided `$(MauiVersion)` and
  `Microsoft.Extensions.Logging.Debug` 10.0.0.
- Each test project: xUnit 2.9.3, xUnit runner 3.1.4,
  `Microsoft.NET.Test.Sdk` 17.14.1, and Coverlet collector 6.0.4.

The API OpenAPI package version in the working tree is 10.0.12 (up from 10.0.7
in the committed version); see the current working-tree status in
[Baseline Verification](04-Baseline-Verification.md).

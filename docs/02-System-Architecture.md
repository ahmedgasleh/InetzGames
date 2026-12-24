# System Architecture

## Existing solution layout

`INetz.Games.sln` currently contains twelve projects:

| Project | Current role/status |
| --- | --- |
| `src/INetz.Games.Mobile` | .NET MAUI single-project app with a Debug board preview and local two-player Sha gameplay. Targets Android, iOS, Mac Catalyst, and Windows (conditional on OS). |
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
mobile project uses it for the board renderer and for local placement,
movement, capture, legal-action queries, outcomes, and diagnostics. The
project names indicate intended boundaries, not completed layering or
integration.

## Intended boundaries

The [computer opponent](14-Sha-Computer-Opponent.md) lives inside
`INetz.Games.Sha`. It reads legal options from the engine and proposes
one action. The caller owns the snapshot and submits proposals to the engine.
Only tests currently coordinate automated games. Selection has no dependency
on the UI, backend, storage, connectivity, accounts or payment services.

Step 07B adds StrategicShaComputerOpponent alongside BasicShaComputerOpponent.
They share IShaComputerOpponent. The strategic implementation uses the same
engine transitions for hypothetical snapshots and passes them to an internal
ShaPositionEvaluator. ShaHeuristicWeights configures preferences. Neither
the evaluator nor the weights participate in engine validation or outcomes.

Step 07C-1 keeps [opening probes and experimental policies](15-Sha-Blocked-Game-Analysis.md)
in the Sha test assembly. Only a diagnostic copy changes the seat for
counterfactual queries. No application references the test project.
Future [poetry presentation](16-Sha-Traditional-Poetry-and-Cultural-Features.md)
could observe established events without submitting engine actions.

Step 07C-2 moves approved opening management into the engine. Immutable
ShaGameState carries JareOodan alongside Phase. Engine requests grant the
opening, while ordinary movement and capture finish it. A concession is a
separate action. Hosts must bind the actor to their own seat. Presentation,
social suggestions and future poetry cannot change a result. See the
[turn contract](17-Sha-Jare-Oodan-and-Concession.md).

Step 07C-3A keeps Basic separate. Strategic and CornerAware delegate to
the same internal ShaTurnSelector and ShaPositionEvaluator. Only CornerAware
supplies ShaCornerWeights. Both use immutable engine results, including
opening captures. Additional initial-capture planning ends after the
opponent's granted reply. Policy configuration stays in the Sha library.
No application, persistence, transport or external inference service is needed.

Step 07C-3B adds a [search policy and difficulty factory](18-Sha-Advanced-Search-and-Difficulty.md)
within the same library. AdvancedShaComputerOpponent creates one isolated
ShaSearchEngine per request. It queries legal actions, submits hypothetical
actions to ShaGameEngine and evaluates immutable leaves with the existing
position evaluator. The caller owns scheduling, cancellation and checking
that a result still belongs to the live turn. No cache crosses selections.

The intended modular design keeps game rules and state transitions in game
engines that are independent of MAUI, persistence, and networking. The Sha
project implements approved placement and normal movement transitions,
initial and normal capture execution, legal-action queries, and
pending-capture resolution. It evaluates the two confirmed losing conditions:
fewer than three pieces, and exactly three pieces with no legal move. Shared
game contracts or abstractions belong outside presentation and infrastructure
details. The MAUI gameplay page forwards board input to a presentation
ViewModel, which owns the current immutable snapshot and invokes the engine.
In [offline computer mode](20-Sha-Offline-Computer-Gameplay.md) a worker
proposes one action. The UI context checks generation, snapshot and seat.
The board view reports playable positions and renders state, selection, and
optional legal destinations; it contains no gameplay rules. The ASP.NET Core
backend hosts server-side application capabilities and remains the authority
for any future multiplayer state.

Mobile single-player and server-authoritative multiplayer should reuse the
same game engine. A game engine should not depend on the mobile UI, storage
technology, transport, or API host. These are development constraints for
future work; they are not yet represented by project references or runtime
behavior.

## Cross-cutting requirements

- Support Somali (`so`) and English (`en`) throughout user-facing experiences.
  Localized features must use resources rather than hardcoded user-facing
  strings.
- The mobile app's `ILocalizationService` resolves the saved language or
  device UI language, applies the supported culture, and persists manual
  language changes with MAUI Preferences. Shared home/settings strings are
  in `Resources/Localization/AppResources*.resx`; the existing Sha resource
  pair remains under `Resources/Strings`. Visible pages refresh localized
  presentation without recreating the Sha game snapshot. Unsupported device
  languages fall back to English; no OS language setting is changed.
- Future game modules should keep game-specific copy in their own resource
  sets and use the shared localization service/current UI culture rather than
  adding language logic to game engines.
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

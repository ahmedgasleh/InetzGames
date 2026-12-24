# iNetz Games

iNetz Games is a .NET 10 solution for a Somali- and English-language game
platform, initially intended for East African communities, especially
Somali-speaking communities.

| Property | Value |
| --- | --- |
| Solution | `INetz.Games.sln` |
| Root namespace | `INetz.Games` |
| Domain | `games.inetz.ca` |
| Mobile | .NET MAUI |
| Backend | ASP.NET Core |
| Development OS | Windows 11 |
| Development tools | Visual Studio and Visual Studio Code |
| Languages | Somali (`so`) and English (`en`) |

## Game catalogue

- **Sha** - two-player board game; first implementation priority. Its rules
  are documented from the supplied specification, but have not been
  independently verified with traditional-game experts.
- **4Deks** - four-player card game using four standard 52-card decks;
  planned.
- **Domino** - two-player game; planned.

The catalogue describes product scope; the Sha implementation status is
summarized below. Home opens local two-player Sha via Play Sha. Debug builds
also offer a separate read-only board preview.
Its Settings page lets users choose Somali or English; the selection is
persisted locally and can be changed without restarting an active Sha game.
Completed local games retain their final board and offer a rematch started by
the confirmed previous winner. See the [offline prototype verification
guide](docs/12-Sha-Offline-Prototype-Verification.md) for repeatable manual
checks and partial Android evidence. Phase 06 experienced-player evaluation
remains pending. The Sha library provides Basic, Strategic and
[CornerAware](docs/14-Sha-Computer-Opponent.md#step-07c-3a-corner-aware-policy)
opponents. The corner policy is an alternative playing style. Strategic won
more games in their paired comparison. Step 07C-3B adds
[bounded Advanced search and provisional difficulty mapping](docs/18-Sha-Advanced-Search-and-Difficulty.md).
The long competitions are opt-in. Mobile gameplay remains local and
human-controlled. Resolve the [mobile release blockers](docs/17-Sha-Jare-Oodan-and-Concession.md#host-boundaries-and-remaining-questions)
before distributing updated gameplay to external testers.

## Solution structure

- `src/INetz.Games.Mobile` - .NET MAUI application (`ca.inetz.games`).
- `src/INetz.Games.Api` - ASP.NET Core API.
- `src/INetz.Games.Application` - application-level project boundary.
- `src/INetz.Games.Contracts` - contract project boundary.
- `src/INetz.Games.Core` - core project boundary.
- `src/INetz.Games.Infrastructure` - infrastructure project boundary.
- `src/INetz.Games.Abstractions` - shared game abstraction project boundary.
- `src/INetz.Games.Sha` - Sha game project boundary.
- `tests/` - four xUnit test projects for API, Application, Core, and Sha.

The Sha project contains immutable board topology and game-state models,
placement, movement, formation detection, initial and normal capture
execution, turn transitions, confirmed losing-condition evaluation, and
[Jare Oodan and voluntary concession](docs/17-Sha-Jare-Oodan-and-Concession.md).
After a request the opponent gives one opening turn, including any earned
capture. The engine and computer opponents support this flow. The MAUI
prototype still needs request, concession and opening controls. Phase 06
and mobile verification remain pending. There is no online multiplayer,
authentication, wallet, payment flow, or game-state persistence layer. The Sha
test project also references the Sha library. The mobile app stores only the
language preference locally; it does not persist Sha game state. See
[System Architecture](docs/02-System-Architecture.md) for the implemented
and intended boundaries and [Development Roadmap](docs/03-Development-Roadmap.md)
for planned milestones.

## Development

Install the .NET 10 SDK and the .NET MAUI workload in Visual Studio on Windows
11. Visual Studio Code with the C# tooling is also supported. From the
repository root:

```powershell
dotnet sln INetz.Games.sln list
dotnet build INetz.Games.sln --configuration Debug
dotnet test INetz.Games.sln --configuration Debug
dotnet list INetz.Games.sln package --vulnerable --include-transitive
```

The baseline and the SDK-selection caveat (there is no `global.json`) are
documented in [Baseline Verification](docs/04-Baseline-Verification.md).
Repository-wide development constraints are in [AGENTS.md](AGENTS.md).

## Documentation

- [Project Overview](docs/01-Project-Overview.md)
- [System Architecture](docs/02-System-Architecture.md)
- [Development Roadmap](docs/03-Development-Roadmap.md)
- [Baseline Verification](docs/04-Baseline-Verification.md)
- [Architecture Decisions](docs/05-Architecture-Decisions.md)
- [Sha Game Rules](docs/06-Sha-Game-Rules.md)
- [Sha Board Definition](docs/07-Sha-Board-Definition.md)
- [Sha Test Scenarios](docs/08-Sha-Test-Scenarios.md)
- [Sha Engine Integration Guide](docs/09-Sha-Engine-Integration.md)
- [Sha Mobile Board Preview](docs/10-Sha-Mobile-Board.md)
- [Somali Translation Review](docs/11-Somali-Translation-Review.md)
- [Sha Offline Prototype Verification](docs/12-Sha-Offline-Prototype-Verification.md)
- [Sha Experienced-Player Testing](docs/13-Sha-Experienced-Player-Testing.md)
- [Sha Computer Opponent](docs/14-Sha-Computer-Opponent.md)
- [Jare Oodan and the five test-only comparisons](docs/15-Sha-Blocked-Game-Analysis.md)
- [Traditional Sha poetry and cultural features proposal](docs/16-Sha-Traditional-Poetry-and-Cultural-Features.md)

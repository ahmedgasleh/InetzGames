# Development Instructions

## Command and approval policy

The following routine commands may be run without repeated confirmation:

- Reading and inspecting repository files.
- Git status, diff, and log.
- .NET restore, build, and test.
- NuGet vulnerability scans.
- Previously approved routine commands with unchanged purpose, scope, and risk.
- File modifications within the approved development milestone.

Obtain explicit user approval before:

- Running critical, destructive, or unfamiliar commands with potentially
  significant effects.
- Installing or upgrading NuGet packages.
- Installing SDKs, workloads, or external software.
- Changing target frameworks.
- Adding project references that the approved milestone does not explicitly
  authorize.
- Deleting important files or directories.
- Introducing database migrations.
- Changing operating-system or security settings.
- Creating Git commits or pushing changes.
- Performing destructive Git operations.

Before requesting approval, explain the command's purpose and potential
impact. Do not repeatedly request approval for routine commands. Never bypass
Copilot's built-in permission and security controls.

## Development requirements

- Preserve the .NET 10 target frameworks unless an upgrade is explicitly
  approved.
- Maintain a modular architecture and keep game engines independent of MAUI,
  persistence, and networking.
- Reuse the same game engine for mobile single-player and server-authoritative
  multiplayer gameplay.
- Do not implement game rules based on assumptions. Document unresolved
  gameplay requirements.
- Support Somali (`so`) and English (`en`) localization. Do not hardcode
  user-facing strings when implementing localized features.
- Validate game logic with automated unit tests.
- Keep wallet balances and payment verification server-authoritative.
- Do not store secrets or credentials in source control.
- Make changes only within the approved development step.
- Execute relevant builds and tests before reporting completion.
- Report actual results, limitations, and unresolved issues.
- Do not automatically commit or push changes unless explicitly authorized.
- Stop after each approved milestone and await further instructions.

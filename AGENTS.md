# Development Instructions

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

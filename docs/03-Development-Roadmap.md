# Development Roadmap

This roadmap records planned work only; it does not authorize implementation
outside an explicitly approved step. Do not infer game rules from game names,
tradition, examples, or assumptions. Record unresolved gameplay requirements
and request confirmation before encoding them.

## Milestones

1. **Step 01D - Documentation and development baseline (this step).**
   Describe the existing solution, constraints, architecture intent, baseline
   checks, and unresolved requirements. No gameplay or architectural layers
   are added.
2. **Confirm Sha requirements.** Gather and document the authoritative rules,
   terminology, turn/state model, edge cases, and acceptance examples with the
   product owner. Sha rules remain unresolved until confirmed.
3. **Implement and test the Sha engine.** Only after requirements are approved,
   implement game rules in a UI-, persistence-, and network-independent engine
   and add automated tests for the agreed behavior.
4. **Build the Sha mobile experience.** Present the confirmed game in MAUI,
   with Somali and English localization and no hardcoded user-facing strings.
   Reuse the same engine for local single-player play.
5. **Add backend-authoritative multiplayer.** After a separately approved
   scope, host multiplayer game state and rule enforcement on the backend
   using the same game engine. Do not trust client-reported game outcomes.
6. **Plan later catalogue games.** Define and approve separate requirements
   and scopes for 4Deks and Domino before adding game modules or implementing
   their rules.

Authentication, persistence, payments, wallets, deployment, and other product
capabilities require explicit scope and milestone approval; this roadmap does
not claim they are implemented.

## Milestone exit discipline

At the end of each approved milestone, report completed work, relevant
validation results, limitations, and unresolved questions. Stop and await
further instructions before starting the next milestone.

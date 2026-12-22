# Development Roadmap

This roadmap records planned work only; it does not authorize implementation
outside an explicitly approved step. Do not infer game rules from game names,
tradition, examples, or assumptions. Record unresolved gameplay requirements
and request confirmation before encoding them.

## Milestones

1. **Step 01D - Documentation and development baseline (completed).**
   The existing solution, constraints, architecture intent, and verified
   baseline are documented. No gameplay or architectural layers were added.
2. **Step 02F - Initial Sha rules and board specification (documentation
   completed).** The supplied rules, board topology, formations, and proposed
   test scenarios are recorded in [Sha Game Rules](06-Sha-Game-Rules.md),
   [Sha Board Definition](07-Sha-Board-Definition.md), and
   [Sha Test Scenarios](08-Sha-Test-Scenarios.md). Open rule questions remain;
   this specification is not a claim of independent traditional-rule
   verification.
3. **Step 03A - Implement static Sha board topology (completed).** Add only the
   immutable board positions, playable mask, connections, formations, and
   automated topology tests. The Sha test project passes 59 tests; the full
   solution builds and all 62 solution tests pass. This milestone does not
   implement game state or gameplay rules.
4. **Step 03B - Implement Sha game-state data models (completed).** Add
   immutable occupancy, player and game snapshots, phase, entitlement, action,
   and outcome representations without implementing transitions. The Sha
   project passes 107 tests; full solution verification is recorded in
   [Sha Board Definition](07-Sha-Board-Definition.md).
5. **Step 03C - Implement Sha placement and initial-capture entitlement
   tracking (completed).** Execute legal placements on immutable snapshots,
   evaluate formations completed by the newly placed piece, preserve earned
   initial entitlements, and transition after the 24th placement to
   `InitialCapture`. The Sha test project passes 149 tests. Captures are not
   executed and normal movement does not begin in this milestone. The full
   solution builds without warnings or errors and passes 152 tests; see
   [Sha Board Definition](07-Sha-Board-Definition.md).
6. **Step 03D - Implement Sha movement validation and formation detection
   (completed).** Execute only direct connected moves, detect newly completed
   or restored formations, transition to pending capture when eligible, and
   expose phase-aware legal movement queries. The Sha test project passes
   187 tests; captures and automatic outcomes remain unimplemented. See
   [Sha Board Definition](07-Sha-Board-Definition.md) for full validation and
   the simultaneous-formation topology analysis.
7. **Resolve remaining Sha requirements.** Seek expert/product-owner
   verification for the listed open rules and any additional edge cases.
   Record decisions before using the unresolved cases as implementation
   requirements. The approved placement and movement subsets do not resolve
   other rules.
8. **Continue implementing confirmed Sha gameplay.** Through separately
   approved steps, extend the UI-, persistence-, and network-independent
   engine and add automated tests for agreed behavior; do not infer answers
   to unresolved rules.
9. **Build the Sha mobile experience.** Present the confirmed game in MAUI,
   with Somali and English localization and no hardcoded user-facing strings.
   Reuse the same engine for local single-player play.
10. **Add backend-authoritative multiplayer.** After a separately approved
   scope, host multiplayer game state and rule enforcement on the backend
   using the same game engine. Do not trust client-reported game outcomes.
11. **Plan later catalogue games.** Define and approve separate requirements
   and scopes for 4Deks and Domino before adding game modules or implementing
   their rules.

Authentication, persistence, payments, wallets, deployment, and other product
capabilities require explicit scope and milestone approval; this roadmap does
not claim they are implemented.

## Milestone exit discipline

At the end of each approved milestone, report completed work, relevant
validation results, limitations, and unresolved questions. Stop and await
further instructions before starting the next milestone.

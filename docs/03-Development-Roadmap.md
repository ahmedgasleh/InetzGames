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
   187 tests at that milestone; capture execution and automatic outcomes were
   not part of that step. See
   [Sha Board Definition](07-Sha-Board-Definition.md) for full validation and
   the simultaneous-formation topology analysis.
7. **Step 03E - Implement Sha capture execution and turn management
   (completed).** Resolve initial captures in the approved order, consume
   earned entitlements, execute normal pending captures, and expose legal
   capture positions. The Sha test project passes 209 tests. Automatic
   outcome evaluation and unresolved no-target handling remain out of scope.
   See [Sha Board Definition](07-Sha-Board-Definition.md)
   and [Sha Test Scenarios](08-Sha-Test-Scenarios.md).
8. **Step 03F - Implement confirmed losing conditions and turn-boundary
   evaluation (completed).** Complete games when a player has fewer than three
   pieces or exactly three pieces and no legal move. Diagnose, without
   inventing a turn skip or result, the unresolved blocked-more-than-three
   and pending-capture-without-target cases. The Sha test project passes 221
   tests; full solution verification is recorded in
   [Sha Board Definition](07-Sha-Board-Definition.md).
9. **Step 03G - Complete Sha engine integration and verification
   (completed).** Verify full placement-to-movement workflows, state
   invariants, legal-action consistency, confirmed terminal conditions, and
   eight reproducible seeded simulations. The simulations reproduced a
   blocked player with more than three pieces; this was unresolved until Step 07C-2. The engine integration guide
   and detailed results are in
   [Sha Engine Integration](09-Sha-Engine-Integration.md). The Sha test
   project passes 226 tests and the full solution passes 229.
10. **Step 04A - Implement the Sha mobile board renderer and preview
   (completed; screenshot reviewed and accepted).** Add a reusable responsive
   MAUI renderer that reads the Sha engine's immutable board state and
   topology, plus a navigable preview for empty, legal sample, and fully
   placed boards. See [Sha Mobile Board Preview](10-Sha-Mobile-Board.md).
11. **Step 04B - Implement interactive local Sha gameplay (implemented;
   runtime verification pending).** Add a separate gameplay page and
   presentation ViewModel that submit placements, captures, and moves to the
   existing engine. Preserve the read-only preview, explicitly select the
   starter, and keep unresolved rules unresolved. Automated validation
   passed, but the Windows app was not launched for interaction testing
   because no startup project was configured. See
   [Sha Mobile Board Preview](10-Sha-Mobile-Board.md).
12. **Step 04C - Add Sha player indicators and status UI (implemented;
   runtime verification pending).** Display engine-derived player counters,
   active-turn indicators, placement progress, phase-specific instructions,
   outcome reasons, and unresolved diagnostics in localized player panels
   around the responsive board. Automated builds and tests pass, but
   interactive runtime behavior has not been verified. See
   [Sha Mobile Board Preview](10-Sha-Mobile-Board.md).
13. **Step 04D - Add application-wide English/Somali selection (implemented;
   runtime verification pending).** Resolve a saved language or supported
   device language, fall back to English, persist the manual selection, and
   refresh localized pages without replacing the active Sha state. The app
   screens and Sha feature use resources; Somali remains provisional. Builds,
   tests, and resource consistency checks are documented in
   [Sha Mobile Board Preview](10-Sha-Mobile-Board.md) and
   [Somali Translation Review](11-Somali-Translation-Review.md). Runtime
   language-switch verification remains blocked until a MAUI startup project
   is configured.
14. **Step 05A - Complete the local Sha game lifecycle (implemented;
   runtime verification pending).** Preserve confirmed outcomes and final
   boards, offer a rematch with the previous winner starting, and require
   explicit starter selection after a confirmed active-game abandonment.
   Unresolved games do not produce a winner. See
   [Sha Mobile Board Preview](10-Sha-Mobile-Board.md) and the
   [offline prototype verification guide](12-Sha-Offline-Prototype-Verification.md).
15. **Step 05B - Verify the offline Sha prototype.** Run the repeatable
   Windows and Android scenarios in the offline verification guide, including
   board interaction, completed-game rematches, restart cancellation,
   localization, and the recorded Seed 31 unresolved state. Keep manual
   results distinct from automated test results.
16. **Step 05C (approved).** The offline evaluation build and
   [tester guide](13-Sha-Experienced-Player-Testing.md) are prepared.
17. **Phase 06 (pending).** Collect experienced-player feedback in parallel
   with development. Partial Android evidence does not complete this phase.
18. **Step 07A (approved).** Add the
   [seeded opponent](14-Sha-Computer-Opponent.md) and bounded test simulations.
   Difficulty levels and player-facing integration require separate approval.
19. **Step 07B (approved).** Evaluate one strategic turn and benchmark
   against the baseline.
   **Step 07C-1 (approved).** Reproduce the benchmark,
   investigate [Jare Oodan](15-Sha-Blocked-Game-Analysis.md) and document
   [cultural features](16-Sha-Traditional-Poetry-and-Cultural-Features.md).
   Phase 06 remains pending. Rule changes, advanced search, collection of
   owner-sourced poetry and presentation work remain separate.
   **Step 07C-2 (approved).** Support the owner's
   [Option A](17-Sha-Jare-Oodan-and-Concession.md) in the engine and both
   opponents. Phase 06 remains pending.
   **Step 07C-3A (approved).** Add the
   [corner-aware policy and comparisons](14-Sha-Computer-Opponent.md#step-07c-3a-corner-aware-policy).
   **Step 07C-3B (approved).** Add
   [bounded alpha-beta search](18-Sha-Advanced-Search-and-Difficulty.md)
   and provisional engine-level difficulty selection. Phase 06 remains
   pending. Device search budgets remain unverified.
   **Step 07D-1 (approved).** Verify
   [local Jare Oodan and concession](19-Sha-Jare-Oodan-Mobile-Integration.md)
   on both platforms before external testing.
   **Step 07D-1A (awaiting review).** Show traditional collection of the
   conceding player's pieces. Verify the [display and rematch](19-Sha-Jare-Oodan-Mobile-Integration.md#traditional-surrender)
   in both languages while preserving the recorded position.
   **Step 07D-2 (awaiting review).** Exercise [offline computer games](20-Sha-Offline-Computer-Gameplay.md)
   at all three levels, including navigation during search and Android performance.
20. **Resolve remaining Sha requirements.** Seek expert/product-owner
   verification for the listed open rules and any additional edge cases.
   Record decisions before using the unresolved cases as implementation
   requirements. The approved placement, movement, and capture subsets do
   not resolve other rules.
21. **Continue implementing confirmed Sha gameplay.** Through separately
   approved steps, extend the UI-, persistence-, and network-independent
   engine and add automated tests for agreed behavior; do not infer answers
   to unresolved rules.
22. **Continue the Sha mobile experience.** Present the confirmed game in MAUI,
   with Somali and English localization and no hardcoded user-facing strings.
   Reuse the same engine for local single-player play.
23. **Add backend-authoritative multiplayer.** After a separately approved
   scope, host multiplayer game state and rule enforcement on the backend
   using the same game engine. Do not trust client-reported game outcomes.
24. **Plan later catalogue games.** Define and approve separate requirements
   and scopes for 4Deks and Domino before adding game modules or implementing
   their rules.

Authentication, persistence, payments, wallets, deployment, and other product
capabilities require explicit scope and milestone approval; this roadmap does
not claim they are implemented.

## Milestone exit discipline

At the end of each approved milestone, report completed work, relevant
validation results, limitations, and unresolved questions. Stop and await
further instructions before starting the next milestone.

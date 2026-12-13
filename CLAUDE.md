# MARBRAWL — Claude Code instructions

MARBRAWL is a multiplayer 3D marble battle royale. Unity 6 (6000.4.9f1), C#, Photon Fusion 2.
It started as an MSc project and is now an ongoing game project owned by Byron Vernon.

Read before non-trivial work:
- `docs/MARBRAWL — Project Handover.md`: architecture, conventions, current state
- `docs/MARBRAWL_Project_Roadmap_Context.md`: completed work and priorities (wins if the two conflict)

## Code standards
- Keep UI code separate from Photon Fusion networking logic.
- State changes happen on the host / state authority. Check authority before mutating networked state.
- Prefer small, targeted changes over rewrites of working code. One ticket per PR.
- Don't add packages, frameworks or new patterns without a concrete reason in the ticket.
- When behaviour depends on a specific Unity, Fusion or C# version, check current official docs.

## Files to leave alone unless the ticket explicitly says otherwise
- Scenes (`*.unity`), prefabs (`*.prefab`), `ProjectSettings/`, `Packages/`
- `Assets/Photon/` (vendor code)
- `Assets/Photon/Fusion/Resources/PhotonAppSettings.asset`: never read it into output, commit it, or reproduce its contents
- TextMesh Pro font assets: discard dynamic atlas changes, never commit them

## Repo conventions
- Tickets are GitHub issues. Ticket code = `MBR-<issue number>`.
- Issue titles: `[MBR-<n>] - Short description`
- Branches: `mbr-<n>-short-slug` (no-ticket work: `chore-short-slug`)
- PR titles: `[MBR-<n>] - Short description`, or `[CHORE] - ...` with no ticket. PR body uses the template and says `Closes #<n>`.
- Squash merge only. `main` is protected; never push to it directly or force-push.
- Commit messages and PRs are plain and professional. No tool or AI attribution, no co-author trailers.

## Labels
- `ready`: groomed and ready to build. `needs-byron`: blocked on a design or product decision.
- `size:S` (< ~50 lines, one area), `size:M`, `size:L` (should be split before building).
- `automerge`: set only by the reviewer when the auto-merge criteria are met.

## Working without Byron
Never wait for input. If a decision is genuinely Byron's (game feel, balance, scope, art direction),
add `needs-byron` with one clear question and options, then move on to other work.
Changes to how the game feels (movement, physics, rules, balance) always need `needs-byron` before merge.

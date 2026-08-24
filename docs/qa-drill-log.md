# MARBRAWL — Oral Q&A Drill Log

Spaced-repetition drill for explaining the codebase out loud. Short, plain-English
answers for markers who have not seen the code.

## Rotation (10 areas)

1. Marble movement and networked input
2. Session lifecycle — hosting, joining, leaving, unexpected disconnects
3. Lobby roster and networked player data
4. Authoritative match settings (AI count, max players)
5. Spawning — spawn areas and placement
6. Round flow and win condition (GameManager)
7. Elimination, respawn and the pre-round lock
8. AI movement
9. Camera follow and spectating
10. Local settings and persistence (name, colour)

---

## 2026-08-24 — Area 1: Marble movement and networked input

First run; rotation established above.

**Didn't reduce to a clean one-liner — worth practising separately:**

- There are *two* separate mechanisms that stop a marble moving, and explaining why
  both exist takes more than a sentence. One is input gating (movement code refuses
  to apply force unless the round is in progress and the marble is active). The other
  is physics — the rigidbody gets frozen on the horizontal axes before the round
  starts. Input gating stops a player *driving*; the freeze stops the marble drifting
  from collisions or slopes while everyone waits. Practise saying that as one idea:
  "one stops you steering, the other stops you sliding."

- The top-speed cap is a hard refusal: above max speed, no force is applied at all,
  in any direction. That's simple, but it means at top speed you briefly can't steer.
  It's the same shape as a bug already fixed on the AI side. Be ready for a marker
  who asks "so what happens if you're already at full speed?" — the honest answer is
  that it's a known rough edge, not a designed behaviour.

**Next run:** Area 2 — session lifecycle.

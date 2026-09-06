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

---

## 2026-08-24 — Area 2: Session lifecycle (host, join, leave, disconnect)

Questions covered: what the session manager does; why hosting tears down the
room-browsing connection first; the deferred-destroy bug when hosting straight
after backing out of the server browser.

**Didn't reduce to a clean one-liner — worth practising separately:**

- The unexpected-disconnect handling uses *two* separate flags, and saying why
  one wouldn't do takes more than a sentence. One flag means "I'm the one ending
  this, stand down"; the other means "something unexpected ended it and I've
  already reacted, don't react twice." They exist because Fusion can raise up to
  three different end-of-session callbacks for the same event. Try phrasing it as
  "one tells the safety net I meant to do this, the other stops the safety net
  firing three times."

- Likely follow-up worth rehearsing: room capacity comes from a fallback value on
  the manager, not from the networked match settings, because capacity has to be
  decided before the session exists and the settings object only spawns after it.
  Chicken-and-egg — sayable in two sentences but easy to fumble under pressure.

**Next run:** Area 3 — lobby roster and networked player data.

---

## 2026-08-25 — Area 3: Lobby roster and networked player data

Questions covered: what the lobby list shows and where the data comes from; why
each player owns a separate networked object rather than the host holding one
list; what breaks if that object doesn't survive the scene load into gameplay.

**Didn't reduce to a clean one-liner — worth practising separately:**

- Why the lobby panel reads the host's *name* off the player objects instead of
  off the session properties. The honest reason is a timing gap: for the host's
  own peer, properties set when the room is created only read back after a
  round trip to the server, so asking for them straight away can come back
  empty. Reusing the roster lookup avoids that. This one doesn't have a short
  answer — it needs "there's a moment where the host can't see its own room
  settings yet" said first, or the rest sounds arbitrary.

- The roster UI doesn't listen for changes; it rebuilds the whole list from
  scratch twice a second. Fine at lobby scale and simple to reason about, but
  be ready to say plainly that it's a deliberate prototype-level shortcut
  rather than the efficient design — markers may well ask why it isn't
  event-driven. Practise owning it as a trade-off, not defending it.

**Next run:** Area 4 — authoritative match settings (AI count, max players).

---

## 2026-08-25 — Area 4: Authoritative match settings (AI count, max players)

Questions covered: what the match settings are and who can change them; why AI
count is shared networked state rather than a host-local number; the server
browser showing a stale AI count, and why that failed silently.

**Didn't reduce to a clean one-liner — worth practising separately:**

- Why the host is recorded as an explicit field on the settings object instead
  of just asking Fusion who has authority over it. This one doesn't have a
  short answer — the object is spawned without input authority, so every peer
  (including the host) reads the authority as "nobody". Saying that plainly
  needs a sentence about how Fusion distinguishes *who owns the data* from
  *who is allowed to drive it*, which a marker won't have. If asked, keep it
  to: "the obvious way to ask reports nobody, so I record it deliberately at
  spawn time" — and only go deeper if they push.

- Honest gap to own, not defend: max players exists as networked state and has
  a setter with sensible limits, but nothing reads it. Actual room capacity is
  fixed when the room is created, from a fallback on the session manager (the
  chicken-and-egg noted in Area 2), and there is no lobby UI for it. If a
  marker asks "so can the host change the room size?", the answer is no, not
  yet — the plumbing is there, the control isn't. Practise saying that in one
  sentence without sounding apologetic.

- Minor, but be ready: the AI count is clamped both when written and again
  when read. Defensible (the read path also covers the fallback when the
  settings object is missing), but if asked "why twice?" don't invent a
  principle — say it guards two different situations.

**Next run:** Area 5 — spawning (spawn areas and placement).

---

## 2026-08-25 — Area 5: Spawning (spawn areas and placement)

Questions covered: how a spawn position gets chosen; why hand-placed zones
instead of a fixed list of start points; what breaks without the minimum
spacing check.

**Didn't reduce to a clean one-liner — worth practising separately:**

- The spacing check measures distance on the flat only — it ignores height
  entirely. On a stacked, multi-level arena that means two marbles on
  different platforms, one directly above the other, count as "too close"
  and a perfectly good spot gets rejected. Not wrong, just conservative,
  but explaining *why* it's conservative needs the marker to picture the
  arena first. If asked, keep it to "it treats the arena as flat, which
  is stricter than it needs to be" and only go into levels if they push.

- Where the respawn point lives is a genuine two-parter. Each marble
  remembers its own respawn spot, and that spot is re-rolled for everybody
  between rounds so a rematch isn't a replay of the same opening. But the
  remembered position isn't shared network state — only the host holds it,
  because only the host ever decides to move a marble, and the move itself
  is what replicates. Sayable, but it needs "the host is the one running
  the round" established first or it sounds like an oversight.

- Small honest gap to own rather than defend: the zone code still carries
  a couple of leftover TODO notes about deriving its size from the
  object's scale. It already does that correctly — the notes are stale,
  not outstanding work. If a marker spots them, say so plainly instead of
  improvising a reason they're still there.

**Next run:** Area 6 — round flow and win condition (GameManager).


---

## 2026-08-25 — Area 6: Round flow and win condition (GameManager)

Questions covered: what the game manager does; why an elimination triggers a
fresh recount of survivors instead of subtracting one; what the countdown state
buys you that starting immediately wouldn't.

**Didn't reduce to a clean one-liner — worth practising separately:**

- The round almost never actually sits in the "waiting" state. Both the restart
  path and the cancel-countdown path end by re-spawning any queued players and
  immediately calling start-countdown again, so waiting is a transient pass-through
  unless there are fewer than two marbles present. That matters because the HUD
  has a whole waiting-state message that a marker will basically never see on
  screen. This one doesn't have a short answer — it needs "the host restarts the
  loop straight away" said first, or it sounds like a bug.

- Honest gap to own rather than defend: there is a networked winning-player-number
  field that gets reset to -1 in three different places and is never once assigned
  a real value. The winner shown on screen comes from the winner's *name*, which is
  set properly. The number is leftover scaffolding from an earlier version. If a
  marker spots it, say that plainly — don't improvise a purpose for it.

- Related stale string: the waiting-state HUD text reads "Press C to Start", but
  there is no key handler for C anywhere; the round starts on its own once the
  scene and marbles are ready. Same class of thing as the stale spawn-zone TODOs
  from Area 5 — say "leftover from manual testing", don't defend it.

- Minor, be ready for it: the rematch button is host-only in two independent ways
  — the button is hidden on non-hosts, *and* the restart method refuses to run
  without state authority. Defensible belt-and-braces (the UI guard is cosmetic,
  the authority guard is the real one), but if asked "why twice?" don't invent a
  principle.

- Doc drift noticed while reading: the roadmap still has "show the winner's name"
  as an open item, but it's implemented and displayed. Worth ticking off before
  submission so the roadmap doesn't undersell the build.

**Next run:** Area 7 — elimination, respawn and the pre-round lock.

---

## 2026-08-25 — Area 7: Elimination, respawn and the pre-round lock

Questions covered: what happens when a marble falls off; why an eliminated marble
is switched off rather than deleted; why only the host decides an elimination.

**Didn't reduce to a clean one-liner — worth practising separately:**

- "Removing a marble from play" is actually two halves living in different places,
  and that's easy to fumble. The physics half (frozen, collisions off) only happens
  on the host, because only the host touches gameplay state. The visual half (marble
  vanishes) happens on every machine, triggered by the state change arriving over the
  network. Practise it as "the host decides and stops it moving; everyone's copy
  reacts by hiding it." Don't try to explain both in one sentence.

- The between-rounds reset is deferred by one tick — the restart flags it, and the
  actual move happens on the next network step. This one doesn't have a short answer:
  it needs the idea that physics and networked movement have to happen inside the
  simulation step, not whenever an outside caller feels like it. If a marker asks
  why it isn't done immediately, keep it to "physics changes have to land on the
  game's own clock" and only go further if they push.

- Related and worth knowing before someone spots it: the reset moves the marble with
  the networking layer's teleport call, not by setting its position directly. Reason
  is the same — setting the transform behind the network layer's back means clients
  see it slide across the arena rather than appear at the new spot.

- Nuance to check on the actual build before the Q&A: the pre-round lock freezes
  sideways movement and rolling, but not vertical movement — gravity still applies
  during the countdown. Meanwhile the fall check only runs once the round is in
  progress. So in principle a marble sat over a gap could drop during the countdown
  and only be registered as out the instant the round starts. May never happen with
  the current spawn zones, but confirm it rather than being surprised by it.

**Next run:** Area 8 — AI movement.

---

## 2026-08-26 — Area 8: AI movement

Questions covered: what the AI marbles do; why they're pushed around with physics
forces instead of pathfinding; the edge-avoidance bug where AI kept rolling off
the arena and how it was found.

**Didn't reduce to a clean one-liner — worth practising separately:**

- The old max-speed bug is genuinely two ideas stacked, and it's the strongest
  story here, so it's worth getting fluent. The speed cap used to refuse *all*
  force once the marble was at top speed. Edge avoidance works by pushing in the
  opposite direction — which is exactly the moment the marble is at top speed
  charging at a target. So the one situation the safety check existed for was
  the one situation it couldn't act in. Fix was to only refuse force that would
  make you *faster*, using the direction of travel. Practise as: "the brake
  couldn't be applied because the car was going too fast."

- The edge probe doesn't filter what it hits — it just asks "is there anything
  solid below the spot ahead of me?" So another marble sitting over a gap counts
  as ground, and the AI will happily drive into thin air behind it. Not observed
  in play, and only realistically possible in the moment two marbles overlap a
  ledge, but don't claim the check is more careful than it is. This one doesn't
  have a short answer — it needs "the check is a single downward ray, not a
  ground-layer test" said first.

- Behaviour priority order is easy to fumble under pressure: edge avoidance wins
  over everything; then chase, unless stuck; then wander. Say it as three rules
  in that order and stop — don't try to narrate the code path.

- Small honest gap to own rather than defend: each AI rescans every marble in the
  scene, every network tick, to find its nearest target. With at most four AI and
  a handful of players that's nothing, but it is a prototype-level shortcut, not
  the design you'd ship. Same class as the lobby roster rebuild in Area 3 — own
  it as a trade-off.

- Related, minor, be ready for it: the "stuck" timer only accumulates on ticks
  where a target exists, because the stuck check is only consulted on the chase
  branch. A lone AI wandering can't register as stuck. Harmless in practice
  (wandering already re-rolls direction on a timer), but don't invent a reason
  for it if asked — it's a consequence of where the check sits.

**Next run:** Area 9 — camera follow and spectating.

---

## 2026-08-26 — Area 9: Camera follow and spectating

Questions covered: what happens to your view when you're knocked out mid-round;
why the camera picks its own target locally instead of the host deciding; what a
knocked-out player would be staring at with no spectator mode.

**Didn't reduce to a clean one-liner — worth practising separately:**

- The two ways into spectating aren't symmetrical, and that's the thing most
  likely to sound like an inconsistency. An eliminated player has to press a key
  to start spectating; a player who joins mid-round is put into it automatically.
  The reason is that being knocked out deserves a beat to register before the
  view jumps away, whereas a late joiner has nothing to look at in the first
  place. Say the reason, not just the difference — "one needs a moment, the other
  needs a picture" — or it reads as two code paths that drifted apart.

- Honest gap to own rather than defend: if you're spectating and the last other
  marble gets eliminated before the round formally ends, the camera is handed
  nothing and simply stops where it is. Short window, and the round ends right
  after, but it's a real hole. Own it in one sentence; don't claim it falls back
  to anything.

- Dead code a marker could spot in the HUD: there's a method for a
  "waiting to spawn" panel that works out whether it should show and then does
  nothing with the answer — no panel is wired to it, and nothing ever calls the
  method. The late-joiner case is actually covered by the spectator view instead.
  Same class as the stale strings in Areas 5 and 6: say "leftover, superseded",
  don't improvise a purpose.

- Prototype-level shortcut, third time it's come up (see Areas 3 and 8): the
  spectator rescans every marble in the scene to build its list of who's still
  alive, and polls every frame rather than reacting to eliminations. Fine at this
  scale. Worth having one stock sentence that covers all three instances, since a
  marker who notices it once may well ask if it's everywhere — the honest answer
  is yes, deliberately, at this scale.

- Small one, be ready: the camera itself has no smoothing and doesn't rotate with
  the marble — it's a fixed offset that snaps to position each frame. Deliberate
  (a rolling ball has no meaningful "forward", so a rotating camera would be
  nauseating), but if asked about camera feel, say that's the reason rather than
  calling it unfinished.

**Next run:** Area 10 — local settings and persistence (name, colour).

---

## 2026-08-26 — Area 10: Local settings and persistence (name, colour)

Questions covered: what happens to a player's name and colour choice; why colour is
stored as a number rather than an actual colour; what a match would look like with no
settings layer at all.

**Didn't reduce to a clean one-liner — worth practising separately:**

- The name reaches your gameplay marble by *two* independent routes, and "why twice?"
  is an obvious follow-up. When the round scene loads, the host copies your name off
  your lobby object as it creates your marble; separately, your own machine sends the
  name again by message once the marble appears. The second route exists because a
  marble can be created for someone who has no lobby object to copy from. Defensible,
  but say the reason rather than the mechanism — "one path covers people who came
  through the lobby, the other covers people who didn't."

- Related quirk sitting inside that second route, be ready for it: the message
  deliberately ignores the name "Player", so it can't overwrite a good label with the
  default. Sensible in intent, but it has a silly consequence — if you genuinely call
  yourself "Player", your marble ends up labelled "Player 1", "Player 2" and so on
  instead. Own it as a side effect, don't invent a rule for it.

- The good half of the colour story is worth leading with, because the fragile half
  only makes sense after it. The palette lives in one place — on the marble prefab —
  and the lobby roster reads that same list to draw its colour swatches, so the
  preview can't drift from the real thing. What *isn't* enforced is the dropdown: its
  list of colour names is typed into the menu scene by hand and has to match the
  palette's order. Nothing checks that. Say the single-source-of-truth part first or
  the second part sounds like the whole design.

- Split clamping, and this one is genuinely principled rather than belt-and-braces
  (unlike the double-clamp in Area 4): the settings object only refuses negative
  numbers, because it deliberately doesn't know how many colours exist; the marble
  does the real bounds check, because the marble owns the list. If asked "why not
  clamp properly in one place?", that's the answer in one sentence.

- Honest gap to own rather than defend, and it's the fourth of this shape (see
  Areas 4, 6 and 9): the settings object saves, loads and clamps three volume levels
  — master, music and effects — and nothing anywhere reads them. There is no volume
  UI in the settings menu and no audio in the project at all. Pure scaffolding. One
  sentence, no apology.

- Nuance if a marker asks "can I change my name once I'm in a room?": no. Your
  choices are read once, at the moment your lobby object or marble is created, and
  there's no path that re-sends them. In practice the settings screen is reached from
  the main menu, so it rarely bites — but don't claim it updates live.

**Rotation note:** this completes one full pass of all ten areas.

**Next run:** back to Area 1 — marble movement and networked input.

# MARBRAWL — Project Roadmap Context

## Purpose

This document records the current development state, immediate priorities, remaining work, and longer-term ideas for the MSc project **MARBRAWL**, a marble battle royale game.

Use this as project context, not as a fixed specification. Completed items show what has already been implemented. Unfinished items show the current roadmap and may change as the project develops.

---

## Completed Foundations

- [x] Installed Unity and created a blank Universal 3D project.
- [x] Developed a base understanding of Photon and installed it.
- [x] Completed the first assessment: **Specification and Design Proposal (15%) — 19/06/26**.
- [x] Implemented core marble movement and physics.
- [x] Implemented a basic arena.
- [x] Implemented the playable match loop and elimination system:
  - wait for players;
  - start round;
  - allow players to play;
  - eliminate players when they fall;
  - check whether only one player remains;
  - end round;
  - restart round.
- [x] Implemented basic AI opponents.
- [x] Implemented a menu.

---

## Development Working Rules

1. Clean up before or after every development session.
2. Continue improving code comments so the codebase is easier to understand.
3. Test myself after sessions so I can confirm that I understand what I implemented and have improved technically.

---

## Completed Multiplayer and Gameplay Improvements

- [x] Added clear elimination feedback and state:
  - eliminated UI;
  - freeze/hide marble;
  - participation states;
  - prevention of duplicate eliminations.

- [x] Added spectating for eliminated players:
  - follow remaining marbles;
  - cycle between players;
  - spectator HUD.

- [x] Added joining, leaving and rejoining support:
  - joining players wait if a round is active;
  - disconnects are handled cleanly;
  - mid-round spawning is prevented.

- [x] Reused spectating for waiting players:
  - players joining mid-round or waiting after reconnect spectate until the next round.

- [x] Expanded the settings menu:
  - AI count;
  - personal marble colour;
  - display name;
  - audio/settings persistence.

---

# Current Main Priority — Lobby and Server Browser Integration

The current focus is replacing the previous automatic session flow with an explicit host/join/browser/lobby flow, while keeping networking responsibilities separate from UI responsibilities.

## Completed Integration Work

### Split session control from gameplay spawning

- [x] Keep `NetworkSessionManager` responsible for Fusion startup, shutdown, hosting and joining.
- [x] Keep marble/game-manager spawning as a separate concern within the same class initially, or extract it later if the class becomes too large.
- [x] Remove automatic startup from `Start()` so entering the gameplay scene does not immediately launch `GameMode.AutoHostOrClient`.

### Create explicit session actions

- [x] Added public session actions such as:
  - `HostGame(...)`
  - `JoinGame(...)`
  - `LeaveGame()`
  - `JoinLobby()`
- [x] Each action builds its own `StartGameArgs`.
- [x] Hosting uses `GameMode.Host`.
- [x] Joining uses `GameMode.Client`.
- [x] Host and Join use the selected room/session name.

### Join the Photon session lobby for browsing

- [x] Added a runner/session flow that joins a Fusion session lobby.
- [x] Use `OnSessionListUpdated(...)` to receive the current public room list.
- [x] Convert each `SessionInfo` into a simple UI-facing model containing:
  - room name;
  - current player count;
  - maximum player count;
  - whether the room is open/visible;
  - selected room settings where exposed through session properties.

### Build the server-browser UI

- [x] Added:
  - Host Game button;
  - Refresh/list status;
  - scrollable room list;
  - Join button for a selected room;
  - Back button;
  - connection/error feedback.
- [x] The UI controller calls session-manager methods and displays session data.
- [x] The UI controller does not invoke Fusion directly.

### Create the lobby UI

- [x] Added a lobby scene or lobby panel showing:
  - room name;
  - connected-player list;
  - host indicator;
  - room settings;
  - Leave button;
  - Start Match button visible or enabled only for the host.

### Add networked lobby player data

- [x] Lobby data represents each connected player using data such as:
  - `PlayerRef`;
  - display name;
  - marble colour index;
  - ready state, if used.
- [x] The lobby player list does not depend on spawned gameplay marbles.
- [x] Local name and colour are submitted when joining and stored in host-authoritative replicated lobby data.

### Create a neutral match-settings model

- [x] Added a structure/networked lobby object for match-owned settings, initially:
  - AI count;
  - maximum players;
  - arena/map selection can be added later.
- [x] Only the host should modify these settings.
- [x] All clients display the replicated values.

---

# Immediate Integration Work Remaining

Work through these in order unless implementation dependencies require a small adjustment.

## 1. Move AI count out of local personal settings

- [x] Keep display name and marble colour in `SettingsManager` because they are personal preferences.
- [x] Move AI count into the lobby's match settings.
- [x] Change `MatchAiCount` so it reads the authoritative lobby/match configuration instead of `SettingsManager.Instance.AiCount`.
- [x] Retain a fallback only for direct gameplay-scene testing.

## 2. Publish room settings through session properties

- [x] When hosting, expose browser-relevant data through Fusion session properties, such as:
  - AI count;
  - map identifier;
  - match state;
  - optional host-selected maximum players.
  - (AI count, match state and host display name are published; max players is exposed but not yet host-selectable in the UI; no map identifier exists yet since there's no map selection feature.)
- [x] Use these properties so the server browser can show useful information before a player joins.

## 3. Synchronise the lobby player list

- [x] Update the list when `OnPlayerJoined` and `OnPlayerLeft` fire.
- [x] Ensure late joiners receive the complete current player list, not only later changes.
  - (investigated rather than built: `LobbyPlayerState` already uses Fusion's native `[Networked]` property replication, not an RPC-only path, so a late joiner receives the full existing roster automatically; the roster UI also polls locally for `LobbyPlayerState` objects rather than depending on join/leave events. No code change was needed.)
- [x] Remove disconnected players from both lobby data and UI.

## 4. Add host-controlled match start

- [x] The host presses Start Match.
- [x] Validate:
  - enough participants exist;
  - room settings are valid;
  - the match is not already starting.
- [x] Lock or close the room if appropriate.
  - *Not needed: IsOpen already reflects room fullness correctly, and the
    existing pending-player/spectator system already handles anyone joining
    after a match starts gracefully. Explicit locking would add no protection
    beyond what already exists.*
- [x] Capture the final lobby configuration as a match-settings snapshot.
  - *Not needed: MatchSettingsState is spawned with NetworkSpawnFlags.DontDestroyOnLoad
    and persists as the single live authoritative object across the scene
    transition into MarbleGame. Spawn logic reads directly from this
    still-live instance rather than a separate snapshot — this is more
    robust than a copy, since there's no risk of the copy and source diverging.*

## 5. Transition all players into gameplay

- [x] Use Fusion scene management so the host changes the networked scene and clients follow.
- [x] Do not let each client independently call `SceneManager.LoadScene`.
- [x] Spawn the `GameManager`, human marbles and AI only after the gameplay scene finishes loading.

## 6. Adapt the existing spawn flow

- [x] Keep the current `OnPlayerJoined` logic for registering participants.
- [x] Do not immediately spawn gameplay marbles while still in the lobby.
- [x] After the gameplay scene loads:
  - spawn one marble per connected player;
  - apply stored lobby display name and colour;
  - spawn the authoritative lobby-selected AI count.
- [x] Late joining should either:
  - be disabled once the match starts; or
  - continue using the existing pending-player/spectator behaviour.
- [x] Allow restarting and quitting at the end of a match:
  - host: restart and quit controls;
  - client: waiting or quit control.

## 7. Handle leaving and failures

- [x] Implement useful behaviour in:
  - `OnShutdown`;
  - `OnDisconnectedFromServer`;
  - `OnConnectFailed`.
- [x] Return the user to the browser/main menu and show the shutdown or failure reason.
  - (reason is logged to console for debugging - functional scope only, not yet surfaced as in-game UI text.)
- [x] If the host leaves, ending the room is initially sufficient.
- [x] Host migration can remain out of scope unless later added.
  - (confirmed: not implemented; a dropped host just ends the session for everyone via the shutdown/disconnect handling above.)

---

## Integration Test Order

Test the multiplayer integration incrementally:

1. [ ] Explicit Host and Join using a typed room name.
2. [x] Session browser using `OnSessionListUpdated`.
3. [x] Lobby player list.
4. [x] Replicated room settings.
5. [x] Host-triggered scene transition.
6. [x] Transfer player names, colours and AI count into gameplay.
7. [x] Failure handling, late joins and UI polish.
   - (failure handling and late-join replication implemented/verified this session; UI polish for these flows is still outstanding.)

---

# Near-Term Gameplay and Presentation Work

## In-game identity

- [ ] Show display names in gameplay, not only in the lobby.
- [ ] Show names while spectating.
- [ ] Show the winner's name.

## Arena design

- [ ] Add static arena hazards:
  - holes;
  - walls;
  - slopes;
  - bumpers;
  - varied layouts.

- [ ] Add bounce pads and boost zones:
  - physics-based movement modifiers;
  - launch pads.

- [ ] Add moving and rotating obstacles:
  - spinners;
  - sweepers;
  - moving bars;
  - timing-based hazards.

- [ ] Add lifts and advanced arena mechanics:
  - moving platforms;
  - elevators;
  - rotating sections;
  - dynamic arena elements.

- [ ] Recreate classic marble-run elements:
  - funnels;
  - spirals;
  - split paths;
  - seesaws;
  - drops;
  - loops;
  - portals;
  - other suitable obstacle ideas.

- [ ] Design one solid-looking and enjoyable arena:
  - sketch it with pen and paper;
  - create a draft;
  - implement it in Unity.

## Visual design and assets

- [ ] Use suitable open-source online resources to improve the look and design of the game.
- [ ] Improve the base level so it presents well.
- [ ] Consider fonts, images and other visual assets.

## Presentation preparation

- [ ] Finalise core design elements.
- [ ] Draft the video structure.
- [ ] Prepare the presentation.

---

# Later Development / Stretch Work

These are lower priority than completing, testing and presenting the core multiplayer game.

## Multiplayer polish

- [ ] Improve protection/feedback when the host leaves.
- [ ] Consider host migration only if worthwhile and feasible.

## Advanced AI

- [ ] Improve navigation.
- [ ] Add obstacle awareness.
- [ ] Improve avoidance.
- [ ] Add recovery behaviour.
- [ ] Add difficulty levels.

## Procedural arena generation

- [ ] Generate randomised layouts from reusable modules.
- [ ] Validate generated arenas so they remain playable.
- [ ] Explore themes and hazard combinations.

## Evaluation

- [ ] Carry out friend playtesting and evaluation.
- [ ] Gather feedback.
- [ ] Identify bugs.
- [ ] Balance gameplay.
- [ ] Collect suitable evidence for the dissertation.

## Statistics

- [ ] Track:
  - wins;
  - eliminations;
  - survival time;
  - matches played;
  - AI performance;
  - simple player profile data.

## Audio

- [ ] Add a music system.
- [ ] Consider NCS music if suitable for the project.
- [ ] Add a Rocket League-style current-song pop-up in the menu.
- [ ] Add menu and gameplay sound effects.
- [ ] Connect audio behaviour to the existing volume settings/sliders.

## Final polish

- [ ] UI polish.
- [ ] Audio polish.
- [ ] VFX.
- [ ] Camera polish.
- [ ] Networking polish.
- [ ] Optimisation.
- [ ] Gameplay balancing.
- [ ] Final presentation improvements.

## Optional Forge-style map builder

- [ ] Place arena pieces.
- [ ] Rotate pieces.
- [ ] Delete pieces.
- [ ] Grid snapping.
- [ ] Save/load maps.
- [ ] Play custom arenas.

---

# Assessment Milestones

- [x] **1st Assessment — Specification and Design Proposal (15%) — 19/06/26**
- [ ] **2nd Assessment — Project Video and Q&A Sessions (15%) — 21/08/26**
- [ ] **3rd Assessment — Dissertation (70%) — 11/09/26**

---

# High-Level Remaining Milestones

- [ ] Multiplayer polishing.
- [ ] Advanced physics:
  - different surfaces;
  - bounciness;
  - momentum;
  - hazards;
  - ramps.
- [ ] Procedural generation.
- [ ] Advanced AI.
- [ ] Final polishing and statistics.

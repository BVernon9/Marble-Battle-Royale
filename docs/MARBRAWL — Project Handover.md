# MARBRAWL — Project Handover

## Project

MARBRAWL is my MSc Computer Science project: a multiplayer 3D marble battle-royale game. Players control physics-based marbles and try to eliminate opponents from an arena until one remains.

This is an individual assessed MSc project. AI tools are being used for tutoring, research support, debugging, design discussion and feedback, not as a replacement for my own implementation or reasoning.

## Technology

The project uses Unity 6.4 Universal 3D, C#, Photon Fusion 2 for multiplayer, VS Code for scripting, and Git/GitHub for version control.

When technical behaviour depends on a particular version of Unity, Fusion, C# or another tool, current official documentation should be checked.

## Development approach

Development is iterative. Features are normally handled one bounded section at a time.

For implementation support, I want to understand the architecture and relevant syntax first, implement the meaningful parts myself, then have my attempt reviewed. Avoid generating complete scripts unless explicitly requested.

When debugging, inspect the existing implementation and establish the cause before proposing changes. Preserve working code where possible.

## Current gameplay state

A working multiplayer prototype has already been developed. Multiple players can connect, spawn networked marbles, control them, collide with each other and reset after falling. Camera following and basic network state replication work.

Earlier networking development exposed jitter/input issues and other prototype problems, some of which have already been improved. Do not assume an old debugging problem is still present without checking the current code.

The project already has core movement, physics and multiplayer foundations. Future work should build on these rather than replacing them without reason.

## UI state

The main menu has been redesigned from the original bright prototype towards a dark arcade style. The visual direction uses a deep navy/purple base, a red MARBRAWL title, dark panels and bright green/cyan/red accents.

Prototype designs also exist for the server browser and multiplayer lobby. These screens should share the same visual language.

The Unity Menu scene currently contains the main menu and prototype panels for settings, the server browser and lobby. UI work uses Unity uGUI.

The server-browser design includes hosting, refresh/list status, a scrollable room list, room selection, Join, Back and connection/error states.

The lobby design includes room information, connected players, host indication, room settings, Leave and host-controlled Start Match behaviour.

The UI layer should display session state and call session-management methods. It should not contain direct Photon Fusion networking logic.

## Multiplayer architecture direction

Personal preferences and authoritative match state must remain separate.

Display name and marble colour are personal player settings.

Lobby player information should exist independently from spawned gameplay marbles and should include the player's Fusion PlayerRef, display name, marble colour and any lobby-only state that is actually required.

Match-owned settings should have an authoritative replicated model. Current settings include AI opponent count and maximum players, with arena/map selection potentially added later.

AI count should no longer be treated as a local personal setting. Gameplay should read the authoritative match configuration, retaining a local fallback only where useful for direct gameplay-scene testing.

Browser-relevant room information should be available through Fusion session properties so players can inspect useful information before joining.

## Immediate implementation roadmap

The current scripting focus is completing the lobby-to-match multiplayer integration.

The next foundations are networked lobby-player data, an authoritative match-settings model and moving AI count out of local personal settings.

After that, session properties should expose browser-relevant settings and the lobby player list should stay synchronised across joins, leaves and late joins.

The host will then control match start, validate the lobby state and capture the final match configuration.

Scene transition must use Fusion scene management so that the host changes the networked scene and clients follow. Individual clients must not independently load the gameplay scene.

Gameplay marbles and AI should spawn only after the gameplay scene is ready. Human marble names and colours should come from stored lobby data and AI count should come from the authoritative match configuration.

The existing participant-registration logic can remain, but players should not spawn gameplay marbles merely because they joined while everyone is still in the lobby.

Late joining should either be disabled once a match starts or use the project's existing pending-player/spectator approach.

Shutdown, disconnection and connection-failure paths still require useful handling. Ending the session when the host leaves is sufficient for the MSc scope; host migration is not required.

## Testing approach

Multiplayer changes should be tested incrementally rather than implementing the complete flow before running it.

The intended progression is typed Host/Join, browser discovery, lobby-player replication, room-setting replication, host-triggered scene transition, transfer of names/colours/AI settings into gameplay, then failure handling and late-join behaviour.

For each feature, test observable behaviour in multiple Unity instances where applicable.

## Scope

Core quality and a complete demonstrable match take priority over optional complexity.

Advanced physics/surfaces, procedural generation, improved AI, hazards, additional arenas and statistics are possible later features, but they should not compromise the core multiplayer game or assessment deadlines.

## Assessment context

The first Specification & Design assessment has already been completed.

The next major assessment is the 10-minute Project Video and Q&A, followed by the final dissertation. Development decisions should therefore consider not only implementation quality but whether I can demonstrate and explain the system clearly.

Keep useful records of design choices, failed approaches, debugging discoveries, tests and scope changes because these may provide evidence for the dissertation and self-reflection.

## AI working rule

AI output is advice, not project truth. Existing code, observed runtime behaviour, official documentation and my own verified tests take priority.

For each meaningful technical feature, the desired outcome is that I understand what the system does, why the design was chosen, where the important code lives, how to test it, and how I would change it independently.
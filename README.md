# MARBRAWL

A multiplayer 3D marble battle royale. Roll, ram and knock your opponents off the arena. The last marble standing wins the round.

Built with **Unity 6** (6000.4.9f1, URP), **C#** and **Photon Fusion 2** (host mode).

## Features

- Physics-driven marble movement with host-authoritative networking
- Host / join flow with a server browser and room list
- Lobby with player roster, host indicator and host-controlled match settings (AI count, max players)
- Round loop: wait, start, eliminate on fall, last marble wins, restart
- AI opponents to fill the arena
- Spectating for eliminated and late-joining players
- Personal settings: display name, marble colour, audio

## Running the project

1. Install Unity **6000.4.9f1** with Unity Hub and open this folder.
2. Set your own Photon App ID (see below). The project won't connect without one.
3. Open `Assets/Scenes/Main Menu.unity` and press Play.

### Photon App ID

The App ID isn't committed. To use your own:

1. Create a free **Fusion** app in the [Photon Dashboard](https://dashboard.photonengine.com/).
2. In Unity, open **Tools → Fusion → Fusion Hub** and paste the App ID.

Unity saves it to `Assets/Photon/Fusion/Resources/PhotonAppSettings.asset`, which is gitignored so it stays on your machine.

### Testing multiplayer locally

The project includes [ParrelSync](https://github.com/VeriorPies/ParrelSync):

1. **ParrelSync → Clones Manager → Create new clone**, then open the clone.
2. Host a game in one Editor and join it from the other.

## Controls

| Action | Keys |
| --- | --- |
| Roll | W A S D / arrow keys |
| Spectate (after elimination) | X |
| Cycle spectated player | Q / E or ← / → |

## Project layout

```
Assets/Scripts/
  AI/          AI opponent movement
  Camera/      follow camera and spectating
  Gameplay/    marble, round flow, eliminations
  Networking/  Fusion session, lobby and match settings
  Spawning/    spawn areas and placement
  UI/          menus, lobby, HUD (no direct Fusion calls)
docs/          architecture handover and roadmap
```

## Status

Active hobby project. It started as an MSc Computer Science project and is now being developed further. The roadmap is in [`docs/MARBRAWL_Project_Roadmap_Context.md`](docs/MARBRAWL_Project_Roadmap_Context.md).

## Licence

All rights reserved. The source is public to read, but no licence is granted to reuse it.

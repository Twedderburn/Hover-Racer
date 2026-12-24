# Hover Racer

An anti-gravity racing game for Windows. Twelve cars, three laps, five tracks through Japan and beyond, at up to 700 km/h.

**[Download the game](https://github.com/Twedderburn/Hover-Racer/releases/latest)**

![Racing through Shibuya Crossing at night](docs/shibuya.jpg)

## The tracks

| Track | Length | What it is |
|---|---|---|
| Shibuya Crossing | 10.4 km | Neon city at night, with a loop, a wall ride and a long drop |
| Sakura Forest | 10.2 km | Climbing S-bends under cherry trees and a bridge over your own road |
| Sunken Shrine | 9.9 km | A dive to the sea floor, through glass tunnels and coral |
| Warehouse Nine | 10.2 km | Two halls, a container port and loading bays at dusk |
| Satoyama Road | 10.9 km | Rice terraces, farmhouses and a snowy volcano at golden hour |

## What is in it

- Race against 11 rivals on four levels, from Easy to Expert, or run a time trial against your own ghost
- Split screen for two, and LAN races for up to eight people. Computer drivers fill the other places
- A six-step driving lesson on the first launch
- Three speeds: Cruise, Sport and Turbo, each with its own best laps
- Five car bodies with 61 looks
- Nitro, boost pads, slipstream and an airbrake on each side
- Ray-traced reflections, which you can turn off
- Video, graphics, controls and audio settings. Every key can be changed

## Play it

1. Download `HoverRacer-Windows.zip` from the [latest release](https://github.com/Twedderburn/Hover-Racer/releases/latest) and extract all of it.
2. Run `HoverRacer.exe`.

The file is not signed, so Windows SmartScreen may show a warning. Choose **More info**, then **Run anyway**.

It needs 64-bit Windows and a graphics card with DirectX 12. Ray tracing needs an RTX-class card. On an RTX 4050 laptop at 1920 x 1080, Sakura Forest, the heaviest track, runs at 110 fps on Low and 57 fps on High.

## Play together

**Split screen:** Multiplayer > Split screen. Use one keyboard, a keyboard and a controller, or two controllers. The screen shows who presses what.

**On one network:** one player picks **Host on this network**, the others pick **Join on this network**. Races show up by themselves. The first time, Windows Firewall asks whether to allow the game: allow it on private networks. Everybody needs the same version of the game.

## Controls

| Action | Keyboard | Controller |
|---|---|---|
| Thrust | W or Up | A |
| Steer | A and D | Left stick |
| Airbrakes | Left and Right | LT and RT |
| Brake | S or Down | LT and RT together |
| Nitro | Left Shift or Space | RB or B |
| Restart | R | View |
| Pause | Esc | Menu |

Change them under **Settings > Controls**. The controller layout has not been tested on a real controller yet.

## Open the project

Unity 6000.3.28f1 with HDRP, on Windows with DirectX 12. Open the folder and press Play in `Assets/Scenes`. If Unity asks to switch to HDRP with ray tracing, choose **Set up**, then **Restart now**. The first import is slow.

The music and sound files are not in this repository, so a game started from source is silent. They ship inside the download.

- `Assets/Scripts/Core`: tracks, hover physics, rivals, lap timing, ghosts and the network code (`Lan.cs`). No scene objects.
- `Assets/Scripts/Game`: scenery, cars, light, menus, input and sound. The whole game is built in code when it starts.
- `Assets/Editor`: import rules, the demo build, the track check and the network check.
- `Art`: Blender files and the Python scripts that make the scenery, cars and textures. They use fixed folder paths, so change those first.

## How it was made

Tyler Wedderburn directed the game and approved every look. Claude Code wrote the code. Car designs and scenery models started as Higgsfield images and 3D models, finished in Blender. Music, sounds and voice were made with ElevenLabs. All brands on the signs are invented.

## Licence

All rights reserved. The source is here to look at, and the game is free to download and play. See [LICENSE](LICENSE).

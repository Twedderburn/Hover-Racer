# Hover Racer

An anti-gravity racing game for Windows. Race eleven rivals over five tracks through Japan, at up to 700 km/h.

**[Download the game](https://github.com/Twedderburn/Hover-Racer/releases/latest)**

![The main menu, drawn like an 80s video tape box](docs/menu.jpg)

![Racing through Warehouse Nine at sunset](docs/warehouse.jpg)

## The tracks

Each track has six big landmarks, so you know where you are without looking at the map.

| Track | Length | What it is | Look out for |
|---|---|---|---|
| Shibuya Crossing | 10.4 km | Neon city at night, with a loop, a wall ride and a long drop | Red tower, Ferris wheel, suspension bridge |
| Sakura Forest | 10.2 km | Climbing S-bends under cherry trees and a bridge over your own road | Castle, pagoda, yellow field |
| Sunken Shrine | 9.9 km | A dive to the sea floor, through glass tunnels and coral | Sunken ship, pyramid, steam train |
| Warehouse Nine | 10.2 km | A military base at sunset, with two halls, a container port and loading bays | Submarine, aircraft bunkers, battle tanks |
| Satoyama Road | 10.9 km | Rice terraces, farmhouses and a snowy volcano at golden hour | Train viaduct, dam, hot-air balloons |

## What is in it

- Race against 11 rivals on five levels, from Easy to Expert, or run a time trial against your own ghost
- Training: drive any track with no clock and no lap limit, alone or with up to 11 computer cars
- Steering that gets round every corner by itself. Drifting is optional, and about a tenth faster
- Drifting: hold an airbrake, then steer into the drift for a tight turn or away from it for a wide one
- Drift boost in three stages: let go just as a stage lights up for a stronger boost, or swap sides quickly to keep the charge
- Driving aids: steering assist, a racing line on the road, automatic thrust and a choice of stick response
- Split screen for two, and LAN races for up to eight people. Computer drivers fill the other places
- A six-step driving lesson on the first launch
- Three speeds: Cruise, Sport and Turbo, each with its own best laps
- Five cars that drive differently, in 61 paint jobs
- Menus like an 80s video tape box, on an old television
- Nitro, boost pads and slipstream
- Ray-traced reflections, which you can turn off
- Video, graphics, controls and audio settings. Every key can be changed

## Play it

1. Download `HoverRacer-Windows.zip` from the [latest release](https://github.com/Twedderburn/Hover-Racer/releases/latest) and extract all of it.
2. Run `HoverRacer.exe`.

The file is not signed, so Windows SmartScreen may show a warning. Choose **More info**, then **Run anyway**.

It needs 64-bit Windows and a graphics card with DirectX 12. Ray tracing needs an RTX-class card. On an RTX 4050 laptop at 1920 x 1080, Sakura Forest, the heaviest track, runs at 50 to 70 fps on High with ray tracing.

## Play together

**Split screen:** Multiplayer > Split screen. Use one keyboard, a keyboard and a controller, or two controllers. The screen shows who presses what.

**On one network:** one player picks **Host on this network**, the others pick **Join on this network**. Races show up by themselves. The first time, Windows Firewall asks whether to allow the game: allow it on private networks. Everybody needs the same version of the game: 1.3 cannot join 1.2.

## Controls

| Action | Keyboard | Controller |
|---|---|---|
| Thrust | W or Up | A |
| Steer | A and D | Left stick |
| Drift (airbrakes) | Left and Right | LT and RT |
| Brake | S or Down | B |
| Nitro | Left Shift or Space | RB |
| Restart | R | View |
| Pause | Esc | Menu |

Change them under **Settings > Controls**.

## Open the project

The source here is version 1.1. The download is newer.

Unity 6000.3.28f1 with HDRP, on Windows with DirectX 12. Open the folder and press Play in `Assets/Scenes`. If Unity asks to switch to HDRP with ray tracing, choose **Set up**, then **Restart now**. The first import is slow.

The music and sound files are not in this repository, so a game started from source is silent. They ship inside the download.

- `Assets/Scripts/Core`: tracks, hover physics, rivals, lap timing, ghosts and the network code (`Lan.cs`). No scene objects.
- `Assets/Scripts/Game`: scenery, cars, light, menus, input and sound. The whole game is built in code when it starts.
- `Assets/Editor`: import rules, the demo build, the track check and the network check.
- `Art`: Blender files and the Python scripts that make the scenery, cars and textures. They use fixed folder paths, so change those first.

## How it was made

Tyler Wedderburn directed the game and approved every look. Claude Code wrote the code. The cars started as Tripo 3D models and the first scenery as Higgsfield images and models. Both were finished in Blender, where the landmarks were made too. Ground and wall textures come from ambientCG and Poly Haven (CC0). Music, sounds and voice were made with ElevenLabs. The menu letters are Saira (SIL Open Font License). All brands on the signs are invented.

## Licence

All rights reserved. The source is here to look at, and the game is free to download and play. See [LICENSE](LICENSE).
